using System;
using System.Collections.Generic;
using System.Linq;

namespace PortMapper.Core
{
    // Synchronous by design. The window runs one complete operation on a worker thread.
    public sealed class PortProxy
    {
        private readonly Func<string, string> execute;
        private readonly Action<Mapping> checkPort;

        public PortProxy(Func<string, string> execute, Action<Mapping> checkPort)
        {
            this.execute = execute;
            this.checkPort = checkPort;
        }

        public static List<Mapping> Parse(string output)
        {
            var rules = new List<Mapping>();
            var seen = new HashSet<string>();
            bool table = false;
            foreach (string line in output.Split('\n'))
            {
                string[] parts = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0) continue;
                if (parts.All(p => p.All(c => c == '-'))) { table = true; continue; }
                int local, target;
                if (!table && (parts.Length < 2 || !parts[1].All(char.IsDigit))) continue;
                if (parts.Length != 4 || !Mapping.TryPort(parts[1], out local)
                    || !Mapping.TryPort(parts[3], out target))
                    throw new RuleException("ParseFailed", line);
                table = true;
                var rule = new Mapping(parts[0], local, parts[2], target);
                if (!seen.Add(rule.Listener)) throw new RuleException("ParseFailed", line);
                rules.Add(rule);
            }
            if (!table && rules.Count == 0 && !string.IsNullOrWhiteSpace(output))
                throw new RuleException("ParseFailed", output);
            return rules.OrderBy(r => r.Port).ThenBy(r => r.Address).ToList();
        }

        public List<Mapping> Read() { return Parse(execute("show v4tov4")); }

        public List<Mapping> Save(Mapping original, Mapping next)
        {
            if (next == null || (original != null && original.Listener != next.Listener))
                throw new ArgumentException("Editing cannot change the listener.");
            var validated = Mapping.Create(next.Address, next.Port.ToString(), next.Target, next.TargetPort.ToString());
            return Apply(original, validated);
        }

        public List<Mapping> Delete(Mapping original)
        {
            if (original == null) throw new ArgumentNullException("original");
            return Apply(original, null);
        }

        private List<Mapping> Apply(Mapping before, Mapping after)
        {
            var rule = before ?? after;
            if (!rule.Supported) throw new RuleException("Unsupported");
            var existing = Read();
            if (before == null)
            {
                var conflict = existing.FirstOrDefault(rule.ConflictsWith);
                if (conflict != null) throw new RuleException("Conflict", conflict.ToString());
                checkPort(rule);
            }
            else if (!existing.Any(before.SameAs))
                throw new RuleException("Stale", before.ToString());

            string verb = before == null ? "add" : after == null ? "delete" : "set";
            string command = verb + " v4tov4 listenport=" + rule.Port + " listenaddress=" + rule.Address;
            if (after != null)
                command += " connectaddress=" + after.Target + " connectport=" + after.TargetPort;
            string result = execute(command);
            var updated = Read();
            var saved = updated.FirstOrDefault(item => item.Listener == rule.Listener);
            if (after == null ? saved != null : !after.SameAs(saved))
                throw new RuleException("NotVerified", result);
            return updated;
        }
    }
}
