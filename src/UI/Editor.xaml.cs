using System;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PortMapper.Core;
using PortMapper.Windows;

namespace PortMapper.UI
{
    public partial class Editor : Window
    {
        private readonly Mapping original;
        private readonly Func<Mapping, Task<bool>> save;

        public Editor(Mapping original, Startup draft, Func<Mapping, Task<bool>> save)
        {
            this.original = original;
            this.save = save;
            InitializeComponent();
            bool editing = original != null;
            Title = Heading.Text = Strings.Get(editing ? "EditMapping" : "New");
            Submit.Content = Strings.Get(editing ? "Save" : "Create");
            string address = editing ? original.Address : draft.Address;
            if (editing)
            {
                Scope.Items.Clear();
                Scope.Items.Add(new ListBoxItem { Tag = address, Content = address });
            }
            Scope.SelectedIndex = !editing && address == Mapping.Any ? 1 : 0;
            Scope.IsEnabled = !editing;
            LocalPort.IsReadOnly = editing;
            LocalPort.Text = editing ? original.Port.ToString() : draft.Local;
            Host.Text = editing ? original.Target : draft.Host;
            RemotePort.Text = editing ? original.TargetPort.ToString() : draft.Remote;
            DataObject.AddPastingHandler(Host, Paste);
            Loaded += delegate { Host.Focus(); Host.SelectAll(); };
        }

        private string Address { get { return (string)((ListBoxItem)Scope.SelectedItem).Tag; } }

        private void Paste(object sender, DataObjectPastingEventArgs e)
        {
            var text = e.DataObject.GetData(DataFormats.UnicodeText) as string;
            if (text == null) return;
            string[] parts = text.Trim().Split(':');
            int port;
            if (parts.Length != 2 || !Mapping.IsIPv4(parts[0]) || !Mapping.TryPort(parts[1], out port)) return;
            e.CancelCommand();
            Host.Text = parts[0];
            RemotePort.Text = parts[1];
            Host.CaretIndex = Host.Text.Length;
        }

        private void UpdatePreview(object sender, RoutedEventArgs e)
        {
            if (Preview == null || Scope.SelectedItem == null) return;
            string target = string.IsNullOrWhiteSpace(Host.Text) ? "…" : Host.Text.Trim();
            Preview.Text = Address + ":" + LocalPort.Text + "   →   " + target + ":" + RemotePort.Text;
            bool shared = Address == Mapping.Any;
            Hint.Text = Strings.Get(shared ? "Warning" : "Persistence");
            Hint.Foreground = shared ? Brushes.SaddleBrown : (Brush)FindResource("Muted");
        }

        private void OnClosing(object sender, CancelEventArgs e) { e.Cancel = !Submit.IsEnabled; }

        private async void Save(object sender, RoutedEventArgs e)
        {
            if (!Submit.IsEnabled) return;
            try
            {
                var rule = Mapping.Create(Address, LocalPort.Text, Host.Text, RemotePort.Text);
                if (rule.SameAs(original)) { Close(); return; }
                if (rule.IsShared && MessageBox.Show(this, rule + "\n\n" + Strings.Get("Warning"),
                    Strings.Get("ConfirmAll"), MessageBoxButton.YesNo, MessageBoxImage.Warning,
                    MessageBoxResult.No) != MessageBoxResult.Yes) return;

                Fields.IsEnabled = Submit.IsEnabled = Cancel.IsEnabled = false;
                Hint.Text = Strings.Get("Writing");
                bool done = await save(rule);
                Fields.IsEnabled = Submit.IsEnabled = Cancel.IsEnabled = true;
                if (done) DialogResult = true;
                else UpdatePreview(null, null);
            }
            catch (Exception ex)
            {
                Fields.IsEnabled = Submit.IsEnabled = Cancel.IsEnabled = true;
                Hint.Text = Strings.Explain(ex);
                Hint.Foreground = Brushes.Firebrick;
                var error = ex as RuleException;
                if (error == null) return;
                TextBox field = Host;
                switch (error.Code)
                {
                    case "LocalPortInvalid": case "PortBusy": case "Conflict": field = LocalPort; break;
                    case "RemotePortInvalid": case "Loop": field = RemotePort; break;
                    case "Stale": DialogResult = false; return;
                }
                field.Focus();
                field.SelectAll();
            }
        }
    }
}
