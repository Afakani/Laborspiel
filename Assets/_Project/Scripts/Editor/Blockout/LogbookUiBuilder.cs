using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using P = PlanErfuellt.EditorTools.PanelUiBuilder;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Forschungslogbuch (GDD 12, D261) als aufgeschlagenes altes Laborheft: Doppelseite aus Tools/gen_logbook_art.py,
    /// Handschrift auf den Linien, Papierreiter zum Blättern, fürs Album und zum Schließen. Eintrags- und
    /// Abschnittsvorlage werden zur Laufzeit vervielfältigt.
    /// </summary>
    public static class LogbookUiBuilder
    {
        const string TexDir = "Assets/_Project/Art/Textures/LookDev";
        const string FontDir = BlockoutKit.FontDir + "/Caveat";
        /// <summary>Maße der Heftseiten, passend zu RULE0 und RULE in Tools/gen_logbook_art.py.</summary>
        const float PageTop = 126f - HandwritingText.Rule, PageW = 700f, LeftX = 126f, RightX = 966f;
        const int Rows = 22;

        internal static readonly Color Ink = new Color(0.05f, 0.07f, 0.22f);
        static readonly Color InkSoft = new Color(0.14f, 0.13f, 0.24f);
        internal static readonly Color Pencil = new Color(0.72f, 0.1f, 0.08f);
        static readonly Color Tab = new Color(0.83f, 0.75f, 0.56f);

        internal static TMP_FontAsset Hand => FontAssetCreator.Ensure($"{FontDir}/Caveat-Regular.ttf", $"{FontDir}/Caveat-Regular SDF.asset");
        internal static TMP_FontAsset HandBold => FontAssetCreator.Ensure($"{FontDir}/Caveat-Bold.ttf", $"{FontDir}/Caveat-Bold SDF.asset");

        /// <summary>Nur das Logbuch samt Album im vorhandenen HUD-Prefab neu bauen.</summary>
        [MenuItem("Plan erfüllt/Logbuch: neu ins HUD setzen")]
        public static void PatchHud()
        {
            var hud = PrefabUtility.LoadPrefabContents(HudBuilder.PrefabPath);
            var old = hud.transform.Find("PanelLogbook");
            int at = old.GetSiblingIndex();
            Object.DestroyImmediate(old.gameObject);
            Build(hud.transform).transform.SetSiblingIndex(at);
            PrefabUtility.SaveAsPrefabAsset(hud, HudBuilder.PrefabPath);
            PrefabUtility.UnloadPrefabContents(hud);
        }

        public static LogbookPanel Build(Transform canvas)
        {
            P.Init();
            var host = new GameObject("PanelLogbook", typeof(RectTransform));
            host.transform.SetParent(canvas, false);
            P.Stretch((RectTransform)host.transform);

            var root = new GameObject("Root", typeof(RectTransform));
            var rootRt = (RectTransform)root.transform;
            rootRt.SetParent(host.transform, false);
            rootRt.anchorMin = rootRt.anchorMax = rootRt.pivot = new Vector2(0.5f, 0.5f);
            rootRt.anchoredPosition = new Vector2(0f, -18f);
            rootRt.sizeDelta = new Vector2(1720f, 960f);

            // Papierreiter stecken hinter dem Heft und schauen oben heraus
            var album = TabButton(rootRt, "AlbumButton", new Vector2(-330f, 40f), new Vector2(330f, 64f), 1.2f);
            var close = TabButton(rootRt, "Close", new Vector2(-50f, 38f), new Vector2(250f, 64f), -0.9f);
            var paper = P.Img(rootRt, "Paper", Vector2.zero, new Vector2(1720f, 960f), Color.white, LoadSprite("LogbookSpread.png"), false).rectTransform;

            var title = Write(paper, "Title", HandBold, 46f, Ink, new Vector2(LeftX, -49f), PageW);
            var counts = Write(paper, "Counts", Hand, 29f, InkSoft, new Vector2(RightX, -46f), PageW);

            var list = P.Rect(paper, "Pages", Vector2.zero, new Vector2(1720f, 960f));
            var left = P.Rect(list, "Left", new Vector2(LeftX, -PageTop), new Vector2(PageW, Rows * HandwritingText.Rule));
            var right = P.Rect(list, "Right", new Vector2(RightX, -PageTop), new Vector2(PageW, Rows * HandwritingText.Rule));

            // Abschnitt: Rotstift, groß
            var section = Write(left, "SectionTemplate", HandBold, 36f, Pencil, Vector2.zero, PageW);
            var card = BuildCard(left);

            var prev = CornerButton(paper, "Prev", new Vector2(LeftX, -890f), TextAlignmentOptions.Left);
            var next = CornerButton(paper, "Next", new Vector2(-54f - 60f, -890f), TextAlignmentOptions.Right);
            var pageLeft = Label(paper, "PageLeft", Hand, 28f, InkSoft, new Vector2(440f, -894f), new Vector2(80f, 40f), TextAlignmentOptions.Center);
            var pageRight = Label(paper, "PageRight", Hand, 28f, InkSoft, new Vector2(1270f, -894f), new Vector2(80f, 40f), TextAlignmentOptions.Center);

            var panel = host.AddComponent<LogbookPanel>();
            var so = new SerializedObject(panel);
            so.FindProperty("panelId").stringValue = "logbook";
            void Ref(string n, Object o) => so.FindProperty(n).objectReferenceValue = o;
            Ref("root", root);
            Ref("title", title);
            Ref("counts", counts);
            Ref("sectionTemplate", section);
            Ref("closeButton", close);
            Ref("closeLabel", close.GetComponentInChildren<TMP_Text>());
            Ref("albumButton", album);
            Ref("albumLabel", album.GetComponentInChildren<TMP_Text>());
            Ref("prevButton", prev);
            Ref("prevLabel", prev.GetComponentInChildren<TMP_Text>());
            Ref("nextButton", next);
            Ref("nextLabel", next.GetComponentInChildren<TMP_Text>());
            Ref("pageLeft", pageLeft);
            Ref("pageRight", pageRight);
            Ref("leftPage", left);
            Ref("rightPage", right);
            Ref("cardTemplate", card);
            Ref("listView", list.gameObject);
            so.FindProperty("rowsPerPage").intValue = Rows;
            so.ApplyModifiedPropertiesWithoutUndo();
            AlbumUiBuilder.AddAlbum(panel);
            return panel;
        }

        /// <summary>Eintragsvorlage: links Schrift, rechts Skizze.</summary>
        static LogbookCard BuildCard(RectTransform parent)
        {
            var rt = P.Rect(parent, "CardTemplate", Vector2.zero, new Vector2(PageW, HandwritingText.Rule));
            var sk = P.Rect(rt, "Sketch", new Vector2(PageW - 198f, -2f), new Vector2(200f, 200f));
            var frame = SpriteImg(sk, "Frame", "SketchFrame.png", Vector2.zero, new Vector2(202f, 202f));
            var animal = SpriteImg(sk, "Animal", "SketchCow.png", Vector2.zero, new Vector2(204f, 204f));
            var udder = SpriteImg(animal.rectTransform, "Udder", "SketchUdder.png", new Vector2(4f, -33f), new Vector2(59f, 59f));
            var blot = SpriteImg(rt, "Blot", "LogbookBlot.png", Vector2.zero, new Vector2(104f, 104f));
            blot.rectTransform.anchorMin = blot.rectTransform.anchorMax = Vector2.one;
            blot.rectTransform.anchoredPosition = new Vector2(-40f, -34f);

            var line = P.Img(rt, "Underline", Vector2.zero, new Vector2(200f, 11f), Ink, LoadSprite("LogbookUnderline.png"), false);
            var title = Write(rt, "Title", HandBold, 38f, Ink, Vector2.zero, PageW);
            var sub = Write(rt, "Sub", Hand, 28f, InkSoft, Vector2.zero, PageW);
            var body = Write(rt, "Body", HandBold, 31f, Ink, Vector2.zero, PageW);
            var remark = Write(rt, "Remark", HandBold, 32f, Pencil, Vector2.zero, PageW);

            var card = rt.gameObject.AddComponent<LogbookCard>();
            card.Setup(title, sub, body, remark, line.rectTransform, sk, animal, udder, frame, blot, LoadSprite("SketchCow.png"), LoadSprite("SketchHen.png"));
            AddStamp(card);
            return card;
        }

        /// <summary>Roter Amtsstempel quer über der Skizze, nur bei neuen Einträgen sichtbar (D247).</summary>
        static void AddStamp(LogbookCard card)
        {
            var red = new Color(Pencil.r, Pencil.g, Pencil.b, 0.82f);
            var rt = new GameObject("Stamp", typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(card.transform, false);
            rt.anchorMin = rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(-96f, -176f);
            rt.sizeDelta = new Vector2(206f, 56f);
            rt.localEulerAngles = new Vector3(0f, 0f, 9f);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = UiFonts.Bold;
            t.enableAutoSizing = true;
            t.fontSizeMin = 12f;
            t.fontSizeMax = 26f;
            t.margin = new Vector4(12f, 6f, 12f, 6f);
            t.color = red;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            // Rahmen aus vier Strichen
            for (int i = 0; i < 4; i++)
            {
                bool flat = i < 2;
                float side = i % 2;
                var line = P.Img(rt, "Line" + i, Vector2.zero, Vector2.zero, red, null, false).rectTransform;
                line.pivot = new Vector2(0.5f, 0.5f);
                line.anchorMin = flat ? new Vector2(0f, side) : new Vector2(side, 0f);
                line.anchorMax = flat ? new Vector2(1f, side) : new Vector2(side, 1f);
                line.sizeDelta = new Vector2(4f, 4f);
                line.anchoredPosition = Vector2.zero;
            }
            rt.gameObject.SetActive(false);
            card.SetupStamp(t);
        }

        // ---------- Bausteine ----------

        /// <summary>Textfeld ohne Größenanpassung.</summary>
        internal static TextMeshProUGUI Label(Transform parent, string name, TMP_FontAsset font, float size, Color c, Vector2 pos, Vector2 box, TextAlignmentOptions align)
        {
            var t = P.Text(parent, name, size, c, pos, box, align, font);
            t.enableAutoSizing = false;
            t.fontSize = size;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        /// <summary>Handschrift, die auf den Heftlinien liegt.</summary>
        static HandwritingText Write(Transform parent, string name, TMP_FontAsset font, float size, Color c, Vector2 pos, float width)
        {
            // Eigener Träger: HandwritingText verschiebt sein Textfeld auf die Linie
            bool holder = pos != Vector2.zero;
            if (holder) parent = P.Rect(parent, name + "Row", pos, new Vector2(width, HandwritingText.Rule));
            return Label(parent, name, font, size, c, Vector2.zero, new Vector2(width, HandwritingText.Rule), TextAlignmentOptions.TopLeft).gameObject.AddComponent<HandwritingText>();
        }

        static Button TabButton(RectTransform parent, string name, Vector2 pos, Vector2 size, float tilt)
        {
            var rt = P.Rect(parent, name, pos, size);
            rt.localEulerAngles = new Vector3(0f, 0f, tilt);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = Tab;
            var t = Label(rt, "Label", HandBold, 28f, Ink, new Vector2(10f, -2f), new Vector2(size.x - 20f, 40f), TextAlignmentOptions.Center);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enableAutoSizing = true;
            t.fontSizeMin = 18f;
            t.fontSizeMax = 28f;
            return rt.gameObject.AddComponent<Button>();
        }

        /// <summary>Handgeschriebener Knopf unten am Seitenrand.</summary>
        static Button CornerButton(RectTransform parent, string name, Vector2 pos, TextAlignmentOptions align)
        {
            var size = new Vector2(220f, 46f);
            var rt = P.Rect(parent, name, pos, size);
            rt.gameObject.AddComponent<Image>().color = Color.clear;
            var t = Label(rt, "Label", HandBold, 32f, Ink, Vector2.zero, size, align);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = t;
            var col = b.colors;
            col.highlightedColor = new Color(1f, 0.55f, 0.45f);
            b.colors = col;
            return b;
        }

        internal static Image SpriteImg(RectTransform parent, string name, string file, Vector2 pos, Vector2 size)
        {
            var img = P.Img(parent, name, Vector2.zero, size, Color.white, LoadSprite(file), false);
            var r = img.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = pos;
            img.preserveAspect = true;
            return img;
        }

        /// <summary>Selbst erzeugtes Bild als Sprite importieren.</summary>
        internal static Sprite LoadSprite(string file)
        {
            string path = $"{TexDir}/{file}";
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp.textureType != TextureImporterType.Sprite || imp.npotScale != TextureImporterNPOTScale.None || imp.maxTextureSize < 4096)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.npotScale = TextureImporterNPOTScale.None;
                imp.maxTextureSize = 4096;
                imp.alphaIsTransparency = true;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
