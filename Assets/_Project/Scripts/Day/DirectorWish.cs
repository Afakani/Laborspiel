namespace PlanErfuellt
{
    /// <summary>Laufender Sonderwunsch des Direktors (D242).</summary>
    public class DirectorWish
    {
        /// <summary>Gewünschte Veränderung (Id unter mutations).</summary>
        public string id;
        public AnimalKind kind;
        /// <summary>Restzeit in Sekunden.</summary>
        public float left;
    }
}
