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

        public static void Build(Transform canvas, int segments)
        {
            BuildTopBar(canvas);
            BuildWish(canvas);
            BuildInterrogation(canvas);
        }

        /// <summary>Karte „Verhör“ links in der Mitte, nur sichtbar, solange der Kommissar fragt (D244).</summary>
        public static void BuildInterrogation(Transform canvas)
        {
            var root = Rect(canvas, "InterrogationHud", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 40f), new Vector2(640f, 300f));
            var card = Rect(root, "Card", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var img = card.gameObject.AddComponent<Image>();
            img.color = Panel;
            img.raycastTarget = false;
            var accent = Rect(card, "Accent", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(6f, 0f)).gameObject.AddComponent<Image>();
            accent.color = Red;
            accent.raycastTarget = false;
            var topLeft = new Vector2(0f, 1f);
            var title = Text(card, "Title", 22, Gold, new Vector2(28f, -16f), new Vector2(400f, 34f), TextAlignmentOptions.Left, UiFonts.Bold, topLeft);
            var clock = Text(card, "Clock", 24, Gold, new Vector2(-20f, -16f), new Vector2(110f, 34f), TextAlignmentOptions.Right, UiFonts.Mono, new Vector2(1f, 1f));
            var question = Text(card, "Question", 26, Cream, new Vector2(28f, -56f), new Vector2(588f, 70f), TextAlignmentOptions.TopLeft, UiFonts.Body, topLeft);
            var answers = Text(card, "Answers", 23, Cream, new Vector2(28f, -134f), new Vector2(588f, 152f), TextAlignmentOptions.TopLeft, UiFonts.Body, topLeft);
            answers.paragraphSpacing = 24f;
            var so = new SerializedObject(root.gameObject.AddComponent<InterrogationHud>());
            so.FindProperty("card").objectReferenceValue = card.gameObject;
            so.FindProperty("title").objectReferenceValue = title;
            so.FindProperty("question").objectReferenceValue = question;
            so.FindProperty("answers").objectReferenceValue = answers;
            so.FindProperty("clock").objectReferenceValue = clock;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Karte „Wunsch des Direktors“ rechts oben, nur sichtbar, solange einer läuft (D242).</summary>
        public static void BuildWish(Transform canvas)
        {
            var root = Rect(canvas, "WishHud", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -104f), new Vector2(470f, 84f));
            var card = Rect(root, "Card", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var img = card.gameObject.AddComponent<Image>();
            img.color = Panel;
            img.raycastTarget = false;
            var accent = Rect(card, "Accent", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(6f, 0f)).gameObject.AddComponent<Image>();
            accent.color = Red;
            accent.raycastTarget = false;
            var label = Text(card, "Label", 22, Cream, new Vector2(24f, 0f), new Vector2(340f, 72f), TextAlignmentOptions.Left, UiFonts.Body, new Vector2(0f, 0.5f));
            var clock = Text(card, "Clock", 26, Gold, new Vector2(-20f, 0f), new Vector2(90f, 46f), TextAlignmentOptions.Right, UiFonts.Mono, new Vector2(1f, 0.5f));
            var so = new SerializedObject(root.gameObject.AddComponent<WishHud>());
            so.FindProperty("card").objectReferenceValue = card.gameObject;
            so.FindProperty("label").objectReferenceValue = label;
            so.FindProperty("clock").objectReferenceValue = clock;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildTopBar(Transform canvas)
        {
            // Gut lesbare durchgehende Kopfleiste (54 px, D215; von HudStyle 9-Slice ausgenommen)
            var bar = Rect(canvas, "TopBar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 54f));
            var barImg = bar.gameObject.AddComponent<Image>();
            barImg.color = Panel;
            barImg.raycastTarget = false;

            // Dezente Messing-Unterkante + schmaler Sowjet-Rot-Akzent ganz links
            var under = Rect(bar, "TrimLine", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 3f));
            var underImg = under.gameObject.AddComponent<Image>();
            underImg.color = Trim;
            underImg.raycastTarget = false;

            var accent = Rect(bar, "LeftAccent", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(6f, 0f));
            var accentImg = accent.gameObject.AddComponent<Image>();
            accentImg.color = Red;
            accentImg.raycastTarget = false;

            // Links: TAG 1 · PLAN 1/5
            var leftInfo = Text(bar, "LeftInfo", 25, Cream, new Vector2(24f, 0f), new Vector2(640f, 46f), TextAlignmentOptions.Left, UiFonts.Body, new Vector2(0f, 0.5f));
            leftInfo.characterSpacing = 1.5f;

            // Mitte: Restzeit (prominent, Farbcodierung zur Laufzeit)
            var clock = Text(bar, "Clock", 30, Cream, new Vector2(0f, 0f), new Vector2(220f, 46f), TextAlignmentOptions.Center, UiFonts.Mono, new Vector2(0.5f, 0.5f));

            // Rechts: aktive Rate (wenn > 0) + deutlich lesbare Kasse (SM)
            var cash = Text(bar, "Cash", 28, Gold, new Vector2(-24f, 0f), new Vector2(620f, 46f), TextAlignmentOptions.Right, UiFonts.Mono, new Vector2(1f, 0.5f));

            // Geld-Zahlen steigen rechts unterhalb der Kasse auf (MoneyPopupUI)
            var popup = Text(bar, "MoneyPopup", 24, Gold, new Vector2(-24f, -54f), new Vector2(260f, 36f), TextAlignmentOptions.Right, UiFonts.Mono, new Vector2(1f, 0.5f));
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
            UiFonts.Fit(t, size);
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.text = "";
            return t;
        }
    }
}
