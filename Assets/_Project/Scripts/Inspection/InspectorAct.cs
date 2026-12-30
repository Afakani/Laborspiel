namespace PlanErfuellt
{
    /// <summary>Szene, für die der Kommissar gerade stehen bleibt (D244). In dieser Zeit prüft er nichts.</summary>
    public enum InspectorAct
    {
        None,
        /// <summary>Wettsalutieren mit dem Direktor.</summary>
        Quarrel,
        Sniff,
        /// <summary>Das Monokel fällt herunter (Pupsantrieb).</summary>
        Monocle,
        Ask,
        /// <summary>Er bewertet die Antwort.</summary>
        React,
        /// <summary>Er nimmt ein Serum und trinkt es.</summary>
        Seize,
        /// <summary>Er liest aus der Mängelliste vor.</summary>
        Read
    }
}
