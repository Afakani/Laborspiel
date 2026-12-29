using System;

namespace PlanErfuellt
{
    /// <summary>Haltezeiten der Interaktionen in Sekunden.</summary>
    [Serializable]
    public class HoldTimesConfig
    {
        public float pult;
        public float mixing;
        /// <summary>Hebel der Mischstation ziehen (+1 Dosis)</summary>
        public float lever;
        /// <summary>MISCHEN-Knopf</summary>
        public float mixStart;
        /// <summary>Hebel-Reset-Knopf</summary>
        public float mixReset;
        /// <summary>Rezeptkarte: letzte Mischung einstellen</summary>
        public float mixRecall;
        public float rackHide;
        public float cloth;
        public float vodka;
        public float tasting;
        public float rohrpost;
        public float beltRepair;
        public float centrifugeLoad;
        public float centrifugeBrake;
        public float cryoLoad;
        public float cryoTake;
        public float terminal;
        public float canteen;
        public float coat;
        public float wardrobe;
        public float bed;
        public float desk;
    }
}
