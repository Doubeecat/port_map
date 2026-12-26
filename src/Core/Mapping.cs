using System;
using System.Globalization;
using System.Net;
using System.Net.Sockets;

namespace PortMapper.Core
{
    public sealed class Mapping
    {
        public const string Loopback = "127.0.0.1";
        public const string Any = "0.0.0.0";

        public string Address { get; private set; }
        public int Port { get; private set; }
        public string Target { get; private set; }
        public int TargetPort { get; private set; }
        public string Listener { get { return Address + ":" + Port; } }
        public string Destination { get { return Target + ":" + TargetPort; } }
        public bool IsShared { get { return Address == Any; } }
        public bool IsLocal { get { return Address == Loopback; } }
        public bool Supported { get { return IsIPv4(Address); } }
        public string Ssh
        {
            get { return Supported ? "ssh -p " + Port + " " + (IsShared ? Loopback : Address) : ""; }
        }

        // Existing system rules can include hostnames. New targets must be numeric IPv4.
        internal Mapping(string address, int port, string target, int targetPort)
        {
            Address = address;
            Port = port;
            Target = target;
            TargetPort = targetPort;
        }

        public static bool IsIPv4(string text)
        {
            IPAddress ip;
            return IPAddress.TryParse(text, out ip) && ip.AddressFamily == AddressFamily.InterNetwork
                   && ip.ToString() == text;
        }

        public static bool TryPort(string text, out int port)
        {
            return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out port)
                   && text.Length <= 5 && port >= 1 && port <= 65535;
        }

        public static Mapping Create(string address, string local, string host, string remote)
        {
            int port, targetPort;
            host = host.Trim();
            if (!IsIPv4(address)) throw new RuleException("Unsupported");
            if (!TryPort(local.Trim(), out port)) throw new RuleException("LocalPortInvalid");
            if (!IsIPv4(host) || host == Any || host == "255.255.255.255")
                throw new RuleException("HostInvalid");
            byte first = IPAddress.Parse(host).GetAddressBytes()[0];
            if (first >= 224 && first <= 239) throw new RuleException("HostInvalid");
            if (!TryPort(remote.Trim(), out targetPort)) throw new RuleException("RemotePortInvalid");
            if (port == targetPort && (address == host || (address == Any && first == 127)))
                throw new RuleException("Loop");
            return new Mapping(address, port, host, targetPort);
        }

        public bool Matches(string query)
        {
            return Listener.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                || Destination.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public bool ConflictsWith(Mapping other)
        {
            return Port == other.Port && (IsShared || other.IsShared || Address == other.Address);
        }

        public bool SameAs(Mapping other)
        {
            return other != null && Listener == other.Listener && Destination == other.Destination;
        }

        public override string ToString() { return Listener + "  →  " + Destination; }
    }

    public sealed class RuleException : Exception
    {
        public readonly string Code;
        public RuleException(string code, string detail = "") : base(detail) { Code = code; }
    }
}
