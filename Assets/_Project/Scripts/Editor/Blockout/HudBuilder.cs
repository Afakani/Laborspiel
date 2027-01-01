using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Erzeugt das HUD-Prefab für Phase 3: Fadenkreuz, Maus-Hinweis, Interaktions-Prompt mit Haltebalken,
    /// Kurzmeldungen und Pause-Overlay. Stil: dunkle Industrieschilder, Schrift Creme/Gelb (Art Direction UI).
    /// </summary>
    public static class HudBuilder
    {
        public const string PrefabPath = "Assets/_Project/Prefabs/UI/HUD.prefab";

        static readonly Color Panel = new Color(0.094f, 0.067f, 0.047f, 0.92f);
        static readonly Color Cream = new Color(0.96f, 0.93f, 0.82f);
        static readonly Color Gold = new Color(1f, 0.82f, 0.29f);

        public static GameObject Build() => Build(12);

        public static GameObject Build(int segments)
        {
            var root = new GameObject("HUD", typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            // Bildformat (Laptop 16:10, 4:3, 21:9): Skalierung nach Breite oder Höhe
            root.AddComponent<CanvasAspectFit>();
            root.AddComponent<GraphicRaycaster>();
            // Ausblenden während der Sibirien-Zwischensequenz (D162)
            root.AddComponent<CanvasGroup>();

            // Infektion: grüner Schleier hinter allem, Anzeige oben links (Phase 5)
            var veil = Img("InfectionVeil", root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.27f, 1f, 0.35f, 0f));
            // Selbst-Verkostungs-Schleier (Regenbogen / Übelkeit / Goldglanz, D201)
            Img("TastingOverlay", root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);
            // Game-Feel-Lichtblitz & Hitstop (D200)
            var impactFlash = Img("ImpactFlash", root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);
            var hitFeel = root.AddComponent<HitFeelUI>();
            PlayerBuilder.Set(hitFeel, "flash", impactFlash);
            var badge = Img("InfectionBadge", root.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-170f, -110f), new Vector2(300f, 64f), new Color(0.12f, 0.3f, 0.1f, 0.92f));
            var badgeTitle = Text("Title", badge.rectTransform, "", 26, new Color(0.55f, 1f, 0.45f), new Vector2(0f, 12f), new Vector2(290f, 32f));
            var badgeDeadline = Text("Deadline", badge.rectTransform, "", 20, Cream, new Vector2(0f, -16f), new Vector2(290f, 26f));
            var infHud = root.AddComponent<InfectionHud>();
            PlayerBuilder.Set(infHud, "veil", veil);
            PlayerBuilder.Set(infHud, "badge", badge.gameObject);
            PlayerBuilder.Set(infHud, "title", badgeTitle);
            PlayerBuilder.Set(infHud, "deadline", badgeDeadline);
            badge.gameObject.SetActive(false);

            // Fadenkreuz und Maus-Hinweis
            var crossRoot = Rect("Crosshair", root.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var dot = Img("Dot", crossRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(7f, 7f), new Color(1f, 0.93f, 0.67f, 0.9f));
            dot.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            var hint = Text("MouseHint", crossRoot, "", 22, Cream, new Vector2(0f, -60f), new Vector2(600f, 40f));
            var cross = crossRoot.gameObject.AddComponent<Crosshair>();
            PlayerBuilder.Set(cross, "dot", dot.gameObject);
            PlayerBuilder.Set(cross, "mouseHint", hint);

            // Prompt unten mittig (oberhalb der 6-Slot-Inventarleiste, D172)
            var prompt = Rect("Prompt", root.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 180f), new Vector2(720f, 80f));
            var frame = prompt.gameObject.AddComponent<Image>();
            frame.color = Gold;
            var inner = Img("Inner", prompt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Panel);
            inner.rectTransform.offsetMin = new Vector2(3f, 3f);
            inner.rectTransform.offsetMax = new Vector2(-3f, -3f);
            var label = Text("Label", inner.rectTransform, "", 24, Cream, new Vector2(0f, 9f), new Vector2(672f, 40f));
            var barBg = Img("BarBg", inner.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 15f), new Vector2(672f, 8f), new Color(0.05f, 0.07f, 0.06f));
            var fill = Img("Fill", barBg.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Gold);
            fill.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 0f;
            var promptUi = root.AddComponent<PromptUI>();
            PlayerBuilder.Set(promptUi, "root", prompt.gameObject);
            PlayerBuilder.Set(promptUi, "label", label);
            PlayerBuilder.Set(promptUi, "frame", frame);
            PlayerBuilder.Set(promptUi, "fill", fill);
            BuildInventoryBar(root);
            // Drehzahlbalken der Zentrifuge unter dem Prompt (Zonen werden zur Laufzeit aus der Config gesetzt)
            var gauge = Img("Gauge", prompt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, -18f), new Vector2(672f, 18f), new Color(0.16f, 0.18f, 0.2f));
            var zy = Img("Yellow", gauge.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.69f, 0.54f, 0.1f));
            var zg = Img("Green", gauge.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.18f, 0.75f, 0.29f));
            var zr = Img("Red", gauge.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.75f, 0.16f, 0.12f));
            var needle = Img("Needle", gauge.rectTransform, Vector2.zero, new Vector2(0f, 1f), Vector2.zero, new Vector2(5f, 8f), Color.white);
            promptUi.SetGauge(gauge.gameObject, zy.rectTransform, zg.rectTransform, zr.rectTransform, needle.rectTransform);
            prompt.gameObject.SetActive(false);

            // Kurzmeldungen rechts
            var toastArea = Rect("Toasts", root.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -424f), new Vector2(520f, 400f));
            toastArea.pivot = new Vector2(1f, 1f);
            var layout = toastArea.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperRight;
            layout.spacing = 14f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            var template = BuildToastTemplate(root.transform);
            var toastUi = root.AddComponent<ToastUI>();
            PlayerBuilder.Set(toastUi, "container", toastArea);
            PlayerBuilder.Set(toastUi, "template", template);

            // Kasse, Lager-Chips, Tier-Meter (Phase 4b)
            HudStatusBuilder.Build(root.transform, segments);
            // Quote, Spielwerte, Untertitel, Wutrand (Phase 6)
            HudDayBuilder.BuildHud(root.transform);

            // Infokarte der Mischstation (Hebel stehen im 3D-Raum) und Pult-Panel unter dem Pause-Overlay
            // Infokarte am Bildrand entfällt: Der Klotz-PC an der Mischstation zeigt die Mischung (MixingTerminal)
            PanelUiBuilder.BuildControl(root.transform);
            LogbookUiBuilder.Build(root.transform);

            // Bestellterminal, Start- und Endbildschirm (Phase 6)
            HudDayBuilder.BuildOverlays(root.transform);

            // Einführung vor die Panels (bleibt beim Mischen und am Pult sichtbar), aber unter Pause und Einstellungen
            root.transform.Find("Tutorial").SetAsLastSibling();

            // Industrie-Stil für dunkle HUD- und Panel-Flächen (Art-Pass)
            HudStyle.Apply(root.transform);

            // Pause-Overlay (Knöpfe oberhalb der Untertitelleiste des Direktors)
            var pause = Img("PauseOverlay", root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.08f, 0.016f, 0.024f, 0.6f));
            var title = Text("Title", pause.rectTransform, "", 72, Gold, new Vector2(0f, 165f), new Vector2(900f, 100f));
            var sub = Text("Hint", pause.rectTransform, "", 26, Cream, new Vector2(0f, 95f), new Vector2(900f, 40f));
            var pm = root.AddComponent<PauseMenu>();
            PlayerBuilder.Set(pm, "overlay", pause.gameObject);
            PlayerBuilder.Set(pm, "title", title);
            PlayerBuilder.Set(pm, "hint", sub);
            var logBtn = PanelUiBuilder.MakeButton(pause.rectTransform, "Logbook", Vector2.zero, new Vector2(300f, 60f), PanelUiBuilder.ButtonBg, Gold, 24, false);
            var newsBtn = PanelUiBuilder.MakeButton(pause.rectTransform, "News", Vector2.zero, new Vector2(300f, 60f), PanelUiBuilder.ButtonBg, Gold, 24, false);
            var soundBtn = PanelUiBuilder.MakeButton(pause.rectTransform, "Sound", Vector2.zero, new Vector2(300f, 60f), PanelUiBuilder.ButtonBg, Gold, 24, false);
            var settingsBtn = PanelUiBuilder.MakeButton(pause.rectTransform, "Settings", Vector2.zero, new Vector2(300f, 60f), PanelUiBuilder.ButtonBg, Gold, 24, false);
            var skipBtn = PanelUiBuilder.MakeButton(pause.rectTransform, "SkipTutorial", Vector2.zero, new Vector2(300f, 60f), PanelUiBuilder.ButtonBg, Gold, 22, false);
            var menuBtn = PanelUiBuilder.MakeButton(pause.rectTransform, "MainMenu", Vector2.zero, new Vector2(300f, 60f), PanelUiBuilder.ButtonBg, Gold, 24, false);
            var quitBtn = PanelUiBuilder.MakeButton(pause.rectTransform, "Quit", Vector2.zero, new Vector2(300f, 60f), PanelUiBuilder.ButtonBg, Gold, 24, false);
            var saveHint = Text("SaveHint", pause.rectTransform, "", 20, new Color(0.79f, 0.66f, 0.54f), new Vector2(0f, -262f), new Vector2(1000f, 32f));
            foreach (var (b, x, y) in new[] { (logBtn, -170f, 20f), (newsBtn, 170f, 20f), (soundBtn, -170f, -55f), (settingsBtn, 170f, -55f), (skipBtn, 0f, -205f),
                         (menuBtn, -170f, -130f), (quitBtn, 170f, -130f) })
            {
                var rt = (RectTransform)b.transform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(x, y);
            }
            PlayerBuilder.Set(pm, "logbook", logBtn);
            PlayerBuilder.Set(pm, "news", newsBtn);
            PlayerBuilder.Set(pm, "sound", soundBtn);
            PlayerBuilder.Set(pm, "settings", settingsBtn);
            PlayerBuilder.Set(pm, "mainMenu", menuBtn);
            PlayerBuilder.Set(pm, "quit", quitBtn);
            PlayerBuilder.Set(pm, "saveHint", saveHint);
            PlayerBuilder.Set(pm, "skipTutorial", skipBtn);
            pause.gameObject.SetActive(false);
            HudStyle.StyleButtons(pause.transform);

            // Einstellungen über allem (Hauptmenü und Pause)
            SettingsUiBuilder.Build(root.transform);

            // Während des Staats-TV alles außer Sendung und Pause ausblenden
            var groups = new System.Collections.Generic.List<CanvasGroup>();
            foreach (Transform child in root.transform)
            {
                if (child.name == "NewsOverlay" || child.name == "PauseOverlay" || child.name == "SettingsOverlay" || child.name == "ToastTemplate") continue;
                var g = child.GetComponent<CanvasGroup>();
                if (g == null) g = child.gameObject.AddComponent<CanvasGroup>();
                groups.Add(g);
            }
            root.GetComponentInChildren<NewsUI>(true).SetHud(groups.ToArray());
            return root;
        }

        static GameObject BuildToastTemplate(Transform parent)
        {
            var t = Rect("ToastTemplate", parent, new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(520f, 56f));
            var frame = t.gameObject.AddComponent<Image>();
            frame.color = Cream;
            t.gameObject.AddComponent<CanvasGroup>();
            var fit = t.gameObject.AddComponent<LayoutElement>();
            fit.minHeight = 56f;
            var inner = Img("Inner", t, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Panel);
            inner.rectTransform.offsetMin = new Vector2(2f, 2f);
            inner.rectTransform.offsetMax = new Vector2(-2f, -2f);
            var txt = Text("Text", inner.rectTransform, "", 20, Cream, Vector2.zero, Vector2.zero);
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = new Vector2(20f, 8f);
            txt.rectTransform.offsetMax = new Vector2(-20f, -8f);
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 14f;
            txt.fontSizeMax = 20f;
            t.gameObject.SetActive(false);
            return t.gameObject;
        }

        static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        static Image Img(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color color)
        {
            var rt = Rect(name, parent, anchorMin, anchorMax, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static void BuildInventoryBar(GameObject hudRoot)
        {
            const int count = PultTankLogic.SlotCount;
            const float slotW = 84f, slotH = 74f, gap = 14f, clipW = 164f, clipGap = 26f;
            float slotsW = count * slotW + (count - 1) * gap;
            float totalW = slotsW + clipGap + clipW;
            var bar = Rect("InventoryBar", hudRoot.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 66f), new Vector2(totalW + 36f, slotH + 26f));
            var bg = bar.gameObject.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.05f, 0.04f, 0.84f);
            bg.raycastTarget = false;

            var frames = new Image[count];
            var swatches = new Image[count];
            var labels = new TMP_Text[count];
            float x0 = -totalW * 0.5f + slotW * 0.5f;
            for (int i = 0; i < count; i++)
            {
                float x = x0 + i * (slotW + gap);
                var frame = Img("Slot_" + i, bar, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(slotW, slotH), new Color(0.28f, 0.31f, 0.28f, 0.9f));
                var inner = Img("Inner", frame.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Panel);
                inner.rectTransform.offsetMin = new Vector2(3f, 3f);
                inner.rectTransform.offsetMax = new Vector2(-3f, -3f);
                var swatch = Img("Swatch", inner.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(34f, 34f), new Color(0.12f, 0.13f, 0.12f, 0.45f));
                var num = Text("Num", inner.rectTransform, (i + 1).ToString(), 15, new Color(0.75f, 0.72f, 0.62f), new Vector2(-26f, 22f), new Vector2(22f, 20f));
                num.alignment = TextAlignmentOptions.Left;
                var lbl = Text("Formula", inner.rectTransform, "", 16, Cream, new Vector2(0f, -21f), new Vector2(76f, 22f));
                frames[i] = frame;
                swatches[i] = swatch;
                labels[i] = lbl;
            }

            // Rechts neben dem Inventar: CHECKBOARD-Feld mit Taste TAB darunter (D177)
            float clipX = x0 + (count - 1) * (slotW + gap) + slotW * 0.5f + clipGap + clipW * 0.5f;
            var clipFrame = Img("CheckboardSlot", bar, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(clipX, 0f), new Vector2(clipW, slotH), new Color(0.28f, 0.31f, 0.28f, 0.9f));
            var clipInner = Img("Inner", clipFrame.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Panel);
            clipInner.rectTransform.offsetMin = new Vector2(3f, 3f);
            clipInner.rectTransform.offsetMax = new Vector2(-3f, -3f);
            Text("Name", clipInner.rectTransform, "CHECKBOARD", 16, Cream, new Vector2(0f, 12f), new Vector2(134f, 24f));
            Text("Key", clipInner.rectTransform, "[TAB]", 17, Gold, new Vector2(0f, -15f), new Vector2(134f, 24f));

            var view = hudRoot.AddComponent<InventoryBarView>();
            view.Setup(bar.gameObject, frames, swatches, labels, clipFrame);
            AddLogbookSlot(bar);
        }

        /// <summary>Feld LOGBUCH [L] rechts neben dem Checkboard, die Leiste wächst mit und bleibt mittig (D247).</summary>
        public static void AddLogbookSlot(RectTransform bar)
        {
            const float gap = 14f;
            var clip = (RectTransform)bar.Find("CheckboardSlot");
            float step = clip.sizeDelta.x + gap;
            var slot = (RectTransform)Object.Instantiate(clip.gameObject, bar).transform;
            slot.name = "LogbookSlot";
            slot.anchoredPosition = clip.anchoredPosition + Vector2.right * step;
            bar.sizeDelta += Vector2.right * step;
            foreach (RectTransform child in bar)
                if (child.anchorMin.x == 0.5f && child.anchorMax.x == 0.5f) child.anchoredPosition += Vector2.left * (step * 0.5f);
            var name = slot.Find("Inner/Name").GetComponent<TMP_Text>();
            name.text = "LOGBUCH";
            slot.Find("Inner/Key").GetComponent<TMP_Text>().text = "[L]";
            var badge = Img("New", slot, Vector2.one, Vector2.one, new Vector2(-14f, 4f), new Vector2(96f, 32f), new Color(0.78f, 0.12f, 0.09f));
            badge.rectTransform.localEulerAngles = new Vector3(0f, 0f, -8f);
            var badgeText = Text("Title", badge.rectTransform, "", 19, Cream, Vector2.zero, new Vector2(92f, 28f));
            badge.gameObject.SetActive(false);
            slot.gameObject.AddComponent<LogbookSlot>().Setup(slot.GetComponent<Image>(), name, badge.rectTransform, badgeText);
        }

        static TextMeshProUGUI Text(string name, Transform parent, string text, float size, Color color, Vector2 pos, Vector2 box)
        {
            var rt = Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, box);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = UiFonts.For(name);
            UiFonts.Fit(t, size);
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.text = text;
            t.raycastTarget = false;
            return t;
        }
    }
}
