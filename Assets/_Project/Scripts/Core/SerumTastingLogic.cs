using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>Ergebnis einer eigenen Serum-Verkostung am Verkostungsgerät (D201).</summary>
    public struct TastingEffect
    {
        public int effA;
        public int effB;
        public bool neutralized;
        public bool soberCure;
        public bool ultimate;
        public string title;
        public string toast;
        public float duration;
        public float heightOffset;
        public float speedMult;
        public float wobbleDeg;
        public float wobbleFreq;
        public float rainbowIntensity;
        public float nauseaGreen;
        public int pukeBursts;
        public bool rainbowPuke;
        public float fovPump;
        public bool cowHallucination;
        public bool directorScold;
        public bool goldenGlow;
    }

    /// <summary>
    /// Reine Logik für das Selbst-Verkosten eigener Seren (bis 4×4, D201):
    /// Stabilisator (C) senkt Wachstum (A) und Laktation (B) jeweils um C ab (z. B. 1A+1B+1C -> 0/0, passiert nichts;
    /// 2A+2B+1C -> 1/1; 2A+0B+0C -> 2/0). Reine Stabilisator-Seren kurieren laufende Effekte sofort.
    /// </summary>
    public static class SerumTastingLogic
    {
        public static TastingEffect Evaluate(Serum serum)
        {
            if (serum == null) return Neutral("Nichts im Tank.", false);

            if (serum.IsUltimate)
            {
                return new TastingEffect
                {
                    ultimate = true,
                    title = "GOLDENER PLAN-RAUSCH",
                    toast = "GOLDENER PLAN-RAUSCH: Du schmeckst die Zukunft des Sozialismus! (+Tempo & Goldglanz)",
                    duration = 14f,
                    heightOffset = 0.45f,
                    speedMult = 1.35f,
                    wobbleDeg = 1.5f,
                    wobbleFreq = 1.2f,
                    rainbowIntensity = 0.16f,
                    fovPump = 4f,
                    goldenGlow = true
                };
            }

            var d = serum.dose;
            int effA = Mathf.Clamp(d.A - d.C, 0, 4);
            int effB = Mathf.Clamp(d.B - d.C, 0, 4);

            // Stabilisator hat alles neutralisiert (z. B. 1A+1B+1C oder reines C)
            if (effA == 0 && effB == 0)
            {
                bool hadActive = d.A > 0 || d.B > 0;
                string msg = hadActive
                    ? "Neutralisiert: Der Stabilisator hat jeden Effekt geschluckt. Schmeckt nach lauwarmem Leitungswasser."
                    : "Reiner Stabilisator: Schmeckt wie Kreide. Dein Magen ist sofort wieder ruhig.";
                return Neutral(msg, d.C > 0);
            }

            // Basis-Werte aus den beiden Achsen A (Wachstum 0..4) und B (Laktation 0..4)
            float[] heights = { 0f, 0.38f, 0.78f, 1.15f, 1.45f };
            float[] aSpeed = { 1f, 0.88f, 0.74f, 0.60f, 0.48f };
            float[] bSpeed = { 1f, 0.94f, 0.84f, 0.74f, 0.64f };
            float[] wobbles = { 0f, 3.2f, 6.5f, 10.5f, 14.5f };
            float[] rainbows = { 0f, 0f, 0.20f, 0.40f, 0.56f };
            int[] bursts = { 0, 1, 3, 5, 7 };

            float height = heights[effA];
            float speed = Mathf.Clamp(aSpeed[effA] * bSpeed[effB], 0.42f, 1f);
            float wobble = wobbles[effB] + (effA >= 3 ? 1.5f : 0f);
            float wobbleFreq = effB >= 3 ? 2.1f : 1.4f;
            float rainbow = rainbows[effB];
            if (effA >= 2 && effB >= 2) rainbow = Mathf.Min(0.62f, rainbow + 0.10f);
            float nausea = effB == 1 ? 0.18f : effB == 2 ? 0.24f : 0f;
            int puke = bursts[effB];
            bool rainbowPuke = effB >= 3 || (effA >= 2 && effB >= 2);
            float fovPump = effB >= 3 ? 6f + effB : (effA >= 2 && effB >= 2 ? 4f : 0f);
            float duration = 9f + (effA + effB) * 1.0f;

            string title = NameFor(effA, effB);
            string quip = QuipFor(effA, effB);

            return new TastingEffect
            {
                effA = effA,
                effB = effB,
                title = title,
                toast = $"{title}: {quip}",
                duration = duration,
                heightOffset = height,
                speedMult = speed,
                wobbleDeg = wobble,
                wobbleFreq = wobbleFreq,
                rainbowIntensity = rainbow,
                nauseaGreen = nausea,
                pukeBursts = puke,
                rainbowPuke = rainbowPuke,
                fovPump = fovPump,
                cowHallucination = effB >= 4 || (effA >= 3 && effB >= 3),
                directorScold = effB >= 2 && effA >= 2
            };
        }

        static TastingEffect Neutral(string msg, bool cure) => new TastingEffect
        {
            neutralized = true,
            soberCure = cure,
            title = "KEIN EFFEKT",
            toast = msg,
            speedMult = 1f
        };

        static string NameFor(int a, int b)
        {
            if (b == 0)
            {
                return a switch
                {
                    1 => "WACHSTUMSSCHUB I",
                    2 => "LABOR-RIESE II",
                    3 => "BETON-KOLOSS III",
                    _ => "GIGANT-ÜBERDOSIS IV"
                };
            }
            if (a == 0)
            {
                return b switch
                {
                    1 => "MAGENGRUMMELN I",
                    2 => "MILCH-ÜBELKEIT II",
                    3 => "REGENBOGEN-WÜRGER III",
                    _ => "LAKTAT-DELIRIUM IV"
                };
            }
            // Kombinationsmatrix 1×1 bis 4×4
            return (a, b) switch
            {
                (1, 1) => "MILCH-RIESE LIGHT (1×1)",
                (2, 1) => "GÄR-GIGANT (2×1)",
                (1, 2) => "SCHWINDEL-SCHLUCK (1×2)",
                (2, 2) => "SOZIALISTISCHER SCHÜTTELFROST (2×2)",
                (3, 1) => "SCHWERER MAGEN-KOLOSS (3×1)",
                (1, 3) => "PSYCHEDELISCHER SCHLUCKAUF (1×3)",
                (3, 2) => "KOLLAPS-COCKTAIL (3×2)",
                (2, 3) => "REGENBOGEN-TAUMEL (2×3)",
                (3, 3) => "PSYCHEDELISCHER KOLOSS (3×3)",
                (4, 1) => "DECKENKRATZER MIT SODBBRENNEN (4×1)",
                (1, 4) => "EUTER-HALLUZINATION (1×4)",
                (4, 2) => "ZEITLUPEN-BRECHREIZ (4×2)",
                (2, 4) => "FARBEN-DELIRIUM (2×4)",
                (4, 3) => "ATOM-EUTER-TRIP (4×3)",
                (3, 4) => "KALEIDOSKOP-KATASTROPHE (3×4)",
                _ => "PLANÜBERERFÜLLUNG TOTAL (4×4)"
            };
        }

        static string QuipFor(int a, int b)
        {
            if (b == 0)
            {
                return a switch
                {
                    1 => "Du wirst spürbar größer. Der Kittel spannt.",
                    2 => "Du überragst die ganze Halle – und läufst wie durch Beton.",
                    3 => "Deine Knie knacken bedrohlich. Jeder Schritt ist Schwerstarbeit.",
                    _ => "Kopf fast an den Deckenrohren! Du bist jetzt selbst das Forschungsobjekt."
                };
            }
            if (a == 0)
            {
                return b switch
                {
                    1 => "Uff... das war ein Fehler. Einmal kräftig würgen!",
                    2 => "Alles dreht sich – dein Magen kapituliert mehrfach.",
                    3 => "Die Welt leuchtet in Regenbogenfarben und dein Magen revoltiert!",
                    _ => "Du siehst verbotene Regenbogenfarben und hörst Kühe flüstern."
                };
            }
            return (a, b) switch
            {
                (1, 1) => "Ein Stück größer und ein kleiner Milch-Rülpser.",
                (2, 1) => "Riesig, träge und ein sehr unruhiger Magen.",
                (1, 2) => "Leicht gewachsen, aber der Boden fährt Achterbahn.",
                (2, 2) => "Groß, langsam, Regenbogen-Schimmer und Würgereiz!",
                (3, 1) => "Massiver Koloss mit akutem Sodbrennen.",
                (1, 3) => "Alles bunt! Dein Magen sendet Regenbogen-Grüße.",
                (3, 2) => "Gigantisch, bleischwer und drei kräftige Wellen Übelkeit.",
                (2, 3) => "Groß und völlig im Regenbogen-Taumel!",
                (3, 3) => "Kolossale Größe, voller Regenbogen-Rausch und buntes Kotzen!",
                (4, 1) => "Fast an der Hallendecke – und dein Magen murrt dumpf.",
                (1, 4) => "Totaler Milch-Rausch: Regenbogen überall und Muhen im Kopf!",
                (4, 2) => "Maximale Größe im Zeitlupen-Schritt mit ordentlich Brechreiz.",
                (2, 4) => "Riesig und komplett im bunten Regenbogen-Delirium!",
                (4, 3) => "Gigant im Regenbogen-Sturm – der Hallenboden leidet!",
                (3, 4) => "Alles schwankt, leuchtet in allen Farben und muht!",
                _ => "Maximalgröße, Zeitlupe, Regenbogen-Fontäne! Selbst der Direktor schaut weg."
            };
        }
    }
}
