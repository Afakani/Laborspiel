using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Bewegungsablauf des Wettsalutierens (D246), gemeinsam für Direktor und Kommissar: Hand im weiten Bogen an die Mütze,
    /// halten, herunter, Knie hoch, aufstampfen. Wird mit der Zeit schneller, der Kommissar ist einen halben Takt versetzt.
    /// </summary>
    public static class SaluteShow
    {
        /// <summary>Stelle im Takt (0..1), an der der Stiefel aufschlägt.</summary>
        const float SlamAt = 0.9f;

        /// <summary>Takte seit Beginn; second = der Zweite, der im Gegentakt salutiert.</summary>
        public static float Beats(float t, bool second) => Mathf.Max(0f, t) * (3f + Mathf.Max(0f, t) * 0.45f) / (Mathf.PI * 2f) - (second ? 0.5f : 0f);

        /// <summary>Wie oft die Hand schon an der Mütze war.</summary>
        public static int Count(float beats) => Mathf.FloorToInt(beats) + 1;

        /// <summary>Wie oft er schon aufgestampft hat.</summary>
        public static int Stamps(float beats) => Mathf.FloorToInt(beats + 1f - SlamAt);

        /// <summary>Hand: 0 = unten, 1 = an der Mütze.</summary>
        public static float Hand(float beats)
        {
            float u = Mathf.Repeat(beats, 1f);
            return u < 0.5f ? Mathf.SmoothStep(0f, 1f, u / 0.16f) : 1f - Mathf.SmoothStep(0f, 1f, (u - 0.5f) / 0.16f);
        }

        /// <summary>Knie: langsam hoch, schlagartig herunter.</summary>
        public static float Knee(float beats)
        {
            float u = Mathf.Repeat(beats, 1f);
            if (u < 0.5f || u >= SlamAt) return 0f;
            return u < 0.76f ? Mathf.SmoothStep(0f, 1f, (u - 0.5f) / 0.26f) : 1f - Mathf.Pow((u - 0.76f) / (SlamAt - 0.76f), 2f);
        }

        /// <summary>Stauchung direkt nach dem Aufstampfen, klingt schnell ab.</summary>
        public static float Impact(float beats) => beats + 1f - SlamAt < 1f ? 0f : Mathf.Exp(-Mathf.Repeat(beats - SlamAt, 1f) * 9f);

        /// <summary>Höhe der hüpfenden Mütze in m, sie springt mit jedem Takt höher.</summary>
        public static float CapHop(float beats)
        {
            float u = Mathf.Repeat(beats, 1f);
            return u < 0.5f ? 0f : Mathf.Sin((u - 0.5f) * 2f * Mathf.PI) * Mathf.Min(0.5f, 0.08f + Mathf.Max(0f, beats) * 0.055f);
        }

        /// <summary>Drehung der Mütze in der Luft, erst wenn es richtig eskaliert.</summary>
        public static float CapSpin(float beats) => beats < 3f ? 0f : 360f * Mathf.Clamp01((Mathf.Repeat(beats, 1f) - 0.5f) * 2f);
    }
}
