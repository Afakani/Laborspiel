using System;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Einstellungen des Spielers (GDD 14, Phase 12): Lautstärke Gesamt/Musik/Effekte, Ton aus (M), Mausempfindlichkeit, Kamerawackeln,
    /// Grafik Hoch/Mittel/Niedrig und Vollbild/Fenster (umgesetzt von GraphicsQuality), Springen an/aus, eigene Tastenbelegung. Gespeichert in den PlayerPrefs, Vorgaben und Grenzen aus der Balancing-JSON.
    /// </summary>
    public static class GameSettings
    {
        const string KeyMaster = "pe.master", KeyMusic = "pe.music", KeySfx = "pe.sfx", KeyMuted = "pe.muted",
            KeyMouse = "pe.mouse", KeyHigh = "pe.highQuality", KeyQuality = "pe.quality",KeyShake = "pe.shake", KeyFull = "pe.fullscreen",
            KeyJump = "pe.jump", KeyCreepy = "pe.creepy", KeyBindings = "pe.bindings";

        static GameConfig cfg;

        /// <summary>Eine Einstellung hat sich geändert.</summary>
        public static event Action Changed;

        public static void Init(GameConfig config) => cfg = config;

        public static float Master { get => PlayerPrefs.GetFloat(KeyMaster, 1f); set => SetFloat(KeyMaster, Mathf.Clamp01(value)); }
        public static float Music { get => PlayerPrefs.GetFloat(KeyMusic, cfg != null ? cfg.audio.music : 1f); set => SetFloat(KeyMusic, Mathf.Clamp01(value)); }
        public static float Sfx { get => PlayerPrefs.GetFloat(KeySfx, cfg != null ? cfg.audio.sfx : 1f); set => SetFloat(KeySfx, Mathf.Clamp01(value)); }

        public static bool Muted
        {
            get => PlayerPrefs.GetInt(KeyMuted, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(KeyMuted, value ? 1 : 0);
                Changed?.Invoke();
            }
        }

        /// <summary>Faktor auf die Mausempfindlichkeit aus der Spieler-Config.</summary>
        public static float Mouse
        {
            get => PlayerPrefs.GetFloat(KeyMouse, cfg != null ? cfg.settings.mouseDefault : 1f);
            set => SetFloat(KeyMouse, cfg != null ? Mathf.Clamp(value, cfg.settings.mouseMin, cfg.settings.mouseMax) : value);
        }

        /// <summary>Faktor auf das Kamerawackeln 0..1 (0 = aus).</summary>
        public static float Shake { get => PlayerPrefs.GetFloat(KeyShake, 1f); set => SetFloat(KeyShake, Mathf.Clamp01(value)); }

        /// <summary>Vollbild (randlos) oder Fenster.</summary>
        public static bool Fullscreen
        {
            get => PlayerPrefs.GetInt(KeyFull, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(KeyFull, value ? 1 : 0);
                Changed?.Invoke();
            }
        }

        /// <summary>Grafikstufe: 0 Niedrig, 1 Mittel, 2 Hoch (D168). Alter Schalter Hoch/Niedrig wird übernommen.</summary>
        public static int Quality
        {
            get
            {
                if (PlayerPrefs.HasKey(KeyQuality)) return Mathf.Clamp(PlayerPrefs.GetInt(KeyQuality), QualityLow, QualityHigh);
                return PlayerPrefs.GetInt(KeyHigh, 1) == 1 ? QualityHigh : QualityLow;
            }
            set
            {
                PlayerPrefs.SetInt(KeyQuality, Mathf.Clamp(value, QualityLow, QualityHigh));
                Changed?.Invoke();
            }
        }

        public const int QualityLow = 0, QualityMedium = 1, QualityHigh = 2;

        /// <summary>Springen erlaubt (abschaltbar, damit man nicht aus Versehen springt).</summary>
        public static bool JumpEnabled
        {
            get => PlayerPrefs.GetInt(KeyJump, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(KeyJump, value ? 1 : 0);
                Changed?.Invoke();
            }
        }

        /// <summary>Gruselmodus: Mutationen mit Mäulern, Zähnen und Augen statt der lustigen (D239).</summary>
        public static bool Creepy
        {
            get => PlayerPrefs.GetInt(KeyCreepy, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(KeyCreepy, value ? 1 : 0);
                Changed?.Invoke();
            }
        }

        /// <summary>Eigene Tastenbelegung als JSON der Input-System-Overrides (leer = Standard).</summary>
        public static string Bindings
        {
            get => PlayerPrefs.GetString(KeyBindings, "");
            set
            {
                PlayerPrefs.SetString(KeyBindings, value ?? "");
                Changed?.Invoke();
            }
        }

        static void SetFloat(string key, float v)
        {
            PlayerPrefs.SetFloat(key, v);
            Changed?.Invoke();
        }

        /// <summary>Statisches Ereignis leeren (Play-Start ohne Domain-Reload).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => Changed = null;
    }
}
