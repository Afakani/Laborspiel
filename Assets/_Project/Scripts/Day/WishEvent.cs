namespace PlanErfuellt
{
    /// <summary>Ergebnis eines Zeitschritts am Sonderwunsch.</summary>
    public enum WishEvent
    {
        None,
        /// <summary>Das gewünschte Tier steht in der Kammer, Belohnung ist gutgeschrieben.</summary>
        Done,
        /// <summary>Zeit abgelaufen: nur ein beleidigter Spruch.</summary>
        Missed
    }
}
