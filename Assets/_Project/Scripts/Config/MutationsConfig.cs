using System;

namespace PlanErfuellt
{
    /// <summary>Zufällige Veränderungen im Aussehen nach dem Sprühen, ohne Wirkung auf Werte (D232).</summary>
    [Serializable]
    public class MutationsConfig
    {
        /// <summary>Neue Veränderungen je gesprühter Dosis (aufgerundet)</summary>
        public float rollsPerDose;
        public int maxPerSpray;
        /// <summary>Höchstzahl je Tier</summary>
        public int maxTotal;
        /// <summary>Herauswachsen pro s</summary>
        public float growSpeed;
        /// <summary>Haut ohne Fell oder Federn (Hex)</summary>
        public string baldColor;
        /// <summary>Zufallsfarben für bunte Flecken (Hex)</summary>
        public string[] spotColors = new string[0];
        /// <summary>Farbwechsel des Regenbogenfells in Runden pro s</summary>
        public float rainbowFreq;
        /// <summary>Sättigung 0..1</summary>
        public float rainbowSat;
        /// <summary>Riesenkopf</summary>
        public float bigHeadScale;
        /// <summary>Schrumpfkopf</summary>
        public float tinyHeadScale;
        /// <summary>Zappeln von Flügeln und Beinen in Grad</summary>
        public float flapDeg;
        public float flapFreq;
        public MutationConfig[] items = new MutationConfig[0];
    }
}
