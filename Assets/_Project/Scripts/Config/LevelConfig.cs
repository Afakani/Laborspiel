using System;

namespace PlanErfuellt
{
    /// <summary>Ein Level des Level-Modus (ca. 1 Minute, Ziel statt Uhr).</summary>
    [Serializable]
    public class LevelConfig
    {
        /// <summary>Kurzname, z. B. cow, meat, hen, inspector, ultimate</summary>
        public string id;
        /// <summary>Ziel in Tonnen je Ware (0 = nicht verlangt)</summary>
        public GoodsValues goal = new GoodsValues();
        /// <summary>Ziel: ultimatives Serum herstellen und sprühen; schaltet Zentrifuge und Kryokammer frei</summary>
        public bool ultimate;
        /// <summary>Vorrat an A/B/C zu Levelbeginn</summary>
        public SubstanceAmounts inventory = new SubstanceAmounts();
        /// <summary>Gegenmittel zu Levelbeginn</summary>
        public int antidote;
        /// <summary>Laken zu Levelbeginn</summary>
        public int cloths;
        /// <summary>Huhn darf geklont werden</summary>
        public bool hen;
        /// <summary>Kommissar kommt in diesem Level</summary>
        public bool inspection;
        /// <summary>Sekunden nach Levelbeginn bis zur Kontrolle</summary>
        public float inspectionAfterSec;
        /// <summary>Aktive Risiken: heat, acid, float, belt, blackout</summary>
        public string[] risks = new string[0];
    }
}
