namespace PlanErfuellt
{
    /// <summary>Laufende Kontrolle durch den Kommissar (GDD 9). Position x in Prototyp-Koordinaten.</summary>
    public class Inspection
    {
        /// <summary>Aktuelle Position auf dem Weg vor der Kammer (läuft von rechts nach links).</summary>
        public float x;
        /// <summary>Verdacht 0..suspMax.</summary>
        public float suspicion;
        /// <summary>Restzeit der Wodka-Pause (er steht und schwankt).</summary>
        public float pause;
        /// <summary>Oberkommissar: doppelte Prämie, mehr Verdacht.</summary>
        public bool boss;
        /// <summary>Warnung „beäugt das Serum-Regal“ schon gezeigt.</summary>
        public bool rackWarned;

        /// <summary>Restzeit vor der Tür (Rotlicht und Durchsage), erst danach tritt er ein.</summary>
        public float arriveIn;

        /// <summary>Szene, für die er stehen bleibt, und ihre Restzeit (D244).</summary>
        public InspectorAct act;
        public float busy;
        /// <summary>Id der offenen Frage im Verhör, sonst null, und welche Antwort auf Taste 1 bis 3 liegt.</summary>
        public string question;
        public int[] order = { 0, 1, 2 };
        /// <summary>Mängelliste (Ids aus inspector.notes).</summary>
        public readonly System.Collections.Generic.List<string> notes = new System.Collections.Generic.List<string>();

        public bool Drinking => pause > 0f;
        public bool Arriving => arriveIn > 0f;
    }
}
