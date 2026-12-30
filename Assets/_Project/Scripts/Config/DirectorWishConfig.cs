using System;

namespace PlanErfuellt
{
    /// <summary>Ein Sonderwunsch des Direktors (D242).</summary>
    [Serializable]
    public class DirectorWishConfig
    {
        /// <summary>gewünschte Veränderung (mutations)</summary>
        public string id;
        /// <summary>cow oder hen</summary>
        public string animal;
        /// <summary>ab diesem Plan (1 = erster)</summary>
        public int fromPlan;
    }
}
