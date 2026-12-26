using System.Windows;
using PortMapper.Core;
using PortMapper.UI;
using PortMapper.Windows;

namespace PortMapper
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            var options = PortMapper.Windows.Startup.Parse(e.Args);
            Strings.Use(options.Chinese);
            var proxy = new PortProxy(Netsh.Run, Netsh.CheckPort);
            new MainWindow(proxy, PortMapper.Windows.Startup.IsAdmin(), options).Show();
        }
    }
}
