using System;

namespace PlanErfuellt
{
    /// <summary>Stufe der Lohn-Serie (D223).</summary>
    [Serializable]
    public class PayStreakStep
    {
        /// <summary>ab so vielen Tieren in Folge ohne Zwischenfall</summary>
        public int animals;
        /// <summary>Lohnfaktor (1.1 = +10 %)</summary>
        public float factor;
    }
}
