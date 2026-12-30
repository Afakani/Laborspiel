using System;

namespace PlanErfuellt
{
    /// <summary>Sichtbare Veränderungen nach dem Sprühen, ohne Wirkung auf Werte (D235).</summary>
    [Serializable]
    public class MutationsConfig
    {
        /// <summary>Höchste Stufe je Stoff (Gesamtdosis im Tier)</summary>
        public int topStage;
        /// <summary>So viele Stufen zeigen die schwächeren Stoffe</summary>
        public int sideStages;
        /// <summary>Dasselbe im Gruselmodus</summary>
        public int creepySideStages;
        /// <summary>Ausgeloste Überraschungen je Tier</summary>
        public int maxSurprises;
        /// <summary>So viele Namen nennt eine Meldung</summary>
        public int toastNames;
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
        /// <summary>Riesenkopf auf Stufe 1</summary>
        public float bigHeadScale;
        /// <summary>Schrumpfkopf</summary>
        public float tinyHeadScale;
        /// <summary>Zappeln von Flügeln und Beinen in Grad</summary>
        public float flapDeg;
        public float flapFreq;
        /// <summary>Dackelkörper: Länge auf der ersten Stufe</summary>
        public float longStretch;
        /// <summary>Dackelkörper: größte Rumpflänge der Kuh (1 = normal), passt so in die Kammer</summary>
        public float longFitCow;
        /// <summary>Dasselbe beim Huhn</summary>
        public float longFitHen;
        /// <summary>Dackelkörper: Beinlänge</summary>
        public float shortLegs;
        /// <summary>Abstand Rücken-Mitte bis Bauch in m, damit er nicht im Boden steckt</summary>
        public float bellyRadius;
        /// <summary>Falsche Stimme: Tonhöhe des muhenden Huhns</summary>
        public float wrongMooPitch;
        /// <summary>Falsche Stimme: Tonhöhe der gackernden Kuh</summary>
        public float wrongCluckPitch;
        /// <summary>Zusatzköpfe antworten nach n s</summary>
        public float echoDelaySec;
        /// <summary>Tonhöhe der Antwort</summary>
        public float echoPitch;
        /// <summary>Nummer: Beginn nach dem Sprühen in s</summary>
        public float actFirstSec;
        /// <summary>Dauer der Nummer in s (16 Schläge)</summary>
        public float actOnSec;
        /// <summary>Pause bis zur nächsten Nummer in s</summary>
        public float actOffSec;
        /// <summary>Übergang in die Nummer und zurück in s</summary>
        public float actBlendSec;
        /// <summary>Schläge pro s, passend zur Polka</summary>
        public float actBeat;
        /// <summary>Strampeln der Beine in Grad</summary>
        public float actKickDeg;
        /// <summary>Lautstärke der Geräusche</summary>
        public float actVolume;
        /// <summary>Kasatschok: Kuh richtet sich auf, Grad</summary>
        public float danceTiltCow;
        /// <summary>Dasselbe beim Huhn</summary>
        public float danceTiltHen;
        /// <summary>Hin- und Herdrehen in Grad</summary>
        public float danceYawDeg;
        /// <summary>Hüpfen im Takt in m</summary>
        public float danceHop;
        /// <summary>Breakdance: Grad pro s</summary>
        public float breakSpinDeg;
        /// <summary>Hüpfball: Sprunghöhe in m</summary>
        public float bounceHeight;
        /// <summary>Stauchung beim Aufprall</summary>
        public float bounceSquash;
        /// <summary>Kopfmitte bis Scheitel in m (Breakdance)</summary>
        public float headTop;
        /// <summary>Riesenkopf: Kuh rückt je Kopfgröße nach hinten, in m</summary>
        public float bigHeadShift;
        /// <summary>Propeller: Flughöhe in m</summary>
        public float propLift;
        /// <summary>Propeller: Drehung in Grad pro s</summary>
        public float propYawDeg;
        /// <summary>Propellergeräusch alle n s</summary>
        public float propCueSec;
        /// <summary>Drehung der Propellerblätter in Grad pro s</summary>
        public float rotorDeg;
        /// <summary>Pupsantrieb: alle n s</summary>
        public float fartEverySec;
        /// <summary>Pupsantrieb: Sprunghöhe in m</summary>
        public float fartJump;
        /// <summary>Kulleraugen: Ausschlag der Pupillen in Grad</summary>
        public float googlySpinDeg;
        public MutationConfig[] items = new MutationConfig[0];
        /// <summary>Liste im Gruselmodus</summary>
        public MutationConfig[] creepyItems = new MutationConfig[0];
    }
}
