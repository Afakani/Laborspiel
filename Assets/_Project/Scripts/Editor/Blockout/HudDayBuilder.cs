using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using P = PlanErfuellt.EditorTools.PanelUiBuilder;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// HUD-Teile für Phase 6: Quoten-Panel links, Spielwerte rechts, Direktor-Untertitel, roter Wutrand,
    /// Bestellterminal, Startbildschirm und Endbildschirm. Stil wie die Panels (dunkles Industrieschild).
    /// </summary>
    public static class HudDayBuilder
    {
        static readonly Color Gold = new Color(1f, 0.82f, 0.29f);
        static readonly Color Green = new Color(0.55f, 1f, 0.45f);
        static readonly Color BarBg = new Color(0.05f, 0.05f, 0.04f, 0.9f);
        static readonly Color Dim = new Color(0.06f, 0.03f, 0.02f, 0.82f);
        static readonly Color MenuBlack = new Color(0.03f, 0.025f, 0.025f);
        static readonly Color MenuWall = new Color(0.2f, 0.18f, 0.17f);
        static readonly Color MenuRed = new Color(0.68f, 0.08f, 0.07f);
        static readonly Color MenuPlate = new Color(0.3f, 0.035f, 0.035f);
        static readonly Color MenuInk = new Color(0.74f, 0.69f, 0.6f);
        static readonly Color MenuFaint = new Color(0.42f, 0.39f, 0.35f);
        static readonly Color MenuLamp = new Color(0.72f, 0.66f, 0.58f);
        const float MenuWallWidth = 800f, MenuMargin = 64f;
        static readonly Color ConfirmBg = new Color(0.16f, 0.32f, 0.12f);
        static readonly Color ConfirmBorder = new Color(0.43f, 1f, 0.29f);

        /// <summary>Elemente unter dem Pause-Overlay (Reihenfolge = Zeichenreihenfolge).</summary>
        public static void BuildHud(Transform canvas)
        {
            P.Init();
            BuildRageBorder(canvas);
            BuildAlarmTint(canvas);
            BuildQuota(canvas);
            BuildSubtitle(canvas);
            BuildBuildBar(canvas);
            BuildTutorial(canvas);
            BuildAlert(canvas);
        }

        /// <summary>Vollbild-Overlays über allem außer der Pause.</summary>
        public static void BuildOverlays(Transform canvas)
        {
            P.Init();
            BuildOrder(canvas);
            BuildCanteen(canvas);
            BuildWardrobe(canvas);
            BuildDayStart(canvas);
            BuildIntro(canvas);
            BuildEnd(canvas);
            BuildNews(canvas);
        }

        // ---------- HUD ----------

        static void BuildRageBorder(Transform canvas)
        {
            var go = new GameObject("RageBorder", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(canvas, false);
            P.Stretch(rt);
            var img = go.AddComponent<RawImage>();
            img.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(LookDevKit.OwnTexDir + "/Vignette.png");
            img.raycastTarget = false;
            img.color = new Color(1f, 0f, 0f, 0f);
            Set(go.AddComponent<RageBorder>(), "border", img);
        }

        /// <summary>Roter Schein beim Rotlicht vor der Kontrolle (D157), wie der Wut-Rahmen als Vignette.</summary>
        static void BuildAlarmTint(Transform canvas)
        {
            var go = new GameObject("AlarmTint", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(canvas, false);
            P.Stretch(rt);
            var img = go.AddComponent<RawImage>();
            img.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(LookDevKit.OwnTexDir + "/Vignette.png");
            img.raycastTarget = false;
            img.color = new Color(1f, 0.08f, 0.04f, 0f);
            img.enabled = false;
            Set(go.AddComponent<AlarmTintUI>(), "tint", img);
        }

        const float QuotaScale = 0.8f;

        static void BuildQuota(Transform canvas)
        {
            var holder = Holder(canvas, "Quota");
            var root = P.Rect(holder, "QuotaPanel", new Vector2(20f, -70f), new Vector2(460f, 286f));
            var frame = root.gameObject.AddComponent<Image>();
            frame.color = P.Border;
            var inner = Bg(root);
            var title = P.Text(inner, "Title", 22, Gold, new Vector2(14f, -8f), new Vector2(430f, 32f), TextAlignmentOptions.Left);
            var panel = holder.gameObject.AddComponent<QuotaPanel>();
            var so = new SerializedObject(panel);
            so.FindProperty("root").objectReferenceValue = root.gameObject;
            so.FindProperty("frame").objectReferenceValue = frame;
            so.FindProperty("title").objectReferenceValue = title;
            var goods = so.FindProperty("goods");
            goods.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                float y = -46f - i * 44f;
                var label = P.Text(inner, "Label_" + i, 19, P.Cream, new Vector2(14f, y), new Vector2(160f, 26f), TextAlignmentOptions.Left);
                var value = P.Text(inner, "Value_" + i, 19, P.Cream, new Vector2(220f, y), new Vector2(222f, 26f), TextAlignmentOptions.Right, P.mono);
                var bg = P.Img(inner, "BarBg_" + i, new Vector2(14f, y - 28f), new Vector2(428f, 9f), BarBg, null, false);
                var fill = P.Img(bg.rectTransform, "Fill", Vector2.zero, new Vector2(428f, 9f), Gold, AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"), false);
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillAmount = 0f;
                var row = goods.GetArrayElementAtIndex(i);
                row.FindPropertyRelative("label").objectReferenceValue = label;
                row.FindPropertyRelative("value").objectReferenceValue = value;
                row.FindPropertyRelative("fill").objectReferenceValue = fill;
            }
            var hint = P.Text(inner, "Hint", 16, P.Muted, new Vector2(14f, -186f), new Vector2(430f, 50f), TextAlignmentOptions.TopLeft);
            hint.textWrappingMode = TMPro.TextWrappingModes.Normal;
            so.FindProperty("hint").objectReferenceValue = hint;
            so.ApplyModifiedPropertiesWithoutUndo();
            // kompakter: ganzes Planfenster auf 80 % (Drehpunkt oben links bleibt)
            root.localScale = new Vector3(QuotaScale, QuotaScale, 1f);
            root.gameObject.SetActive(false);
        }

        /// <summary>Warnmeldung oben in der Bildmitte: farbiger Rahmen, dunkler Grund, große Schrift.</summary>
        static void BuildAlert(Transform canvas)
        {
            var holder = Holder(canvas, "Alert");
            var go = new GameObject("Box", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            var rt = (RectTransform)go.transform;
            rt.SetParent(holder, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, 190f);
            rt.sizeDelta = new Vector2(1120f, 96f);
            var frame = go.GetComponent<Image>();
            frame.raycastTarget = false;
            var inner = new GameObject("Inner", typeof(RectTransform), typeof(Image));
            var irt = (RectTransform)inner.transform;
            irt.SetParent(rt, false);
            P.Stretch(irt);
            irt.offsetMin = new Vector2(5f, 5f);
            irt.offsetMax = new Vector2(-5f, -5f);
            var bg = inner.GetComponent<Image>();
            bg.color = new Color(0.08f, 0.03f, 0.02f, 0.92f);
            bg.raycastTarget = false;
            var text = P.Text(irt, "Text", 32, P.Cream, new Vector2(18f, -6f), new Vector2(1074f, 76f), TextAlignmentOptions.Center);
            text.textWrappingMode = TMPro.TextWrappingModes.Normal;
            text.enableAutoSizing = true;
            text.fontSizeMin = 18f;
            text.fontSizeMax = 32f;
            var group = go.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            var ui = holder.gameObject.AddComponent<AlertUI>();
            Set(ui, "root", go);
            Set(ui, "frame", frame);
            Set(ui, "text", text);
            Set(ui, "group", group);
        }

        static void BuildSubtitle(Transform canvas)
        {
            var holder = Holder(canvas, "Subtitle");
            var go = new GameObject("Box", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(holder, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 244f);
            rt.sizeDelta = new Vector2(1240f, 72f);
            go.AddComponent<Image>().color = new Color(0.06f, 0.03f, 0.02f, 0.85f);
            var text = P.Text(rt, "Text", 26, P.Cream, new Vector2(28f, -10f), new Vector2(1184f, 52f), TextAlignmentOptions.Center);
            text.enableAutoSizing = true;
            text.fontSizeMin = 16f;
            text.fontSizeMax = 26f;
            var ui = holder.gameObject.AddComponent<SubtitleUI>();
            Set(ui, "root", go);
            Set(ui, "text", text);
        }

        // ---------- Bestellterminal ----------

        static void BuildOrder(Transform canvas)
        {
            var holder = Holder(canvas, "OrderOverlay");
            var root = FullScreen(holder, "Screen", Dim);
            var frame = CenterFrame(root, "Frame", new Vector2(1060f, 830f));
            var title = P.Text(frame, "Title", 34, Gold, new Vector2(30f, -20f), new Vector2(1000f, 46f), TextAlignmentOptions.Left);
            var info = P.Text(frame, "Info", 18, P.Cream, new Vector2(30f, -68f), new Vector2(730f, 30f), TextAlignmentOptions.Left);
            UiFonts.Fit(info, 18);
            var pending = P.Text(frame, "Pending", 16, P.Muted, new Vector2(30f, -98f), new Vector2(730f, 28f), TextAlignmentOptions.Left);
            UiFonts.Fit(pending, 16);
            var recommend = P.MakeButton(frame, "Recommend", new Vector2(-30f, -68f), new Vector2(240f, 48f), ConfirmBg, ConfirmBorder, 18, true);
            // Spaltenköpfe über den Zeilen
            var headItem = P.Text(frame, "HeadItem", 15, P.Muted, new Vector2(40f, -138f), new Vector2(300f, 24f), TextAlignmentOptions.Left);
            var headStock = P.Text(frame, "HeadStock", 15, P.Muted, new Vector2(594f, -138f), new Vector2(110f, 24f), TextAlignmentOptions.Center);
            var headCount = P.Text(frame, "HeadCount", 15, P.Muted, new Vector2(754f, -138f), new Vector2(160f, 24f), TextAlignmentOptions.Center);
            var headPrice = P.Text(frame, "HeadPrice", 15, P.Muted, new Vector2(924f, -138f), new Vector2(100f, 24f), TextAlignmentOptions.Right);
            var ui = holder.gameObject.AddComponent<OrderTerminalUI>();
            var so = new SerializedObject(ui);
            so.FindProperty("panelId").stringValue = "order";
            so.FindProperty("root").objectReferenceValue = root;
            so.FindProperty("title").objectReferenceValue = title;
            so.FindProperty("info").objectReferenceValue = info;
            so.FindProperty("pending").objectReferenceValue = pending;
            var rows = so.FindProperty("rows");
            rows.arraySize = OrderLogic.Items;
            for (int i = 0; i < OrderLogic.Items; i++)
            {
                float y = -166f - i * 80f;
                var rowBg = P.Img(frame, "Row_" + i, new Vector2(24f, y), new Vector2(1012f, 74f), new Color(0.12f, 0.1f, 0.07f, 0.9f), null, false);
                var name = P.Text(rowBg.rectTransform, "Name", 24, P.Cream, new Vector2(16f, -6f), new Vector2(420f, 32f), TextAlignmentOptions.Left);
                var desc = P.Text(rowBg.rectTransform, "Desc", 15, P.Muted, new Vector2(16f, -40f), new Vector2(560f, 26f), TextAlignmentOptions.Left);
                desc.enableAutoSizing = true;
                desc.fontSizeMin = 11f;
                desc.fontSizeMax = 15f;
                var stock = P.Text(rowBg.rectTransform, "Stock", 20, P.Muted, new Vector2(570f, -22f), new Vector2(110f, 30f), TextAlignmentOptions.Center, P.mono);
                var minus = P.MakeButton(rowBg.rectTransform, "Minus", new Vector2(730f, -14f), new Vector2(46f, 46f), P.ButtonBg, P.Border, 28, true);
                var count = P.Text(rowBg.rectTransform, "Count", 26, Color.white, new Vector2(780f, -18f), new Vector2(60f, 38f), TextAlignmentOptions.Center, P.mono);
                var plus = P.MakeButton(rowBg.rectTransform, "Plus", new Vector2(844f, -14f), new Vector2(46f, 46f), P.ButtonBg, P.Border, 28, true);
                minus.GetComponentInChildren<TMP_Text>().text = "−";
                plus.GetComponentInChildren<TMP_Text>().text = "+";
                var price = P.Text(rowBg.rectTransform, "Price", 18, Gold, new Vector2(900f, -24f), new Vector2(100f, 26f), TextAlignmentOptions.Right, P.mono);
                var r = rows.GetArrayElementAtIndex(i);
                r.FindPropertyRelative("name").objectReferenceValue = name;
                r.FindPropertyRelative("desc").objectReferenceValue = desc;
                r.FindPropertyRelative("stock").objectReferenceValue = stock;
                r.FindPropertyRelative("count").objectReferenceValue = count;
                r.FindPropertyRelative("price").objectReferenceValue = price;
                r.FindPropertyRelative("minus").objectReferenceValue = minus;
                r.FindPropertyRelative("plus").objectReferenceValue = plus;
            }
            var sum = P.Text(frame, "Sum", 22, P.Cream, new Vector2(30f, -750f), new Vector2(520f, 40f), TextAlignmentOptions.Left, P.mono);
            var close = P.MakeButton(frame, "Close", new Vector2(-420f, -740f), new Vector2(170f, 62f), P.ButtonBg, Gold, 22, false);
            var confirm = P.MakeButton(frame, "Confirm", new Vector2(-30f, -740f), new Vector2(370f, 62f), ConfirmBg, ConfirmBorder, 24, false);
            so.FindProperty("closeButton").objectReferenceValue = close;
            so.FindProperty("closeLabel").objectReferenceValue = close.GetComponentInChildren<TMP_Text>();
            so.FindProperty("headItem").objectReferenceValue = headItem;
            so.FindProperty("headStock").objectReferenceValue = headStock;
            so.FindProperty("headCount").objectReferenceValue = headCount;
            so.FindProperty("headPrice").objectReferenceValue = headPrice;
            so.FindProperty("countNone").colorValue = P.Muted;
            so.FindProperty("countOrdered").colorValue = Green;
            so.FindProperty("recommend").objectReferenceValue = recommend;
            so.FindProperty("recommendLabel").objectReferenceValue = recommend.GetComponentInChildren<TMP_Text>();
            so.FindProperty("sum").objectReferenceValue = sum;
            so.FindProperty("confirm").objectReferenceValue = confirm;
            so.FindProperty("confirmLabel").objectReferenceValue = confirm.GetComponentInChildren<TMP_Text>();
            so.ApplyModifiedPropertiesWithoutUndo();
            AlbumUiBuilder.AddShop(ui);
        }

        /// <summary>Auftragskarte zu Schichtbeginn (DayStartUI): Tagessoll groß, Ablauf, Hinweise, Start-Knopf.</summary>
        static void BuildDayStart(Transform canvas)
        {
            var holder = Holder(canvas, "DayStartOverlay");
            var root = FullScreen(holder, "Screen", Dim);
            var frame = CenterFrame(root, "Frame", new Vector2(1040f, 800f));
            var title = P.Text(frame, "Title", 40, Gold, new Vector2(40f, -26f), new Vector2(960f, 56f), TextAlignmentOptions.Center);
            var sub = P.Text(frame, "GoalHead", 20, P.Head, new Vector2(40f, -88f), new Vector2(960f, 30f), TextAlignmentOptions.Center);
            sub.characterSpacing = 6f;
            var ui = holder.gameObject.AddComponent<DayStartUI>();
            var so = new SerializedObject(ui);
            so.FindProperty("panelId").stringValue = "dayStart";
            so.FindProperty("root").objectReferenceValue = root;
            so.FindProperty("title").objectReferenceValue = title;
            var goods = so.FindProperty("goods");
            goods.arraySize = 3;
            var cols = new[] { new Color(0.93f, 0.95f, 1f), new Color(1f, 0.86f, 0.45f), new Color(1f, 0.55f, 0.5f) };
            for (int i = 0; i < 3; i++)
            {
                var box = P.Img(frame, "Goal_" + i, new Vector2(60f + i * 310f, -128f), new Vector2(290f, 110f), new Color(0.12f, 0.1f, 0.07f, 0.95f), null, false);
                var g = P.Text(box.rectTransform, "Text", 40, cols[i], new Vector2(22f, -24f), new Vector2(246f, 60f), TextAlignmentOptions.Center, P.mono);
                g.enableAutoSizing = true;
                g.fontSizeMin = 22f;
                g.fontSizeMax = 40f;
                goods.GetArrayElementAtIndex(i).objectReferenceValue = g;
            }
            var time = P.Text(frame, "Time", 22, P.Cream, new Vector2(40f, -250f), new Vector2(960f, 32f), TextAlignmentOptions.Center);
            var steps = P.Text(frame, "Steps", 22, P.Cream, new Vector2(70f, -300f), new Vector2(900f, 200f), TextAlignmentOptions.TopLeft);
            steps.textWrappingMode = TMPro.TextWrappingModes.Normal;
            steps.enableAutoSizing = true;
            steps.fontSizeMin = 15f;
            steps.fontSizeMax = 22f;
            var notes = P.Text(frame, "Notes", 20, Gold, new Vector2(70f, -510f), new Vector2(900f, 170f), TextAlignmentOptions.TopLeft);
            notes.textWrappingMode = TMPro.TextWrappingModes.Normal;
            notes.enableAutoSizing = true;
            notes.fontSizeMin = 14f;
            notes.fontSizeMax = 20f;
            var start = P.MakeButton(frame, "Start", new Vector2(-310f, -704f), new Vector2(420f, 72f), ConfirmBg, ConfirmBorder, 28, false);
            so.FindProperty("time").objectReferenceValue = time;
            so.FindProperty("steps").objectReferenceValue = steps;
            so.FindProperty("notes").objectReferenceValue = notes;
            so.FindProperty("startButton").objectReferenceValue = start;
            so.FindProperty("startLabel").objectReferenceValue = start.GetComponentInChildren<TMP_Text>();
            so.FindProperty("goalHead").objectReferenceValue = sub;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Speisekarte der Kantine (CanteenUI): drei Gerichte als große Knöpfe, aktueller Schub, Schließen.</summary>
        static void BuildCanteen(Transform canvas)
        {
            var holder = Holder(canvas, "CanteenOverlay");
            var root = FullScreen(holder, "Screen", Dim);
            var frame = CenterFrame(root, "Frame", new Vector2(820f, 640f));
            var title = P.Text(frame, "Title", 34, Gold, new Vector2(30f, -20f), new Vector2(760f, 46f), TextAlignmentOptions.Left);
            var info = P.Text(frame, "Info", 18, P.Cream, new Vector2(30f, -72f), new Vector2(760f, 56f), TextAlignmentOptions.TopLeft);
            info.textWrappingMode = TMPro.TextWrappingModes.Normal;
            var current = P.Text(frame, "Current", 20, Green, new Vector2(30f, -132f), new Vector2(760f, 30f), TextAlignmentOptions.Left);
            var ui = holder.gameObject.AddComponent<CanteenUI>();
            var so = new SerializedObject(ui);
            so.FindProperty("panelId").stringValue = "canteen";
            so.FindProperty("root").objectReferenceValue = root;
            so.FindProperty("title").objectReferenceValue = title;
            so.FindProperty("info").objectReferenceValue = info;
            so.FindProperty("current").objectReferenceValue = current;
            const int count = 3;
            var meals = so.FindProperty("meals");
            var names = so.FindProperty("mealNames");
            var descs = so.FindProperty("mealDescs");
            meals.arraySize = names.arraySize = descs.arraySize = count;
            for (int i = 0; i < count; i++)
            {
                var b = P.MakeButton(frame, "Meal_" + i, new Vector2(30f, -178f - i * 118f), new Vector2(760f, 106f), P.ButtonBg, Gold, 18, false);
                b.GetComponentInChildren<TMP_Text>().text = "";
                var name = P.Text(b.transform, "Name", 30, P.Cream, new Vector2(22f, -12f), new Vector2(716f, 40f), TextAlignmentOptions.Left);
                var desc = P.Text(b.transform, "Desc", 20, Gold, new Vector2(22f, -58f), new Vector2(716f, 32f), TextAlignmentOptions.Left, P.mono);
                meals.GetArrayElementAtIndex(i).objectReferenceValue = b;
                names.GetArrayElementAtIndex(i).objectReferenceValue = name;
                descs.GetArrayElementAtIndex(i).objectReferenceValue = desc;
            }
            var close = P.MakeButton(frame, "Close", new Vector2(-30f, -560f), new Vector2(220f, 58f), P.ButtonBg, Gold, 22, false);
            so.FindProperty("closeButton").objectReferenceValue = close;
            so.FindProperty("closeLabel").objectReferenceValue = close.GetComponentInChildren<TMP_Text>();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Farbauswahl für die Uniform des Direktors (WardrobeUI): rechts vier Zeilen mit Farbfeldern, links bleibt die Puppe frei.</summary>
        static void BuildWardrobe(Transform canvas)
        {
            const int rows = 4, perRow = 4;
            const float swatch = 92f, gap = 22f, rowHeight = 148f, top = -168f;
            var holder = Holder(canvas, "WardrobeOverlay");
            var root = FullScreen(holder, "Screen", Color.clear);
            var frame = CenterFrame(root, "Frame", new Vector2(720f, 940f));
            frame.anchoredPosition = new Vector2(500f, 0f);
            var ui = holder.gameObject.AddComponent<WardrobeUI>();
            var so = new SerializedObject(ui);
            so.FindProperty("panelId").stringValue = "wardrobe";
            so.FindProperty("root").objectReferenceValue = root;
            so.FindProperty("title").objectReferenceValue = P.Text(frame, "Title", 34, Gold, new Vector2(40f, -28f), new Vector2(640f, 46f), TextAlignmentOptions.Left);
            var info = P.Text(frame, "Info", 20, P.Cream, new Vector2(40f, -82f), new Vector2(640f, 62f), TextAlignmentOptions.TopLeft);
            info.textWrappingMode = TMPro.TextWrappingModes.Normal;
            so.FindProperty("info").objectReferenceValue = info;
            var names = so.FindProperty("rowNames");
            var buttons = so.FindProperty("swatches");
            var fills = so.FindProperty("fills");
            var marks = so.FindProperty("marks");
            names.arraySize = rows;
            buttons.arraySize = fills.arraySize = marks.arraySize = rows * perRow;
            for (int r = 0; r < rows; r++)
            {
                float y = top - r * rowHeight;
                names.GetArrayElementAtIndex(r).objectReferenceValue = P.Text(frame, "Row_" + r, 22, P.Cream, new Vector2(40f, y), new Vector2(640f, 30f), TextAlignmentOptions.Left);
                for (int i = 0; i < perRow; i++)
                {
                    int k = r * perRow + i;
                    var pos = new Vector2(40f + i * (swatch + gap), y - 38f);
                    var b = P.MakeButton(frame, $"Swatch_{r}_{i}", pos, new Vector2(swatch, 72f), Color.white, P.Muted, 18, false);
                    b.GetComponentInChildren<TMP_Text>().text = "";
                    var mark = P.Img(frame, $"Mark_{r}_{i}", pos + new Vector2(0f, -78f), new Vector2(swatch, 6f), Gold, null, false);
                    buttons.GetArrayElementAtIndex(k).objectReferenceValue = b;
                    fills.GetArrayElementAtIndex(k).objectReferenceValue = b.transform.Find("Bg").GetComponent<Image>();
                    marks.GetArrayElementAtIndex(k).objectReferenceValue = mark.gameObject;
                }
            }
            var comment = P.Text(frame, "Comment", 20, Gold, new Vector2(40f, -768f), new Vector2(640f, 62f), TextAlignmentOptions.TopLeft);
            comment.textWrappingMode = TMPro.TextWrappingModes.Normal;
            so.FindProperty("comment").objectReferenceValue = comment;
            var reset = P.MakeButton(frame, "Reset", new Vector2(40f, -848f), new Vector2(300f, 60f), P.ButtonBg, P.Muted, 22, false);
            so.FindProperty("resetButton").objectReferenceValue = reset;
            so.FindProperty("resetLabel").objectReferenceValue = reset.GetComponentInChildren<TMP_Text>();
            var close = P.MakeButton(frame, "Close", new Vector2(380f, -848f), new Vector2(300f, 60f), ConfirmBg, ConfirmBorder, 22, false);
            so.FindProperty("closeButton").objectReferenceValue = close;
            so.FindProperty("closeLabel").objectReferenceValue = close.GetComponentInChildren<TMP_Text>();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Leiste des Baumodus unten (Prototyp #build): Titel, fünf Maschinen, Abriss.</summary>
        static void BuildBuildBar(Transform canvas)
        {
            var holder = Holder(canvas, "BuildBar");
            var bar = new GameObject("Bar", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)bar.transform;
            rt.SetParent(holder, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 20f);
            rt.sizeDelta = new Vector2(1600f, 176f);
            bar.GetComponent<Image>().color = P.Bg;
            var title = P.Text(rt, "Title", 22, Gold, new Vector2(20f, -8f), new Vector2(800f, 30f), TextAlignmentOptions.Left);

            var ui = holder.gameObject.AddComponent<BuildUI>();
            var so = new SerializedObject(ui);
            var tools = so.FindProperty("tools");
            const int count = 5;
            tools.arraySize = count;
            for (int i = 0; i <= count; i++)
            {
                var b = P.MakeButton(rt, i < count ? "Tool" + i : "Sell", new Vector2(20f + i * 261f, -44f), new Vector2(251f, 120f), P.ButtonBg, P.Border, 18, true);
                b.GetComponentInChildren<TMP_Text>().text = "";
                var name = P.Text(b.transform, "Name", 20, P.Cream, new Vector2(10f, -8f), new Vector2(231f, 28f), TextAlignmentOptions.Left);
                var price = P.Text(b.transform, "Price", 18, Gold, new Vector2(10f, -38f), new Vector2(231f, 26f), TextAlignmentOptions.Left, P.mono);
                var desc = P.Text(b.transform, "Desc", 15, P.Muted, new Vector2(10f, -66f), new Vector2(231f, 48f), TextAlignmentOptions.TopLeft);
                desc.textWrappingMode = TMPro.TextWrappingModes.Normal;
                var e = i < count ? tools.GetArrayElementAtIndex(i) : so.FindProperty("sell");
                e.FindPropertyRelative("button").objectReferenceValue = b;
                e.FindPropertyRelative("frame").objectReferenceValue = b.GetComponent<Image>();
                e.FindPropertyRelative("name").objectReferenceValue = name;
                e.FindPropertyRelative("price").objectReferenceValue = price;
                e.FindPropertyRelative("desc").objectReferenceValue = desc;
            }
            so.FindProperty("root").objectReferenceValue = bar;
            so.FindProperty("title").objectReferenceValue = title;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- Start- und Endbildschirm ----------

        static void BuildIntro(Transform canvas)
        {
            var holder = Holder(canvas, "IntroOverlay");

            // ---------- Hauptmenü als Plakat (D220): links dunkler Beton mit Titel und Menüzeilen, rechts der Direktor im Halbdunkel ----------
            var menu = FullScreen(holder, "Screen", MenuBlack);
            var mrt = (RectTransform)menu.transform;

            // rechts: Direktor bildfüllend, Seitenverhältnis bleibt bei jeder Auflösung
            var photo = new GameObject("Photo", typeof(RectTransform), typeof(RectMask2D));
            var prt = (RectTransform)photo.transform;
            prt.SetParent(mrt, false);
            P.Stretch(prt);
            prt.offsetMin = new Vector2(MenuWallWidth, 0f);
            var director = Raw(prt, "Director", "Director.png", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, MenuLamp);
            var fit = director.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 1024f / 640f;
            P.Stretch(Raw(prt, "Shade", "MenuShade.png", Vector2.zero, Vector2.one, Vector2.zero, Color.white).rectTransform);
            var lamp = new GameObject("Lamp", typeof(RectTransform), typeof(Image));
            lamp.transform.SetParent(prt, false);
            P.Stretch((RectTransform)lamp.transform);
            var lampShade = lamp.GetComponent<Image>();
            lampShade.color = new Color(0f, 0f, 0f, 0f);
            lampShade.raycastTarget = false;
            lamp.AddComponent<UiLampFlicker>().Setup(lampShade);

            var plate = Anchored(mrt, "CaptionPlate", new Vector2(1f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(520f, 52f), MenuPlate);
            plate.pivot = new Vector2(1f, 0f);
            var caption = P.Text(plate, "Caption", 26, MenuInk, new Vector2(24f, -4f), new Vector2(472f, 44f), TextAlignmentOptions.Center);

            // links: Betonwand, zum Rand hin dunkler
            var wall = Raw(mrt, "Wall", "EmblemGold.png", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(MenuWallWidth, 0f), MenuWall);
            wall.texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/PolyHaven/concrete_wall_006/concrete_wall_006_Albedo.jpg");
            wall.uvRect = new Rect(0f, 0f, 0.74f, 1f);
            var panel = wall.rectTransform;
            panel.pivot = new Vector2(0f, 0.5f);
            panel.anchoredPosition = Vector2.zero;
            var emblem = P.Rect(panel, "Emblem", new Vector2(MenuMargin, -56f), new Vector2(130f, 130f));
            var gear = Raw(emblem, "Gear", "EmblemGear.png", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(130f, 130f), MenuRed);
            gear.gameObject.AddComponent<UiSpin>();
            Raw(emblem, "Wheat", "EmblemWheat.png", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(130f, 130f), MenuRed);

            var mTitle = P.Text(panel, "Title", 156, MenuRed, new Vector2(MenuMargin, -206f), new Vector2(MenuWallWidth - 2f * MenuMargin, 310f), TextAlignmentOptions.TopLeft);
            mTitle.fontStyle = FontStyles.UpperCase;
            mTitle.textWrappingMode = TMPro.TextWrappingModes.Normal;
            mTitle.lineSpacing = -4f;
            P.Img(panel, "Bar", new Vector2(MenuMargin, -530f), new Vector2(MenuWallWidth - 2f * MenuMargin, 10f), MenuRed, null, false);
            var slogan = P.Text(panel, "Slogan", 27, MenuInk, new Vector2(MenuMargin, -556f), new Vector2(MenuWallWidth - 2f * MenuMargin, 40f), TextAlignmentOptions.Left);

            var col = P.Rect(panel, "Buttons", new Vector2(MenuMargin, -640f), new Vector2(MenuWallWidth - 2f * MenuMargin, 330f));
            var vl = col.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 8f;
            vl.childAlignment = TextAnchor.UpperLeft;
            vl.childControlWidth = vl.childControlHeight = false;
            vl.childForceExpandWidth = vl.childForceExpandHeight = false;
            var cont = MenuEntry(col, "Continue", MenuRed, UiFonts.Bold);
            var newGame = MenuEntry(col, "NewGame", MenuInk, UiFonts.Body);
            var settings = MenuEntry(col, "Settings", MenuInk, UiFonts.Body);
            var quit = MenuEntry(col, "Quit", MenuInk, UiFonts.Body);
            var footer = P.Text(panel, "Footer", 16, MenuFaint, new Vector2(MenuMargin, -1024f), new Vector2(MenuWallWidth - 2f * MenuMargin, 26f), TextAlignmentOptions.Left);

            // ---------- Eröffnungsszene nach „Neues Spiel“ (D221): der Direktor im Lampenlicht, unten sein Text ----------
            var root = FullScreen(holder, "Screen", MenuBlack);
            var speaker = BuildSpeaker((RectTransform)root.transform);
            var speech = new GameObject("Speech", typeof(RectTransform), typeof(Image));
            var frame = (RectTransform)speech.transform;
            frame.SetParent(root.transform, false);
            frame.anchorMin = new Vector2(0f, 0f);
            frame.anchorMax = new Vector2(1f, 0f);
            frame.pivot = new Vector2(0.5f, 0f);
            frame.sizeDelta = new Vector2(0f, 330f);
            speech.GetComponent<Image>().color = new Color(MenuBlack.r, MenuBlack.g, MenuBlack.b, 0.96f);
            var inner = P.Rect(frame, "Inner", Vector2.zero, new Vector2(1400f, 330f));
            inner.anchorMin = inner.anchorMax = inner.pivot = new Vector2(0.5f, 1f);
            var title = P.Text(inner, "Title", 24, MenuRed, new Vector2(0f, -28f), new Vector2(1100f, 34f), TextAlignmentOptions.Left);
            var sub = P.Text(inner, "Subtitle", 20, MenuFaint, new Vector2(1200f, -28f), new Vector2(200f, 34f), TextAlignmentOptions.Right, P.mono);
            var body = P.Text(inner, "Body", 34, MenuInk, new Vector2(0f, -76f), new Vector2(1400f, 140f), TextAlignmentOptions.TopLeft);
            body.textWrappingMode = TMPro.TextWrappingModes.Normal;
            var controls = P.Text(inner, "Controls", 18, MenuFaint, new Vector2(0f, -240f), new Vector2(520f, 60f), TextAlignmentOptions.Left);
            controls.textWrappingMode = TMPro.TextWrappingModes.Normal;
            var row = P.Rect(inner, "Buttons", new Vector2(0f, -240f), new Vector2(1400f, 60f));
            var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 24f;
            hl.childAlignment = TextAnchor.MiddleRight;
            hl.childControlWidth = hl.childControlHeight = false;
            hl.childForceExpandWidth = hl.childForceExpandHeight = false;
            var back = P.MakeButton(row, "Back", Vector2.zero, new Vector2(200f, 60f), MenuBlack, MenuFaint, 24, false);
            var noTut = P.MakeButton(row, "StartNoTutorial", Vector2.zero, new Vector2(280f, 60f), MenuBlack, MenuFaint, 24, false);
            var start = P.MakeButton(row, "Start", Vector2.zero, new Vector2(320f, 60f), MenuPlate, MenuRed, 28, false);

            var ui = holder.gameObject.AddComponent<IntroUI>();
            var so = new SerializedObject(ui);
            so.FindProperty("menuRoot").objectReferenceValue = menu;
            so.FindProperty("menuTitle").objectReferenceValue = mTitle;
            so.FindProperty("slogan").objectReferenceValue = slogan;
            so.FindProperty("caption").objectReferenceValue = caption;
            so.FindProperty("footer").objectReferenceValue = footer;
            so.FindProperty("cont").objectReferenceValue = cont;
            so.FindProperty("newGame").objectReferenceValue = newGame;
            so.FindProperty("settings").objectReferenceValue = settings;
            so.FindProperty("quit").objectReferenceValue = quit;
            so.FindProperty("root").objectReferenceValue = root;
            so.FindProperty("title").objectReferenceValue = title;
            so.FindProperty("subtitle").objectReferenceValue = sub;
            so.FindProperty("body").objectReferenceValue = body;
            so.FindProperty("start").objectReferenceValue = start;
            so.FindProperty("startLabel").objectReferenceValue = start.GetComponentInChildren<TMP_Text>();
            so.FindProperty("back").objectReferenceValue = back;
            so.FindProperty("startNoTutorial").objectReferenceValue = noTut;
            so.FindProperty("speaker").objectReferenceValue = speaker;
            so.FindProperty("controls").objectReferenceValue = controls;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Direktor aus seinen Ebenen (Lage aus DirectorRig.json), darüber Schatten und flackernde Lampe.</summary>
        static IntroDirector BuildSpeaker(RectTransform parent)
        {
            var json = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText("Assets/_Project/Art/Textures/LookDev/DirectorRig.json"));
            var canvas = json["canvas"].ToObject<float[]>();
            var neck = json["neck"].ToObject<float[]>();
            var mid = new Vector2(0.5f, 0.5f);
            var size = new Vector2(canvas[0], canvas[1]);

            var stage = Raw(parent, "Director", "Dir_Body.png", mid, mid, size, MenuLamp).rectTransform;
            stage.anchoredPosition = new Vector2(0f, 60f);
            Vector2 Px(float x, float y) => new Vector2(x - canvas[0] * 0.5f, canvas[1] * 0.5f - y);
            var head = new GameObject("Head", typeof(RectTransform)).GetComponent<RectTransform>();
            head.SetParent(stage, false);
            head.anchoredPosition = Px(neck[0], neck[1]);
            RawImage Part(string tex)
            {
                var r = json["parts"][tex].ToObject<float[]>();
                var img = Raw(head, tex, tex + ".png", mid, mid, new Vector2(r[2] - r[0], r[3] - r[1]), MenuLamp);
                img.rectTransform.pivot = mid;
                img.rectTransform.anchoredPosition = Px((r[0] + r[2]) * 0.5f, (r[1] + r[3]) * 0.5f) - head.anchoredPosition;
                return img;
            }
            Part("Dir_Head");
            Part("Dir_Eyes");
            var mouth = Part("Dir_Mouth1");
            var lids = Part("Dir_Lids");
            var browL = Part("Dir_BrowL");
            var browR = Part("Dir_BrowR");
            Part("Dir_Glasses");

            // Schatten etwas größer als das Bild, damit dessen Kanten im Dunkeln verschwinden
            Raw(parent, "Shade", "MenuShade.png", mid, mid, size + new Vector2(8f, 8f), Color.white).rectTransform.anchoredPosition = stage.anchoredPosition;
            var lamp = FullScreen(parent, "Lamp", Color.clear).GetComponent<Image>();
            lamp.raycastTarget = false;
            lamp.gameObject.AddComponent<UiLampFlicker>().Setup(lamp);

            var d = stage.gameObject.AddComponent<IntroDirector>();
            var so = new SerializedObject(d);
            so.FindProperty("head").objectReferenceValue = head;
            so.FindProperty("mouth").objectReferenceValue = mouth;
            so.FindProperty("lids").objectReferenceValue = lids.gameObject;
            so.FindProperty("browL").objectReferenceValue = browL.rectTransform;
            so.FindProperty("browR").objectReferenceValue = browR.rectTransform;
            var frames = so.FindProperty("mouthFrames");
            frames.arraySize = 4;
            for (int i = 0; i < 4; i++)
                frames.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Textures/LookDev/Dir_Mouth{i}.png");
            so.ApplyModifiedPropertiesWithoutUndo();
            return d;
        }

        /// <summary>Menüzeile ohne Kasten: großer Text, beim Überfahren ein roter Balken links.</summary>
        static Button MenuEntry(RectTransform parent, string name, Color ink, TMP_FontAsset font)
        {
            var size = new Vector2(MenuWallWidth - 2f * MenuMargin, 56f);
            var rt = P.Rect(parent, name, Vector2.zero, size);
            // unsichtbare Trefferfläche
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = hit;
            var mark = P.Img(rt, "Mark", new Vector2(0f, -8f), new Vector2(10f, 40f), Color.clear, null, false);
            P.Text(rt, "Label", 34, ink, new Vector2(28f, -4f), new Vector2(size.x - 28f, 48f), TextAlignmentOptions.Left, font);
            var fx = rt.gameObject.AddComponent<ButtonHoverFx>();
            fx.Setup(mark);
            var so = new SerializedObject(fx);
            so.FindProperty("hoverColor").colorValue = MenuRed;
            so.FindProperty("pressColor").colorValue = MenuInk;
            so.ApplyModifiedPropertiesWithoutUndo();
            return b;
        }

        /// <summary>Einführung: Zielkasten oben in der Mitte und Pfeil zur Station (TutorialUI).</summary>
        static void BuildTutorial(Transform canvas)
        {
            var holder = Holder(canvas, "Tutorial");
            var box = new GameObject("Box", typeof(RectTransform), typeof(Image));
            var brt = (RectTransform)box.transform;
            brt.SetParent(holder, false);
            brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(0.5f, 1f);
            brt.anchoredPosition = new Vector2(0f, -138f);
            brt.sizeDelta = new Vector2(1080f, 156f);
            // grüner Rahmen, dunkle Innenfläche (bekommt das Metallschild aus HudStyle)
            var boxFrame = box.GetComponent<Image>();
            boxFrame.color = Green;
            var inner = new GameObject("Inner", typeof(RectTransform), typeof(Image));
            var irt = (RectTransform)inner.transform;
            irt.SetParent(brt, false);
            irt.anchorMin = Vector2.zero;
            irt.anchorMax = Vector2.one;
            irt.offsetMin = new Vector2(3f, 3f);
            irt.offsetMax = new Vector2(-3f, -3f);
            inner.GetComponent<Image>().color = new Color(0.05f, 0.04f, 0.03f, 0.97f);
            var stripe = new GameObject("Stripe", typeof(RectTransform), typeof(Image));
            var srt = (RectTransform)stripe.transform;
            srt.SetParent(brt, false);
            srt.anchorMin = new Vector2(0f, 0f);
            srt.anchorMax = new Vector2(0f, 1f);
            srt.pivot = new Vector2(0f, 0.5f);
            srt.sizeDelta = new Vector2(12f, 0f);
            stripe.GetComponent<Image>().color = Green;
            var title = P.Text(brt, "Title", 22, Green, new Vector2(36f, -16f), new Vector2(1010f, 30f), TextAlignmentOptions.Left);
            title.characterSpacing = 6f;
            var text = P.Text(brt, "Text", 30, Color.white, new Vector2(36f, -54f), new Vector2(1010f, 84f), TextAlignmentOptions.TopLeft);
            text.textWrappingMode = TMPro.TextWrappingModes.Normal;
            text.enableAutoSizing = true;
            text.fontSizeMin = 20f;
            text.fontSizeMax = 30f;

            var marker = new GameObject("Marker", typeof(RectTransform));
            var mrt = (RectTransform)marker.transform;
            mrt.SetParent(holder, false);
            mrt.anchorMin = mrt.anchorMax = mrt.pivot = new Vector2(0.5f, 0.5f);
            mrt.sizeDelta = new Vector2(84f, 84f);
            var arrow = Raw(mrt, "Arrow", "Arrow.png", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(76f, 76f), Green);
            arrow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            var dist = P.Text(mrt, "Distance", 24, Green, new Vector2(-40f, -62f), new Vector2(144f, 28f), TextAlignmentOptions.Center, P.mono);
            dist.rectTransform.anchorMin = dist.rectTransform.anchorMax = dist.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            dist.rectTransform.anchoredPosition = new Vector2(0f, -58f);

            var ui = holder.gameObject.AddComponent<TutorialUI>();
            var so = new SerializedObject(ui);
            so.FindProperty("box").objectReferenceValue = box;
            so.FindProperty("title").objectReferenceValue = title;
            so.FindProperty("text").objectReferenceValue = text;
            so.FindProperty("marker").objectReferenceValue = mrt;
            so.FindProperty("arrow").objectReferenceValue = arrow.rectTransform;
            so.FindProperty("distance").objectReferenceValue = dist;
            so.FindProperty("frame").objectReferenceValue = boxFrame;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Leuchtpfeile am Boden zum Ziel (TutorialPath)
            var path = holder.gameObject.AddComponent<TutorialPath>();
            var pso = new SerializedObject(path);
            pso.FindProperty("material").objectReferenceValue = LookDevKit.Additive("LD_TutorialArrow", "Arrow.png", new Color(0.35f, 1f, 0.4f, 0.9f), true);
            pso.ApplyModifiedPropertiesWithoutUndo();

            // Grünes X-Ray-Highlight durch Wände (TutorialHighlight, D212)
            var hl = holder.gameObject.AddComponent<TutorialHighlight>();
            var hso = new SerializedObject(hl);
            hso.FindProperty("xrayMaterial").objectReferenceValue = BuildTutorialXRayMaterial();
            hso.ApplyModifiedPropertiesWithoutUndo();
        }

        static Material BuildTutorialXRayMaterial()
        {
            const string path = "Assets/_Project/Art/Materials/LookDev/M_TutorialXRay.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find("Custom/TutorialXRay");
            if (mat == null && sh != null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat != null && sh != null && mat.shader != sh)
            {
                mat.shader = sh;
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        /// <summary>Bild aus einer eigenen Textur (RawImage, ändert die Import-Einstellung der 3D-Textur nicht).</summary>
        static RawImage Raw(RectTransform parent, string name, string file, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, anchorMin.y == anchorMax.y ? anchorMin.y : 0.5f);
            rt.sizeDelta = size;
            var img = go.GetComponent<RawImage>();
            img.texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/LookDev/" + file);
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static void BuildEnd(Transform canvas)
        {
            var holder = Holder(canvas, "EndOverlay");
            var root = FullScreen(holder, "Screen", new Color(0.07f, 0.035f, 0.025f, 0.95f));
            var frame = CenterFrame(root, "Frame", new Vector2(1200f, 860f));
            var title = P.Text(frame, "Title", 58, Gold, new Vector2(40f, -30f), new Vector2(1120f, 80f), TextAlignmentOptions.Center);
            var text = P.Text(frame, "Text", 22, P.Cream, new Vector2(80f, -120f), new Vector2(1040f, 110f), TextAlignmentOptions.Top);
            text.textWrappingMode = TMPro.TextWrappingModes.Normal;
            var labels = P.Text(frame, "StatLabels", 22, P.Muted, new Vector2(120f, -260f), new Vector2(460f, 420f), TextAlignmentOptions.TopRight);
            var values = P.Text(frame, "StatValues", 22, P.Cream, new Vector2(620f, -260f), new Vector2(460f, 420f), TextAlignmentOptions.TopLeft, P.mono);
            labels.lineSpacing = values.lineSpacing = 12f;
            var again = P.MakeButton(frame, "Again", new Vector2(410f, -760f), new Vector2(380f, 68f), ConfirmBg, ConfirmBorder, 26, false);
            // Parole wie ein Plakatstreifen (Sibirien, D162), sonst ausgeblendet
            var sloganBar = P.Img(frame, "SloganBar", new Vector2(120f, -630f), new Vector2(960f, 80f), new Color(0.72f, 0.1f, 0.08f), null, false);
            var slogan = P.Text(sloganBar.rectTransform, "Slogan", 28, P.Cream, new Vector2(20f, -8f), new Vector2(920f, 64f), TextAlignmentOptions.Center);
            slogan.textWrappingMode = TMPro.TextWrappingModes.Normal;
            slogan.fontStyle = FontStyles.Italic;
            sloganBar.gameObject.SetActive(false);
            var ui = holder.gameObject.AddComponent<EndScreenUI>();
            var so = new SerializedObject(ui);
            so.FindProperty("root").objectReferenceValue = root;
            so.FindProperty("title").objectReferenceValue = title;
            so.FindProperty("text").objectReferenceValue = text;
            so.FindProperty("statLabels").objectReferenceValue = labels;
            so.FindProperty("statValues").objectReferenceValue = values;
            so.FindProperty("again").objectReferenceValue = again;
            so.FindProperty("sloganBar").objectReferenceValue = sloganBar.gameObject;
            so.FindProperty("slogan").objectReferenceValue = slogan;
            so.FindProperty("againLabel").objectReferenceValue = again.GetComponentInChildren<TMP_Text>();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Bauchbinde des Staats-TV (GDD 11): Sender oben links, unten Kennung, Zeitzeile, Schlagzeile, Laufband, „Weiter“.</summary>
        static void BuildNews(Transform canvas)
        {
            var holder = Holder(canvas, "NewsOverlay");
            var root = new GameObject("Root", typeof(RectTransform));
            var rootRt = (RectTransform)root.transform;
            rootRt.SetParent(holder, false);
            P.Stretch(rootRt);

            var channel = P.Text(rootRt, "Channel", 26, Color.white, new Vector2(40f, -30f), new Vector2(900f, 40f), TextAlignmentOptions.Left);
            channel.characterSpacing = 4f;

            // Band unten
            var band = Anchored(rootRt, "Band", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 250f), new Color(0.04f, 0.05f, 0.12f, 0.92f));
            band.pivot = new Vector2(0.5f, 0f);
            var tagBox = Anchored(band, "TagBox", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -20f), new Vector2(420f, 64f), new Color(0.82f, 0.1f, 0.1f));
            tagBox.pivot = new Vector2(0f, 1f);
            var tag = P.Text(tagBox, "Tag", 38, Color.white, new Vector2(16f, -6f), new Vector2(390f, 52f), TextAlignmentOptions.Left);
            tag.enableAutoSizing = true;
            tag.fontSizeMin = 20f;
            tag.fontSizeMax = 38f;
            var year = P.Text(band, "Year", 22, P.Muted, new Vector2(480f, -38f), new Vector2(1000f, 30f), TextAlignmentOptions.Left, P.mono);
            var head = P.Text(band, "Head", 40, Gold, new Vector2(40f, -96f), new Vector2(1840f, 96f), TextAlignmentOptions.TopLeft);
            head.textWrappingMode = TMPro.TextWrappingModes.Normal;
            head.enableAutoSizing = true;
            head.fontSizeMin = 26f;
            head.fontSizeMax = 40f;

            // Laufband
            var strip = Anchored(band, "TickerStrip", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 48f), new Color(0.6f, 0.05f, 0.06f));
            strip.pivot = new Vector2(0.5f, 0f);
            strip.gameObject.AddComponent<RectMask2D>();
            var track = new GameObject("Track", typeof(RectTransform));
            var trackRt = (RectTransform)track.transform;
            trackRt.SetParent(strip, false);
            trackRt.anchorMin = trackRt.anchorMax = new Vector2(0f, 0.5f);
            trackRt.pivot = new Vector2(0f, 0.5f);
            trackRt.sizeDelta = new Vector2(4000f, 48f);
            var ticker = new GameObject("Ticker", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            ticker.transform.SetParent(trackRt, false);
            P.Stretch(ticker.rectTransform);
            ticker.font = UiFonts.Body;
            ticker.fontSize = 24;
            ticker.color = P.Cream;
            ticker.alignment = TextAlignmentOptions.MidlineLeft;
            ticker.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            ticker.raycastTarget = false;

            var skip = P.MakeButton(rootRt, "Skip", new Vector2(-40f, -30f), new Vector2(220f, 56f), ConfirmBg, ConfirmBorder, 24, false);
            var news = holder.gameObject.AddComponent<NewsUI>();
            news.Setup(root, tag, head, year, channel, trackRt, ticker, skip, tagBox.GetComponent<Image>());
            AlbumUiBuilder.AddPreview(news);
        }

        /// <summary>Bild mit frei gesetzten Ankern.</summary>
        static RectTransform Anchored(Transform parent, string name, Vector2 min, Vector2 max, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        // ---------- Hilfen ----------

        /// <summary>Immer aktives, bildschirmfüllendes Halteobjekt für ein UI-Skript, dessen Inhalt ein- und ausgeblendet wird.</summary>
        static RectTransform Holder(Transform canvas, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(canvas, false);
            P.Stretch(rt);
            return rt;
        }

        static RectTransform Bg(RectTransform frame)
        {
            var inner = new GameObject("Bg", typeof(RectTransform), typeof(Image));
            var irt = (RectTransform)inner.transform;
            irt.SetParent(frame, false);
            P.Stretch(irt);
            irt.offsetMin = new Vector2(2f, 2f);
            irt.offsetMax = new Vector2(-2f, -2f);
            inner.GetComponent<Image>().color = P.Bg;
            return irt;
        }

        static GameObject FullScreen(Transform canvas, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(canvas, false);
            P.Stretch(rt);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = true;
            return go;
        }

        /// <summary>Rahmen mittig im Bildschirm; Kinder werden oben links verankert (P.Rect).</summary>
        static RectTransform CenterFrame(GameObject parent, string name, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent.transform, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = P.Border;
            var inner = Bg(rt);
            inner.GetComponent<Image>().raycastTarget = false;
            return rt;
        }

        static void Set(Object target, string field, Object value) => PlayerBuilder.Set(target, field, value);
    }
}
