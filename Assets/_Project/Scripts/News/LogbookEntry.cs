using System.Collections.Generic;

namespace PlanErfuellt
{
    /// <summary>Eine Karte im Forschungslogbuch.</summary>
    public class LogbookEntry
    {
        public LogbookSection section;
        /// <summary>Seit dem letzten Lesen dazugekommen.</summary>
        public bool isNew;
        public string title;
        public string sub;
        /// <summary>Dosis in Worten für das Heft (D261).</summary>
        public string noteSub;
        /// <summary>Handschriftliche Notiz als Fließtext.</summary>
        public string note;
        public List<string> pros = new List<string>();
        public List<string> cons = new List<string>();
        /// <summary>Dosis für die Skizze.</summary>
        public Dose sketch;
        public AnimalKind kind;
        public string ultimateId;
        public string funId;
        /// <summary>Noch unentdeckter Eintrag (zeigt „???“-Platzhalter als Sammler-Ansporn, D200).</summary>
        public bool locked;
    }
}
