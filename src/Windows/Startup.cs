using System;
using System.Diagnostics;
using System.Globalization;
using System.Security.Principal;
using System.Text;
using PortMapper.Core;

namespace PortMapper.Windows
{
    // Only restore the selected row and draft. Arguments never initiate a write.
    public sealed class Startup
    {
        public bool Chinese = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh";
        public string Selection = "";
        public bool OpenEditor;
        public string Address = Mapping.Loopback;
        public string Local = "2222";
        public string Host = "";
        public string Remote = "22";

        public static bool IsAdmin()
        {
            using (var user = WindowsIdentity.GetCurrent())
                return new WindowsPrincipal(user).IsInRole(WindowsBuiltInRole.Administrator);
        }

        public string Encode()
        {
            string data = string.Join("\n", Chinese ? "zh" : "en", Selection, OpenEditor ? "new" : "",
                Address, Local, Host, Remote);
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(data));
        }

        public static Startup Parse(string[] args)
        {
            if (args.Length != 2 || args[0] != "--draft" || args[1].Length > 4096) return new Startup();
            string[] data;
            try { data = Encoding.UTF8.GetString(Convert.FromBase64String(args[1])).Split('\n'); }
            catch (FormatException) { return new Startup(); }
            if (data.Length != 7) return new Startup();
            return new Startup {
                Chinese = data[0] == "zh", Selection = data[1], OpenEditor = data[2] == "new",
                Address = data[3] == Mapping.Any ? Mapping.Any : Mapping.Loopback,
                Local = data[4], Host = data[5], Remote = data[6]
            };
        }

        public void Restart()
        {
            string exe = System.Reflection.Assembly.GetEntryAssembly().Location;
            Process.Start(new ProcessStartInfo(exe, "--draft " + Encode()) { Verb = "runas", UseShellExecute = true });
        }
    }
}
