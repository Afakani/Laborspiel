using System;

namespace PlanErfuellt
{
    /// <summary>Verhalten des Direktors: Wünsche, Würfe, Kontrollgang, Nickerchen, Anruf, Serum im Kaviar (D242).</summary>
    [Serializable]
    public class DirectorActsConfig
    {
        /// <summary>Nickerchen, Anruf und Serum im Kaviar ab diesem Plan</summary>
        public int laterFromPlan;
        /// <summary>Sekunden nach Schichtbeginn bis zum Sonderwunsch</summary>
        public float wishAtSec;
        /// <summary>Zeit für den Wunsch</summary>
        public float wishSec;
        public float wishMoney;
        public float wishAnger;
        public DirectorWishConfig[] wishes = new DirectorWishConfig[0];
        /// <summary>Er wirft ab dieser Wut</summary>
        public float throwFromAnger;
        /// <summary>Abstand der Würfe [min, max]</summary>
        public float[] throwGapSec = new float[0];
        /// <summary>So lange holt er sichtbar aus</summary>
        public float throwWindupSec;
        public float throwFlySec;
        /// <summary>Höhe des Bogens</summary>
        public float throwArc;
        public float throwHitRadius;
        public float throwRange;
        /// <summary>Benommen nach einem Treffer</summary>
        public float stunSec;
        /// <summary>Lauftempo dabei</summary>
        public float stunFactor;
        public float stunShake;
        /// <summary>Kontrollgang so viele Sekunden nach Schichtbeginn</summary>
        public float tourAtSec;
        public float tourSpeed;
        public float tourStopSec;
        /// <summary>Weg vor den Stationen (Unity-Z)</summary>
        public float tourZ;
        /// <summary>Stationen, an denen er stehen bleibt</summary>
        public string[] tourStops = new string[0];
        /// <summary>Abstand zwischen Nickerchen und Anruf</summary>
        public float quietEverySec;
        public float napMaxAnger;
        public float napSec;
        public float callSec;
        public float laughSec;
        public float duckSec;
        /// <summary>Chance, dass er das Serum im Kaviar bemerkt</summary>
        public float spiceCatchChance;
        /// <summary>Wut, wenn er es bemerkt</summary>
        public float spiceAnger;
        /// <summary>So lange ist er selbst mutiert</summary>
        public float spiceSec;
        public float spiceHeadScale;
        /// <summary>Abstand seiner Tierlaute</summary>
        public float spiceVoiceSec;
    }
}
