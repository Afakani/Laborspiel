namespace PlanErfuellt
{
    /// <summary>Eingabeart einer Interaktion (D170): Bedienen per Linksklick oder Aufheben/Einsetzen per F.</summary>
    public enum InteractAction
    {
        /// <summary>Hebel umlegen, Knöpfe drücken, Maschinen bedienen (Linksklick).</summary>
        Use,
        /// <summary>Gegenstände aufnehmen, tragen, einsetzen oder aus dem Lager holen (F).</summary>
        Carry
    }
}
