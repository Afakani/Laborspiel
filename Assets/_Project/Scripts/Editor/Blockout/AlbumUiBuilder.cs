using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using P = PlanErfuellt.EditorTools.PanelUiBuilder;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Baut die Oberflächen, die zum Weiterspielen anregen: Seite „Mutationsalbum“ im Logbuch (D248), Seite „Maschinen“
    /// am Bestellterminal (D249) und „Programmvorschau“ in der Sendung nach der Schicht (D250).
    /// </summary>
    public static class AlbumUiBuilder
    {
        static readonly Color Gold = new Color(1f, 0.82f, 0.29f);

        /// <summary>Alle drei Seiten ins vorhandene HUD-Prefab setzen (ohne den Rest neu zu bauen).</summary>
        [MenuItem("Plan erfüllt/Album: Seiten ins HUD setzen")]
        public static void PatchHud()
        {
            var root = PrefabUtility.LoadPrefabContents(HudBuilder.PrefabPath);
            P.Init();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t != null && (t.name == "Album" || t.name == "MachinePage" || t.name == "MachineToggle" || t.name == "PreviewBox")) Object.DestroyImmediate(t.gameObject);
            foreach (var c in root.GetComponentsInChildren<MachineShopUI>(true)) Object.DestroyImmediate(c);
            foreach (var c in root.GetComponentsInChildren<NewsPreviewUI>(true)) Object.DestroyImmediate(c);
            AddAlbum(root.GetComponentInChildren<LogbookPanel>(true));
            AddShop(root.GetComponentInChildren<OrderTerminalUI>(true));
            AddPreview(root.GetComponentInChildren<NewsUI>(true));
            PrefabUtility.SaveAsPrefabAsset(root, HudBuilder.PrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // ---------- Album ----------

        /// <summary>Eingeklebte Fotos auf beiden Heftseiten: je zwei Spalten und zwei Reihen (D261).</summary>
        public static void AddAlbum(LogbookPanel panel)
        {
            var paper = panel.transform.Find("Root/Paper");
            var view = P.Rect(paper, "Album", Vector2.zero, new Vector2(1720f, 960f));
            float[] columns = { 128f, 486f, 968f, 1326f };
            float[] tilts = { -1.6f, 1.1f, 0.8f, -1.2f, 1.4f, -0.7f, -1.5f, 1f };
            var tiles = new AlbumTile[8];
            for (int i = 0; i < tiles.Length; i++) tiles[i] = Tile(view, i, new Vector2(columns[i % 4], -140f - i / 4 * 376f), tilts[i]);

            var ids = new List<string>();
            var sprites = new List<Sprite>();
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
            foreach (var (item, _) in AlbumShots.Items(cfg))
            {
                ids.Add(item.id);
                sprites.Add(AlbumShots.Load(item.id));
            }
            var album = view.gameObject.AddComponent<AlbumView>();
            album.Setup(tiles, ids.ToArray(), sprites.ToArray());
            view.gameObject.SetActive(false);

            var so = new SerializedObject(panel);
            so.FindProperty("album").objectReferenceValue = album;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Foto mit Klebestreifen, darunter handschriftlich Name und Kommentar, neue mit rotem Stempel.</summary>
        static AlbumTile Tile(RectTransform parent, int index, Vector2 pos, float tilt)
        {
            var rt = P.Rect(parent, "Tile" + index, pos, new Vector2(334f, 366f));
            var photo = P.Img(rt, "Photo", new Vector2(14f, -6f), new Vector2(300f, 212f), new Color(0.95f, 0.91f, 0.8f), null, false);
            photo.rectTransform.localEulerAngles = new Vector3(0f, 0f, tilt);
            var shadow = photo.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.35f);
            shadow.effectDistance = new Vector2(3f, -4f);
            P.Img(photo.transform, "Back", new Vector2(10f, -10f), new Vector2(280f, 192f), new Color(0.5f, 0.47f, 0.38f), null, false);
            var picture = P.Img(photo.transform, "Picture", new Vector2(18f, -14f), new Vector2(264f, 184f), Color.white, null, false);
            picture.preserveAspect = true;
            var tape = P.Img(photo.transform, "Tape", new Vector2(95f, 16f), new Vector2(110f, 32f), Color.white, LogbookUiBuilder.LoadSprite("LogbookTape.png"), false);
            tape.rectTransform.localEulerAngles = new Vector3(0f, 0f, -tilt * 2.5f);
            var title = LogbookUiBuilder.Label(rt, "Title", LogbookUiBuilder.HandBold, 30f, LogbookUiBuilder.Ink, new Vector2(8f, -226f), new Vector2(318f, 36f), TextAlignmentOptions.Center);
            var line = LogbookUiBuilder.Label(rt, "Line", LogbookUiBuilder.Hand, 27f, LogbookUiBuilder.Ink, new Vector2(8f, -260f), new Vector2(318f, 104f), TextAlignmentOptions.Top);
            foreach (var t in new[] { title, line })
            {
                t.enableAutoSizing = true;
                t.fontSizeMin = 21f;
                t.fontSizeMax = t.fontSize;
                t.gameObject.AddComponent<HandwritingText>();
            }
            var stamp = P.Text(rt, "Stamp", 32, LogbookUiBuilder.Pencil, new Vector2(-10f, -14f), new Vector2(96f, 42f), TextAlignmentOptions.Center, UiFonts.Bold);
            stamp.rectTransform.localEulerAngles = new Vector3(0f, 0f, -12f);
            var tile = rt.gameObject.AddComponent<AlbumTile>();
            tile.Setup(photo, picture, title, line, stamp);
            return tile;
        }

        // ---------- Maschinen ----------

        public static void AddShop(OrderTerminalUI order)
        {
            var frame = (RectTransform)order.transform.Find("Screen/Frame");
            var page = P.Img(frame, "MachinePage", new Vector2(4f, -4f), new Vector2(1052f, 822f), P.Bg, null, false);
            page.raycastTarget = true;
            page.color = new Color(P.Bg.r, P.Bg.g, P.Bg.b, 1f);
            var prt = page.rectTransform;
            var title = P.Text(prt, "Title", 34, Gold, new Vector2(26f, -16f), new Vector2(740f, 46f), TextAlignmentOptions.Left);
            var info = P.Text(prt, "Info", 18, P.Cream, new Vector2(26f, -66f), new Vector2(980f, 30f), TextAlignmentOptions.Left);
            var ids = new[] { BuildLogic.Pump, BuildLogic.Layer, BuildLogic.Spray, BuildLogic.Cool, BuildLogic.Doc };
            var rows = new MachineShopUI.Row[ids.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                var bg = P.Img(prt, "Machine_" + ids[i], new Vector2(20f, -112f - i * 122f), new Vector2(1012f, 114f), new Color(0.12f, 0.1f, 0.07f, 0.95f), null, false).rectTransform;
                var pic = P.Img(bg, "Picture", new Vector2(12f, -6f), new Vector2(136f, 102f), Color.white, AlbumShots.Load("Machine_" + ids[i]), false);
                pic.preserveAspect = true;
                var buy = P.MakeButton(bg, "Buy", new Vector2(-18f, -30f), new Vector2(190f, 54f), new Color(0.13f, 0.3f, 0.14f), new Color(0.35f, 0.75f, 0.35f), 22, true);
                var desc = P.Text(bg, "Desc", 18, P.Muted, new Vector2(168f, -54f), new Vector2(620f, 52f), TextAlignmentOptions.TopLeft);
                desc.textWrappingMode = TextWrappingModes.Normal;
                rows[i] = new MachineShopUI.Row
                {
                    id = ids[i], picture = pic, buy = buy, label = buy.GetComponentInChildren<TMP_Text>(), desc = desc,
                    name = P.Text(bg, "Name", 26, P.Cream, new Vector2(168f, -16f), new Vector2(620f, 34f), TextAlignmentOptions.Left)
                };
            }
            var cash = P.Text(prt, "Cash", 22, P.Cream, new Vector2(26f, -746f), new Vector2(520f, 40f), TextAlignmentOptions.Left, P.mono);
            var toggle = P.MakeButton(frame, "MachineToggle", new Vector2(-30f, -14f), new Vector2(240f, 46f), P.ButtonBg, Gold, 19, true);
            // Schließen bleibt auf beiden Seiten erreichbar
            frame.Find("Close").SetAsLastSibling();
            page.gameObject.SetActive(false);
            // Am Bildschirm-Objekt: beim Öffnen des Terminals liegt immer zuerst die Bestellung oben
            order.transform.Find("Screen").gameObject.AddComponent<MachineShopUI>().Setup(page.gameObject, toggle, title, info, cash, rows);
        }

        // ---------- Programmvorschau ----------

        public static void AddPreview(NewsUI news)
        {
            var root = news.transform.Find("Root");
            var box = P.Img(root, "PreviewBox", new Vector2(40f, -390f), new Vector2(560f, 250f), new Color(0.6f, 0.05f, 0.06f, 0.95f), null, false).rectTransform;
            var bg = P.Img(box, "Bg", new Vector2(0f, -50f), new Vector2(560f, 200f), new Color(0.04f, 0.05f, 0.12f, 1f), null, false).rectTransform;
            var title = P.Text(box, "Title", 26, Color.white, new Vector2(20f, -8f), new Vector2(520f, 36f), TextAlignmentOptions.Left, UiFonts.Bold);
            var body = P.Text(bg, "Body", 21, P.Cream, new Vector2(20f, -14f), new Vector2(520f, 174f), TextAlignmentOptions.TopLeft);
            body.textWrappingMode = TextWrappingModes.Normal;
            body.lineSpacing = 14f;
            news.gameObject.AddComponent<NewsPreviewUI>().Setup(box.gameObject, title, body);
        }
    }
}
