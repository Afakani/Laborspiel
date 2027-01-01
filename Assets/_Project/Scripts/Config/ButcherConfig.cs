using System;

namespace PlanErfuellt
{
    /// <summary>Schlachtungskammer hinter der Glasfront am Bandende (D256).</summary>
    [Serializable]
    public class ButcherConfig
    {
        /// <summary>So weit hinter der Wandvorderseite steht das Tier beim Schlag (m)</summary>
        public float standDepth;
        /// <summary>Dauer Glastür öffnen oder schließen</summary>
        public float doorSec;
        /// <summary>Tier wartet so weit vor der geschlossenen Glastür (m)</summary>
        public float doorWaitGap;
        /// <summary>Tür schließt, wenn das Tier so weit hindurch ist (m)</summary>
        public float doorClearGap;
        /// <summary>Ab hier hinter der Wand dreht sich das Tier quer zum Schlächter (m)</summary>
        public float turnDepth;
        /// <summary>Axt ausholen</summary>
        public float windupSec;
        /// <summary>Kurz oben halten</summary>
        public float holdSec;
        /// <summary>Zuschlagen</summary>
        public float strikeSec;
        /// <summary>So lange bleibt die Scheibe rot</summary>
        public float redSec;
        /// <summary>Scheibenwischer: je Richtung</summary>
        public float wipeSec;
        /// <summary>Axt wieder abstellen</summary>
        public float recoverSec;
        /// <summary>Lautstärke von Schlag und Wischer</summary>
        public float volume;
    }
}
