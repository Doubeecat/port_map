using System;
using System.IO;
using System.Threading.Tasks;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using PortMapper.Core;
using PortMapper.UI;
using PortMapper.Windows;

namespace PortMapper
{
    internal static partial class Tests
    {
        private static int passed;
        private static void Check(bool condition, string name)
        {
            if (!condition) throw new Exception(name);
            Console.WriteLine("PASS " + name);
            passed++;
        }

        [STAThread]
        public static int Main()
        {
            try
            {
                CoreTests();
                var app = new App();
                app.InitializeComponent();
                Strings.Use(true);
                SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
                var task = WindowTests();
                var frame = new DispatcherFrame();
                task.GetAwaiter().OnCompleted(() => frame.Continue = false);
                Dispatcher.PushFrame(frame);
                task.GetAwaiter().GetResult();
                Console.WriteLine(passed + " tests passed.");
                return 0;
            }
            catch (Exception e) { Console.Error.WriteLine(e); return 1; }
        }

        private static async Task WindowTests()
        {
            string system = "127.0.0.1 2222 192.168.1.100 22\n0.0.0.0 8080 10.1.3.42 8000\n" +
                "127.0.0.1 9000 192.168.12.180 3000\n192.168.10.15 54321 192.168.33.131 5432";
            var proxy = new PortProxy(cmd => {
                if (cmd != "show v4tov4") throw new Exception("Unexpected write!");
                return system;
            }, m => { throw new Exception("Unexpected port check!"); });

            var window = new MainWindow(proxy, false, new Startup());
            await window.LoadRules("0.0.0.0:8080");
            Render(window, 892, 543, "main");
            Check(window.Rows.Items.Count == 4 && window.Rows.SelectedIndex == 1, "list and restored selection");
            Check(window.CommandText.Text == "ssh -p 8080 127.0.0.1", "SSH uses loopback for wildcard");
            window.Search.Text = "12.180";
            Check(window.Rows.Items.Count == 1 && window.CommandText.Text.Contains("9000"), "filter target");
            window.Search.Text = "missing";
            Check(window.Rows.Items.Count == 0 && !window.Copy.IsEnabled, "no stale copy on empty result");
            window.Search.Clear();
            Check(window.Rows.Items.Count == 4, "clear search");
            var original = (Mapping)window.Rows.Items[0];
            var editor = new Editor(original, null, null);
            Render(editor, 468, 418, "editor");
            Check(editor.LocalPort.IsReadOnly && !editor.Scope.IsEnabled, "editing locks listener");
            editor.RemotePort.Text = "122";
            Check(editor.Preview.Text.EndsWith(":122"), "preview reflects inputs");
            Strings.Use(false);
            await window.LoadRules("");
            Render(window, 782, 431, "english");
            Check(window.Mode.Text == "Read only", "language switch");
            var draft = new Editor(null, new Startup(), null);
            Render(draft, 468, 418, "new");
            Check(draft.Scope.SelectedIndex == 0 && draft.LocalPort.Text == "2222" && draft.RemotePort.Text == "22", "new rule defaults");
            draft.Submit.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(draft.Hint.Text == Strings.Get("HostInvalid"), "editor reports invalid input inline");
            draft.Scope.SelectedIndex = 1;
            Check(draft.Preview.Text.StartsWith("0.0.0.0:") && draft.Hint.Text == Strings.Get("Warning"), "all-interface warning");
            var pending = new TaskCompletionSource<bool>();
            int submitted = 0;
            var form = new Editor(null, new Startup { Host = "192.0.2.4" }, rule => {
                submitted++;
                return pending.Task;
            });
            form.Submit.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            form.Submit.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(submitted == 1 && !form.Submit.IsEnabled, "ignore double submission");
            pending.SetResult(false);
            await Dispatcher.Yield();
            Check(form.Submit.IsEnabled && form.Host.Text == "192.0.2.4", "cancelled restart keeps draft");
            system = "";
            await window.LoadRules("");
            Render(window, 782, 431, "empty");
            Check(window.NewRule.IsEnabled && !window.Copy.IsEnabled, "empty system allows create");
            system = "bad output";
            await window.LoadRules("");
            Check(!window.NewRule.IsEnabled && window.Refresh.IsEnabled, "failed read prevents writes");
        }

        private static void Render(Window window, int width, int height, string name)
        {
            var panel = (FrameworkElement)window.Content;
            panel.Measure(new Size(width, height));
            panel.Arrange(new Rect(0, 0, width, height));
            panel.UpdateLayout();
            var canvas = new DrawingVisual();
            using (var context = canvas.RenderOpen())
            {
                var bounds = new Rect(0, 0, width, height);
                context.DrawRectangle(window.Background, null, bounds);
            }
            var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(canvas);
            bitmap.Render(panel);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (var file = File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, name + ".png")))
                encoder.Save(file);
        }
    }
}
