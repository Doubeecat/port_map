using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using PortMapper.Core;
using PortMapper.Windows;

namespace PortMapper
{
    internal static partial class Tests
    {
        private const string Local = "127.0.0.1 2222 192.0.2.1 22\r\n";
        private const string Shared = "0.0.0.0 8888 192.0.2.2 80\r\n";
        private const string Changed = "127.0.0.1 2222 192.0.2.5 222\r\n";

        private static void Expect(string code, Action action)
        {
            try { action(); }
            catch (RuleException error) { if (error.Code == code) return; throw; }
            throw new Exception("Expected " + code);
        }

        private static void CoreTests()
        {
            var original = Mapping.Create(Mapping.Loopback, " 02222 ", "192.0.2.1", "22");
            var updated = Mapping.Create(Mapping.Loopback, "2222", "192.0.2.5", "222");
            Check(original.Listener == "127.0.0.1:2222", "canonical port");
            foreach (var port in new[] { "", "-1", "0", "65536", "２２", "2_2", "+2", new string('9', 5000) })
                Expect("LocalPortInvalid", () => Mapping.Create(Mapping.Any, port, "192.0.2.1", "22"));
            Expect("RemotePortInvalid", () => Mapping.Create(Mapping.Any, "2222", "192.0.2.1", "-2"));
            Check(Mapping.Create(Mapping.Any, "1", "192.0.2.1", "65535").TargetPort == 65535, "valid port range");
            foreach (var host in new[] { "", "192.168.1.300", "::1", "bad", "127.1", "01.0.0.1", "0.0.0.0", "224.0.0.1" })
                Expect("HostInvalid", () => Mapping.Create(Mapping.Loopback, "2222", host, "22"));
            Expect("Loop", () => Mapping.Create(Mapping.Any, "22", "127.0.0.1", "22"));
            Expect("Loop", () => Mapping.Create(Mapping.Loopback, "22", "127.0.0.1", "22"));
            Check(true, "invalid hosts and self references");
            var parsed = PortProxy.Parse("侦听 ipv4:  连接到 ipv4:\r\n地址 端口 地址 端口\r\n--- --- --- ---\r\n" +
                Shared + Local + "10.0.0.1\t443 server.example 443\n");
            Check(parsed.Count == 3 && parsed[0].Ssh == "ssh -p 443 10.0.0.1" && original.SameAs(parsed[1]), "localized tables and existing DNS targets");
            Check(PortProxy.Parse("\r\n").Count == 0 && PortProxy.Parse("--- --- --- ---\n").Count == 0, "empty tables");
            foreach (var text in new[] { "Access denied", "--- --- --- ---\n" + Shared + "broken", Local + "bad", Local + Changed })
                Expect("ParseFailed", () => PortProxy.Parse(text));
            Check(true, "reject partial and duplicate rows");

            var calls = new List<string>();
            var replies = new Queue<string>();
            int binds = 0;
            var service = new PortProxy(command => {
                calls.Add(command);
                if (command.StartsWith("show")) return replies.Dequeue();
                return "";
            }, rule => binds++);
            replies.Enqueue(Shared);
            replies.Enqueue(Shared + Local);
            Check(service.Save(null, original).Count == 2 && binds == 1 && calls.SequenceEqual(new[] {
                "show v4tov4", "add v4tov4 listenport=2222 listenaddress=127.0.0.1 connectaddress=192.0.2.1 connectport=22", "show v4tov4"
            }), "create preserves unrelated mappings");
            calls.Clear();
            replies.Enqueue(Shared + Local);
            replies.Enqueue(Shared + Changed);
            Check(service.Save(original, updated).Any(updated.SameAs) && binds == 1 && calls.Count == 3 &&
                calls[1] == "set v4tov4 listenport=2222 listenaddress=127.0.0.1 connectaddress=192.0.2.5 connectport=222", "edit in place");
            calls.Clear();
            replies.Enqueue(Shared + Changed);
            replies.Enqueue(Shared);
            Check(service.Delete(updated).Count == 1 && calls.Count == 3 &&
                calls[1] == "delete v4tov4 listenport=2222 listenaddress=127.0.0.1", "delete selected listener only");

            calls.Clear();
            replies.Enqueue(Changed);
            Expect("Stale", () => service.Delete(original));
            replies.Enqueue(Changed);
            Expect("Stale", () => service.Save(original, updated));
            replies.Enqueue(Local);
            Expect("Conflict", () => service.Save(null, original));
            replies.Enqueue(Local);
            Expect("Conflict", () => service.Save(null, Mapping.Create(Mapping.Any, "2222", "192.0.2.1", "22")));
            Check(calls.Count == 4 && calls.All(c => c == "show v4tov4") && binds == 1, "stale edit/delete, duplicate and wildcard conflict block writes");

            replies.Enqueue(Shared);
            replies.Enqueue(Shared);
            Expect("NotVerified", () => service.Save(null, original));
            replies.Enqueue(Local);
            replies.Enqueue(Local);
            Expect("NotVerified", () => service.Delete(original));
            Check(replies.Count == 0, "verify writes by reading back");
            calls.Clear();
            var failure = new PortProxy(cmd => {
                calls.Add(cmd);
                if (cmd.StartsWith("show")) return Local;
                throw new RuleException("Timeout");
            }, null);
            Expect("Timeout", () => failure.Save(original, updated));
            Check(calls.Count == 2 && calls[1].StartsWith("set "), "failed edit never deletes or retries");
            using (var listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp))
            {
                listener.Bind(new IPEndPoint(IPAddress.Loopback, 0));
                listener.Listen(1);
                var occupied = new Mapping(Mapping.Loopback, ((IPEndPoint)listener.LocalEndPoint).Port, "192.0.2.2", 22);
                Expect("PortBusy", () => Netsh.CheckPort(occupied));
                Check(true, "detect occupied port using loopback");
            }
            var draft = new Startup { OpenEditor = true, Address = Mapping.Any, Host = "192.0.2.1", Selection = original.Listener, Chinese = false };
            var restored = Startup.Parse(new[] { "--draft", draft.Encode() });
            Check(restored.OpenEditor && restored.Address == Mapping.Any && restored.Host == draft.Host &&
                restored.Selection == original.Listener && !restored.Chinese, "restore display state after elevation");
            Check(!Startup.Parse(new[] { "--draft", "invalid" }).OpenEditor, "discard invalid startup input");
            if (Environment.GetEnvironmentVariable("PORTMAPPER_READ_TEST") == "1")
            {
                var real = new PortProxy(Netsh.Run, Netsh.CheckPort);
                Check(real.Read() != null, "read live netsh rules without modifying them");
            }
        }
    }
}
