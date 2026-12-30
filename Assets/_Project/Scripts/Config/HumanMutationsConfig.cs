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
        public HumanMutationConfig[] items = new HumanMutationConfig[0];
    }
}
