using System;

namespace PlanErfuellt
{
    /// <summary>Spielende Sibirien (D162/D229): Rolltor, Festnahme durch zwei Stasi-Männer, Gang zum Tor, Mine.</summary>
    [Serializable]
    public class SiberiaConfig
    {
        /// <summary>Tor in der Wand (Proto-x)</summary>
        public float gateX;
        /// <summary>Wand (Proto-z)</summary>
        public float gateZ;
        /// <summary>Drehung des Tors um Y in Unity-Grad (0 = Frontwand nach -Z, -90 = linke Wand nach +X)</summary>
        public float gateYaw;
        public float gateWidth;
        public float gateHeight;
        /// <summary>Dauer, bis das Tor offen ist</summary>
        public float openSec;
        /// <summary>Direktor schreit, bevor das Tor aufgeht</summary>
        public float shoutSec;
        /// <summary>Sie stehen reglos im offenen Tor, bevor sie losgehen</summary>
        public float stareSec;
        /// <summary>Hallenlicht bei der Festnahme gedimmt 0..1</summary>
        public float darkness;
        /// <summary>Lautstärke des Dröhnens</summary>
        public float droneVolume;
        /// <summary>Stummes Anstarren vor dem ersten Satz</summary>
        public float speakAtSec;
        /// <summary>So weit tritt der erste Mann für die Handschellen heran, in m</summary>
        public float stepCloser;
        /// <summary>Gehtempo der Männer zum Spieler in m/s</summary>
        public float approachSpeed;
        /// <summary>Laufschritt bei langen Wegen</summary>
        public float approachMaxSpeed;
        /// <summary>So lange darf ihr Hinweg dauern</summary>
        public float approachMaxSec;
        /// <summary>Abstand vor dem Spieler in m</summary>
        public float stopDist;
        /// <summary>Handschellen klicken nach</summary>
        public float cuffAtSec;
        /// <summary>Dauer der Festnahme</summary>
        public float cuffSec;
        /// <summary>Tempo des Spielers in Handschellen in m/s</summary>
        public float escortSpeed;
        /// <summary>Vorsprung der Männer in m</summary>
        public float leadDist;
        /// <summary>Bleibt der Spieler so lange stehen, wird er geschoben</summary>
        public float idlePushSec;
        /// <summary>Größe der Stasi-Männer</summary>
        public float stasiScale;
        /// <summary>Abstand zwischen beiden in m</summary>
        public float stasiSpacing;
        /// <summary>Weg je Doppelschritt in m</summary>
        public float strideM;
        public float legSwingDeg;
        /// <summary>Gegenlicht im Tor (Hex)</summary>
        public string lightColor;
        public float lightIntensity;
        /// <summary>Kinobalken je Anteil der Bildhöhe</summary>
        public float letterbox;
        public float voiceVolume;
        /// <summary>Blende am Tor und am Ende</summary>
        public float fadeSec;
        public float mineFov;
        /// <summary>Erste Einstellung: auf die Mine zu</summary>
        public float mineWalkSec;
        /// <summary>Zweite Einstellung: Kohle hacken</summary>
        public float mineWorkSec;
        /// <summary>Dauer eines Schlags mit der Spitzhacke</summary>
        public float mineSwingSec;
        /// <summary>Himmel und Nebel (Hex)</summary>
        public string mineSkyColor;
        /// <summary>Umgebungslicht (Hex)</summary>
        public string mineAmbientColor;
        public float mineFogDensity;
    }
}
