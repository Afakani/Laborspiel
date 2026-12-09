using System;

namespace PlanErfuellt
{
    /// <summary>Level-Modus: 5 Level à ca. 1 Minute ohne Schichtuhr, ohne Geld und Bestellen.</summary>
    [Serializable]
    public class LevelsConfig
    {
        /// <summary>Pause zwischen erreichtem Ziel und Levelende</summary>
        public float endDelaySec;
        /// <summary>Kasse zu Levelbeginn (Klonen kostet weiter, soll aber nie knapp werden)</summary>
        public float startMoney;
        /// <summary>Stationen, die im Level-Modus nicht benutzbar sind</summary>
        public string[] stationsOff = new string[0];
        /// <summary>Die Level in Reihenfolge</summary>
        public LevelConfig[] items = new LevelConfig[0];
    }
}
