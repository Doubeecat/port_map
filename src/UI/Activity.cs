using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PortMapper.UI
{
    internal sealed class Activity
    {
        private readonly ObservableCollection<string> entries = new ObservableCollection<string>();
        private Window window;

        public void Add(string entry)
        {
            entries.Insert(0, entry);
            if (entries.Count > 200) entries.RemoveAt(200);
        }

        public void Show(Window owner)
        {
            if (window != null) { window.Activate(); return; }
            var list = new ListBox { ItemsSource = entries, BorderThickness = new Thickness(0),
                Padding = new Thickness(14), FontFamily = new FontFamily("Consolas, Microsoft YaHei UI") };
            window = new Window { Owner = owner, Width = 660, Height = 350, Content = list,
                WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false };
            window.SetResourceReference(Window.TitleProperty, "Activity");
            window.Closed += delegate { window = null; };
            window.Show();
        }
    }
}
