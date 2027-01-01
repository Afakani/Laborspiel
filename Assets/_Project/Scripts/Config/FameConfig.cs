using System;

namespace PlanErfuellt
{
    /// <summary>Ehrentafel mit den schrägsten Tieren (D251).</summary>
    [Serializable]
    public class FameConfig
    {
        /// <summary>Plätze</summary>
        public int slots;
        /// <summary>Lage (Prototyp-Koordinaten)</summary>
        public float x;
        public float z;
        /// <summary>Drehung in Unity-Grad</summary>
        public float facing;
        /// <summary>Punkte je Mutation</summary>
        public float perMutation;
        /// <summary>Punkte für ein ultimatives Tier</summary>
        public float ultimateScore;
        /// <summary>so viele Mutationen braucht ein Kandidat</summary>
        public int minMutations;
        /// <summary>Größe der Figur</summary>
        public float scaleCow;
        public float scaleHen;
        /// <summary>Figuren nur in dieser Nähe zeigen (m)</summary>
        public float showDistance;
    }
}
