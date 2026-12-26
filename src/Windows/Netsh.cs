using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using PortMapper.Core;

namespace PortMapper.Windows
{
    internal static class Netsh
    {
        public static string Run(string command)
        {
            var encoding = Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
            var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "netsh.exe"),
                                             "interface portproxy " + command)
            {
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true,
                StandardOutputEncoding = encoding, StandardErrorEncoding = encoding
            };
            using (var process = Process.Start(start))
            {
                var output = process.StandardOutput.ReadToEndAsync();
                var errors = process.StandardError.ReadToEndAsync();
                if (!process.WaitForExit(10000))
                {
                    if (!process.HasExited) process.Kill();
                    throw new RuleException("Timeout");
                }
                string text = output.Result.Trim();
                string error = errors.Result.Trim();
                if (process.ExitCode != 0 || error.Length > 0)
                    throw new RuleException("NetshFailed", error.Length > 0 ? error : text);
                return text;
            }
        }

        public static void CheckPort(Mapping rule)
        {
            try
            {
                using (var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp))
                {
                    socket.ExclusiveAddressUse = true;
                    socket.Bind(new IPEndPoint(IPAddress.Parse(rule.Address), rule.Port));
                }
            }
            catch (SocketException ex) { throw new RuleException("PortBusy", ex.Message); }
        }
    }
}
