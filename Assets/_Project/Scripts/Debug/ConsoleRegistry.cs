using System;
using System.Collections.Generic;
using System.Text;

namespace PlanErfuellt
{
    /// <summary>
    /// Befehlsliste der Entwicklerkonsole: findet, ergänzt und erklärt Befehle. Reine Textlogik ohne Unity.
    /// Groß- und Kleinschreibung sind egal, Umlaute dürfen als ae, oe, ue, ss getippt werden.
    /// </summary>
    public class ConsoleRegistry
    {
        readonly List<ConsoleCommand> commands = new List<ConsoleCommand>();

        public IReadOnlyList<ConsoleCommand> Commands => commands;

        public ConsoleCommand Add(string name, string args, string help, Func<string[], string> run, Func<string[]> options = null, bool closes = false)
        {
            var c = new ConsoleCommand { name = name, args = args, help = help, run = run, options = options, closes = closes };
            commands.Add(c);
            return c;
        }

        public static string Normalize(string s) =>
            s.Trim().ToLowerInvariant().Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss");

        static string[] Words(string line) => line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);

        /// <summary>Befehl zur Zeile suchen: voller Name, sonst das zweite Wort allein („werfen“), wenn es eindeutig ist.</summary>
        public ConsoleCommand Find(string line, out string[] args)
        {
            args = new string[0];
            var w = Words(line);
            if (w.Length == 0) return null;
            for (int n = Math.Min(2, w.Length); n > 0; n--)
            {
                string key = Normalize(string.Join(" ", w, 0, n));
                var c = commands.Find(x => Normalize(x.name) == key);
                if (c == null) continue;
                args = Rest(w, n);
                return c;
            }
            string first = Normalize(w[0]);
            if (commands.Exists(x => Normalize(x.Group) == first)) return null;
            var hits = commands.FindAll(x => Normalize(x.name).EndsWith(" " + first));
            if (hits.Count != 1) return null;
            args = Rest(w, 1);
            return hits[0];
        }

        static string[] Rest(string[] w, int from)
        {
            var r = new string[w.Length - from];
            Array.Copy(w, from, r, 0, r.Length);
            return r;
        }

        /// <summary>Zeile ausführen. closes = Konsole soll zugehen. Fehler beginnen mit „!“.</summary>
        public string Execute(string line, out bool closes)
        {
            closes = false;
            var c = Find(line, out var args);
            if (c == null) return Unknown(line);
            string answer = c.run(args) ?? "";
            closes = c.closes && !answer.StartsWith("!");
            return answer;
        }

        string Unknown(string line)
        {
            var w = Words(line);
            if (w.Length == 0) return "";
            string key = Normalize(w[0]);
            // Nur die Gruppe getippt oder das zweite Wort vertan: die Befehle der Gruppe zeigen
            var group = commands.FindAll(x => Normalize(x.Group) == key);
            if (group.Count > 0) return (w.Length > 1 ? "!Das kenne ich nicht. Es gibt:\n" : "") + List(group);
            var near = commands.FindAll(x => Normalize(x.name).Contains(key));
            return near.Count > 0 ? "!Meintest du:\n" + List(near) : "!Unbekannt: „" + w[0] + "“. Tippe hilfe.";
        }

        /// <summary>Hilfe zu einer Gruppe, sonst alle Befehle.</summary>
        public string Help(string group)
        {
            string key = group == null ? null : Normalize(group);
            var list = key == null ? commands : commands.FindAll(x => Normalize(x.Group) == key);
            return list.Count > 0 ? List(list) : "!Keine Gruppe „" + group + "“. Es gibt: " + string.Join(", ", Groups());
        }

        public List<string> Groups()
        {
            var g = new List<string>();
            foreach (var c in commands)
                if (!g.Contains(c.Group)) g.Add(c.Group);
            return g;
        }

        static string List(List<ConsoleCommand> list)
        {
            var sb = new StringBuilder();
            foreach (var c in list)
            {
                if (sb.Length > 0) sb.Append('\n');
                sb.Append("  ").Append(c.Usage.PadRight(32)).Append(' ').Append(c.help);
            }
            return sb.ToString();
        }

        /// <summary>TAB: so weit ergänzen, wie es eindeutig ist. matches = alle, die noch passen.</summary>
        public string Complete(string line, out List<string> matches)
        {
            matches = new List<string>();
            string start = line.TrimStart();
            var c = Find(start, out var args);
            // Befehl steht schon da: seine Angabe ergänzen
            if (c != null && c.options != null && (args.Length == 1 && !start.EndsWith(" ") || args.Length == 0 && start.EndsWith(" ")))
            {
                string part = args.Length == 1 ? Normalize(args[0]) : "";
                foreach (var o in c.options())
                    if (Normalize(o).StartsWith(part)) matches.Add(o);
                if (matches.Count == 0) return line;
                string common = Common(matches);
                return c.name + " " + common + (matches.Count == 1 ? " " : "");
            }
            string key = Normalize(start) + (start.EndsWith(" ") && start.Trim().Length > 0 ? " " : "");
            foreach (var x in commands)
                if (Normalize(x.name).StartsWith(key)) matches.Add(x.name);
            if (matches.Count == 0) return line;
            string best = Common(matches);
            if (matches.Count == 1) return best + " ";
            return best.Length >= start.Length ? best : line;
        }

        static string Common(List<string> list)
        {
            string p = list[0];
            foreach (var s in list)
            {
                int n = 0;
                while (n < p.Length && n < s.Length && p[n] == s[n]) n++;
                p = p.Substring(0, n);
            }
            return p;
        }
    }
}
