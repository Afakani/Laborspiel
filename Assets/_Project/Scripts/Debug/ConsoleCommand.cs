using System;

namespace PlanErfuellt
{
    /// <summary>Ein Befehl der Entwicklerkonsole (F12).</summary>
    public class ConsoleCommand
    {
        /// <summary>Ein oder zwei Wörter, das erste ist die Gruppe („direktor werfen“).</summary>
        public string name;
        /// <summary>Angaben für die Hilfe, z. B. „&lt;zahl&gt;“.</summary>
        public string args = "";
        public string help;
        /// <summary>Mögliche Angaben für die Ergänzung mit TAB (null = keine).</summary>
        public Func<string[]> options;
        /// <summary>Konsole danach schließen, weil man das Ereignis selbst spielt (Festnahme, Endbild).</summary>
        public bool closes;
        /// <summary>Führt den Befehl aus und liefert die Antwort; ein „!“ am Anfang heißt Fehler.</summary>
        public Func<string[], string> run;

        public string Group => name.Split(' ')[0];
        public string Usage => args.Length > 0 ? name + " " + args : name;
    }
}
