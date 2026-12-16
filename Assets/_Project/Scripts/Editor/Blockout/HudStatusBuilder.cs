using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// HUD-Teile für Phase 4b (GDD 7.6): obere Leiste mit Marke, Kasse, Rate, Tag/Plan; Lager-Chips links oben;
    /// Tier-Meter links unten mit 12 Segmenten je Wert.
    /// </summary>
    public static class HudStatusBuilder
    {
        static readonly Color Panel = new Color(0.06f, 0.05f, 0.04f, 0.88f);
        static readonly Color Red = new Color(0.76f, 0.14f, 0.12f, 0.92f);
        static readonly Color Cream = new Color(0.96f, 0.93f, 0.82f);
        static readonly Color Muted = new Color(0.74f, 0.66f, 0.54f);
        static readonly Color Gold = new Color(1f, 0.82f, 0.29f);
        static readonly Color Trim = new Color(0.46f, 0.37f, 0.23f, 0.72f);

        static TMP_FontAsset font, mono;

        public static void Build(Transform canvas, int segments)
        {
            font = FontAssetCreator.Ensure($"{BlockoutKit.FontDir}/Oswald/Oswald-Bold.ttf", $"{BlockoutKit.FontDir}/Oswald/Oswald-Bold SDF.asset");
            mono = FontAssetCreator.Ensure($"{BlockoutKit.FontDir}/JetBrainsMono/JetBrainsMono-Bold.ttf", $"{BlockoutKit.FontDir}/JetBrainsMono/JetBrainsMono-Bold SDF.asset");
            BuildTopBar(canvas);
        }

        static void BuildTopBar(Transform canvas)
        {
            // Schlanke durchgehende Kopfleiste (36 px, D196): unter 40 px bleibt sie frei vom klobigen 9-Slice-Schild
            var bar = Rect(canvas, "TopBar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 36f));
            var barImg = bar.gameObject.AddComponent<Image>();
            barImg.color = Panel;
            barImg.raycastTarget = false;

            // Dezente Messing-Unterkante + schmaler Sowjet-Rot-Akzent ganz links
            var under = Rect(bar, "TrimLine", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 2f));
            var underImg = under.gameObject.AddComponent<Image>();
            underImg.color = Trim;
            underImg.raycastTarget = false;

            var accent = Rect(bar, "LeftAccent", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(4f, 0f));
            var accentImg = accent.gameObject.AddComponent<Image>();
            accentImg.color = Red;
            accentImg.raycastTarget = false;

            // Links: TAG 1 · PLAN 1/5 (oder im Level-Modus LEVEL n/max + Fortschritt)
            var leftInfo = Text(bar, "LeftInfo", 18, Cream, new Vector2(20f, 0f), new Vector2(560f, 32f), TextAlignmentOptions.Left, font, new Vector2(0f, 0.5f));
            leftInfo.characterSpacing = 1.5f;

            // Mitte: Restzeit (prominent, Farbcodierung zur Laufzeit)
            var clock = Text(bar, "Clock", 22, Cream, new Vector2(0f, 0f), new Vector2(160f, 32f), TextAlignmentOptions.Center, mono, new Vector2(0.5f, 0.5f));

            // Rechts: aktive Rate (wenn > 0) + Geld (oder ∞ SM · KREATIV) in einem rechtsbündigen Feld für perfekten Abstand
            var cash = Text(bar, "Cash", 19, Gold, new Vector2(-20f, 0f), new Vector2(460f, 32f), TextAlignmentOptions.Right, mono, new Vector2(1f, 0.5f));

            // Geld-Zahlen steigen rechts unterhalb der Kasse auf (MoneyPopupUI)
            var popup = Text(bar, "MoneyPopup", 20, Gold, new Vector2(-20f, -34f), new Vector2(220f, 30f), TextAlignmentOptions.Right, mono, new Vector2(1f, 0.5f));
            var pop = bar.gameObject.AddComponent<MoneyPopupUI>();
            var pso = new SerializedObject(pop);
            pso.FindProperty("template").objectReferenceValue = popup;
            pso.ApplyModifiedPropertiesWithoutUndo();

            var hud = bar.gameObject.AddComponent<HudTopBar>();
            var so = new SerializedObject(hud);
            so.FindProperty("leftInfo").objectReferenceValue = leftInfo;
            so.FindProperty("clock").objectReferenceValue = clock;
            so.FindProperty("cash").objectReferenceValue = cash;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static RectTransform Rect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        static TextMeshProUGUI Text(Transform parent, string name, float size, Color color, Vector2 pos, Vector2 box, TextAlignmentOptions align, TMP_FontAsset f, Vector2 anchor)
        {
            var rt = Rect(parent, name, anchor, anchor, anchor, pos, box);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = f;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.text = "";
            return t;
        }
    }
}
