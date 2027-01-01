using System;

namespace PlanErfuellt
{
    /// <summary>Eine Mutation für Direktor oder Kommissar (D244).</summary>
    [Serializable]
    public class HumanMutationConfig
    {
        /// <summary>tiny, bigHead, longArms, muscles, extraArms, extraEyes, udder, beak, bigNose, beard, round, longNeck, spring, propeller</summary>
        public string id;
        /// <summary>stärkster Stoff im Serum: A, B oder C</summary>
        public string substance;
        /// <summary>director, inspector oder both</summary>
        public string who;
        /// <summary>Gruselmodus: on, off oder both</summary>
        public string creepy;
    }
}
