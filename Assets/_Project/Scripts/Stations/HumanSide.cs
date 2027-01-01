namespace PlanErfuellt
{
    /// <summary>Nebenwirkungen des Serums beim Direktor (D266): laufen zusätzlich zur Mutation.</summary>
    public static class HumanSide
    {
        public const string Spin = "spin", Hiccup = "hiccup", Fart = "fart", Rainbow = "rainbow";
        public static readonly string[] All = { Spin, Hiccup, Fart, Rainbow };

        /// <summary>Dauer einer Einlage in Sekunden.</summary>
        public static float Length(string id) => id == Spin ? 1.6f : id == Fart ? 1f : 0.35f;

        public static string Pick(HumanMutationsConfig c, float roll) =>
            c.sideEffects.Length == 0 ? null : c.sideEffects[System.Math.Max(0, System.Math.Min(c.sideEffects.Length - 1, (int)(roll * c.sideEffects.Length)))];
    }
}
