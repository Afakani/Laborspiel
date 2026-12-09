using System;

namespace PlanErfuellt
{
    /// <summary>Einstellungen: Vorgaben und Grenzen (Maus, Grafik).</summary>
    [Serializable]
    public class SettingsConfig
    {
        /// <summary>Mausempfindlichkeit Faktor</summary>
        public float mouseDefault;
        public float mouseMin;
        public float mouseMax;
        /// <summary>Grafik Niedrig: Auflösungsfaktor</summary>
        public float lowRenderScale;
        /// <summary>Grafik Niedrig: Schattenweite m</summary>
        public float lowShadowDistance;
        /// <summary>Grafik Niedrig: Schattenkarte</summary>
        public int lowShadowResolution;
        /// <summary>Grafik Niedrig: Kaskaden</summary>
        public int lowShadowCascades;
        /// <summary>Grafik Mittel: Schattenweite m</summary>
        public float mediumShadowDistance;
        /// <summary>Grafik Mittel: Schattenkarte</summary>
        public int mediumShadowResolution;
        /// <summary>Grafik Mittel: Kaskaden</summary>
        public int mediumShadowCascades;
        /// <summary>Grafik Mittel: Umgebungsverdeckung in halber Auflösung</summary>
        public bool mediumSsaoHalf;
        /// <summary>Fenstermodus: Breite</summary>
        public int windowedWidth;
        /// <summary>Fenstermodus: Höhe</summary>
        public int windowedHeight;
        /// <summary>Belegbare Tasten in Anzeige-Reihenfolge</summary>
        public RebindConfig[] rebind = new RebindConfig[0];
    }
}
