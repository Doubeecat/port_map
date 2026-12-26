using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PortMapper.Core;
using PortMapper.Windows;

namespace PortMapper.UI
{
    public partial class MainWindow : Window
    {
        private readonly PortProxy proxy;
        private readonly bool admin;
        private readonly Activity activity = new Activity();
        private List<Mapping> rules;
        private bool busy;
        private Mapping Selected { get { return Rows.SelectedItem as Mapping; } }

        public MainWindow(PortProxy proxy, bool admin, Startup options)
        {
            this.proxy = proxy;
            this.admin = admin;
            InitializeComponent();
            Elevate.Visibility = admin ? Visibility.Collapsed : Visibility.Visible;
            Mode.SetResourceReference(TextBlock.TextProperty, admin ? "Administrator" : "ReadOnly");
            Loaded += async delegate {
                await LoadRules(options.Selection);
                if (options.OpenEditor && rules != null) OpenEditor(null, options);
            };
        }

        private void SetBusy(bool value)
        {
            busy = value;
            Refresh.IsEnabled = Rows.IsEnabled = Elevate.IsEnabled = !busy;
            NewRule.IsEnabled = !busy && rules != null;
        }

        private void Log(string text, bool failed = false)
        {
            string line = DateTime.Now.ToString("HH:mm:ss") + "    " + text;
            activity.Add(line);
            Status.Text = line;
            Status.ToolTip = line;
            Status.Foreground = failed ? Brushes.Firebrick : (Brush)FindResource("Muted");
        }

        internal async Task LoadRules(string selection)
        {
            if (busy) return;
            SetBusy(true);
            Status.Text = Strings.Get("Reading");
            try
            {
                rules = await Task.Run(() => proxy.Read());
                Log(Strings.Get("Loaded"));
            }
            catch (Exception ex)
            {
                rules = null;
                Log(Strings.Explain(ex), true);
            }
            finally { SetBusy(false); }
            Display(selection);
        }

        private async Task Apply(Func<List<Mapping>> write, Mapping rule, string message)
        {
            SetBusy(true);
            Status.Text = Strings.Get("Writing");
            Exception error = null;
            try { rules = await Task.Run(write); }
            catch (Exception ex) { error = ex; }
            finally { SetBusy(false); }
            if (error != null)
            {
                await LoadRules(rule.Listener);
                Log(Strings.Explain(error), true);
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error).Throw();
            }
            if (message != "Deleted" && !rule.Matches(Search.Text.Trim())) Search.Clear();
            Display(rule.Listener);
            Log(Strings.Get(message) + "    " + rule);
        }

        private string Selection { get { return Selected == null ? "" : Selected.Listener; } }

        private void Display(string selection)
        {
            string query = Search.Text.Trim();
            var visible = (rules ?? new List<Mapping>()).Where(r => r.Matches(query)).ToList();
            Rows.ItemsSource = visible;
            Rows.SelectedItem = visible.FirstOrDefault(r => r.Listener == selection) ?? visible.FirstOrDefault();
            if (Selected != null) Rows.ScrollIntoView(Selected);
            Count.Text = rules == null ? "–" : visible.Count.ToString();
            EmptyPanel.Visibility = visible.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            EmptyTitle.Text = Strings.Get(rules == null ? "Failed" : rules.Count == 0 ? "Empty" : "NoResults");
            EmptyDetail.Text = rules != null && rules.Count == 0 ? Strings.Get("EmptyTip") : "";
            SelectionChanged(null, null);
        }

        private void Filter(object sender, TextChangedEventArgs e)
        {
            if (Rows == null) return;
            bool clear = Search.Text.Length == 0;
            Placeholder.Visibility = clear ? Visibility.Visible : Visibility.Collapsed;
            ClearSearch.Visibility = clear ? Visibility.Collapsed : Visibility.Visible;
            Display(Selection);
        }

        private void SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var item = Selected;
            Copy.IsEnabled = item != null && item.Supported;
            CommandText.Text = Copy.IsEnabled ? item.Ssh : Strings.Get(item == null ? "Choose" : "Unsupported");
        }

        private void CopyClick(object sender, RoutedEventArgs e)
        {
            if (Selected == null || !Selected.Supported) return;
            try { Clipboard.SetText(Selected.Ssh); Log(Strings.Get("Copied")); }
            catch (Exception ex) { Log(ex.Message, true); }
        }

        private bool RestartWith(Startup draft, Window owner)
        {
            if (busy) return false;
            draft.Chinese = Strings.Chinese;
            draft.Selection = Selection;
            try { draft.Restart(); return true; }
            catch (Exception ex)
            {
                Log(ex.Message, true);
                MessageBox.Show(owner, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Information);
                return false;
            }
        }

        private bool ConfirmRestart(Window owner)
        {
            return MessageBox.Show(owner, Strings.Get("NeedAdmin"), Title, MessageBoxButton.YesNo,
                MessageBoxImage.Question) == MessageBoxResult.Yes;
        }

        private bool CanModify(Mapping item)
        {
            if (busy || item == null || !item.Supported) return false;
            Rows.SelectedItem = item;
            if (admin) return true;
            if (ConfirmRestart(this) && RestartWith(new Startup(), this)) Close();
            return false;
        }

        private void OpenEditor(Mapping original, Startup draft)
        {
            if (busy || rules == null || (original != null && !CanModify(original))) return;
            Editor editor = null;
            editor = new Editor(original, draft, async next => {
                if (!admin)
                {
                    var restore = new Startup { OpenEditor = true, Address = next.Address, Local = next.Port.ToString(),
                        Host = next.Target, Remote = next.TargetPort.ToString() };
                    return ConfirmRestart(editor) && RestartWith(restore, editor);
                }
                await Apply(() => proxy.Save(original, next), next, original == null ? "Created" : "Updated");
                return true;
            }) { Owner = this };
            if (editor.ShowDialog() == true && !admin) Close();
        }

        private async Task Delete(Mapping item)
        {
            if (!CanModify(item)) return;
            if (MessageBox.Show(this, Strings.Get("ConfirmDelete") + "\n\n" + item, Title,
                    MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
                return;
            try { await Apply(() => proxy.Delete(item), item, "Deleted"); }
            catch (Exception ex) { MessageBox.Show(this, Strings.Explain(ex), Title, MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void SwitchLanguage(object sender, RoutedEventArgs e)
        {
            Strings.Use(!Strings.Chinese);
            Display(Selection);
        }

        private void Restart(object sender, RoutedEventArgs e) { if (RestartWith(new Startup(), this)) Close(); }
        private void ShowActivity(object sender, RoutedEventArgs e) { activity.Show(this); }
        private void ClearClick(object sender, RoutedEventArgs e) { Search.Clear(); Search.Focus(); }
        private void NewClick(object sender, RoutedEventArgs e) { OpenEditor(null, new Startup()); }
        private async void RefreshClick(object sender, RoutedEventArgs e) { await LoadRules(Selection); }
        private void OnClosing(object sender, CancelEventArgs e) { e.Cancel = busy; }
        private void EditClick(object sender, RoutedEventArgs e) { OpenEditor((Mapping)((Button)sender).DataContext, null); }
        private async void DeleteClick(object sender, RoutedEventArgs e) { await Delete((Mapping)((Button)sender).DataContext); }

        private void RowDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left) return;
            var element = e.OriginalSource as Visual;
            while (element != null && !(element is ListBoxItem))
            {
                if (element is Button) return;
                element = VisualTreeHelper.GetParent(element) as Visual;
            }
            if (element != null) OpenEditor((Mapping)((ListBoxItem)element).DataContext, null);
        }

        private void AlignColumns(object sender, ScrollChangedEventArgs e)
        {
            var view = e.OriginalSource as ScrollViewer;
            if (view == null) return;
            double extra = view.ComputedVerticalScrollBarVisibility == Visibility.Visible
                ? SystemParameters.VerticalScrollBarWidth : 0;
            Columns.Margin = new Thickness(22, 0, 16 + extra, 0);
        }

        private async void Shortcut(object sender, KeyEventArgs e)
        {
            if (busy || e.IsRepeat) return;
            bool ctrl = Keyboard.Modifiers == ModifierKeys.Control;
            if (ctrl && e.Key == Key.F) { Search.Focus(); Search.SelectAll(); }
            else if (ctrl && e.Key == Key.N) OpenEditor(null, new Startup());
            else if (e.Key == Key.F5) await LoadRules(Selection);
            else if (e.Key == Key.Escape && Search.IsFocused) Search.Clear();
            else if (!Rows.IsKeyboardFocusWithin) return;
            else if (ctrl && e.Key == Key.C) CopyClick(null, null);
            else if (e.Key == Key.Delete && !(e.OriginalSource is Button)) await Delete(Selected);
            else if (e.Key == Key.Enter && Selected != null && !(e.OriginalSource is Button)) OpenEditor(Selected, null);
            else return;
            e.Handled = true;
        }
    }
}
