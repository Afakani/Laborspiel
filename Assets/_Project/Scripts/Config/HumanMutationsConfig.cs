using System;

namespace PlanErfuellt
{
    /// <summary>Mutationen der Menschen: immer nur eine auf einmal (D244).</summary>
    [Serializable]
    public class HumanMutationsConfig
    {
        /// <summary>So lange wächst sie heraus</summary>
        public float growSec;
        public float tinyScale;
        public float bigHeadScale;
        public float longArmScale;
        /// <summary>Stimme, wenn er geschrumpft ist</summary>
        public float tinyVoicePitch;
        /// <summary>Kugelbauch, Breite</summary>
        public float roundScale;
        /// <summary>Giraffenhals in Metern</summary>
        public float neckLift;
        /// <summary>Kopf auf der Sprungfeder in Metern</summary>
        public float springLift;
        /// <summary>So hoch hebt ihn der Propeller</summary>
        public float hoverHeight;
        /// <summary>Farbdurchläufe pro Sekunde</summary>
        public float rainbowSpeed;
        /// <summary>Abstand der Nebenwirkung</summary>
        public float sideEverySec;
        /// <summary>Nebenwirkungen des Direktors: spin, hiccup, fart, rainbow</summary>
        public string[] sideEffects = new string[0];
        public HumanMutationConfig[] items = new HumanMutationConfig[0];
    }
}
