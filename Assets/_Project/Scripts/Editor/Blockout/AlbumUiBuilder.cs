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
        static readonly Color Ink = new Color(0.2f, 0.15f, 0.11f), Leather = new Color(0.27f, 0.16f, 0.1f), Gold = new Color(1f, 0.82f, 0.29f);

        /// <summary>Alle drei Seiten ins vorhandene HUD-Prefab setzen (ohne den Rest neu zu bauen).</summary>
        [MenuItem("Plan erfüllt/Album: Seiten ins HUD setzen")]
        public static void PatchHud()
        {
            var root = PrefabUtility.LoadPrefabContents(HudBuilder.PrefabPath);
            P.Init();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t != null && (t.name == "AlbumButton" || t.name == "Album" || t.name == "MachinePage" || t.name == "MachineToggle" || t.name == "PreviewBox")) Object.DestroyImmediate(t.gameObject);
            foreach (var c in root.GetComponentsInChildren<MachineShopUI>(true)) Object.DestroyImmediate(c);
            foreach (var c in root.GetComponentsInChildren<NewsPreviewUI>(true)) Object.DestroyImmediate(c);
            AddAlbum(root.GetComponentInChildren<LogbookPanel>(true));
            AddShop(root.GetComponentInChildren<OrderTerminalUI>(true));
            AddPreview(root.GetComponentInChildren<NewsUI>(true));
            PrefabUtility.SaveAsPrefabAsset(root, HudBuilder.PrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // ---------- Album ----------

        public static void AddAlbum(LogbookPanel panel)
        {
            var paper = panel.transform.Find("Root/Paper");
            var button = P.MakeButton(paper, "AlbumButton", new Vector2(-290f, -22f), new Vector2(330f, 48f), new Color(0.82f, 0.76f, 0.62f), Leather, 20, true);
            button.GetComponentInChildren<TMP_Text>().color = Ink;

            var view = new GameObject("Album", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            var rt = (RectTransform)view.transform;
            rt.SetParent(paper, false);
            P.Stretch(rt);
            rt.offsetMin = new Vector2(40f, 24f);
            rt.offsetMax = new Vector2(-30f, -140f);
            view.GetComponent<Image>().color = Color.clear;
            var content = new GameObject("Content", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
            var crt = (RectTransform)content.transform;
            crt.SetParent(rt, false);
            crt.anchorMin = new Vector2(0f, 1f);
            crt.anchorMax = Vector2.one;
            crt.pivot = new Vector2(0.5f, 1f);
            crt.sizeDelta = Vector2.zero;
            var grid = content.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(302f, 306f);
            grid.spacing = new Vector2(18f, 18f);
            grid.padding = new RectOffset(4, 4, 4, 20);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = view.AddComponent<ScrollRect>();
            scroll.content = crt;
            scroll.viewport = rt;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 45f;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            var ids = new List<string>();
            var sprites = new List<Sprite>();
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
            foreach (var (item, _) in AlbumShots.Items(cfg))
            {
                ids.Add(item.id);
                sprites.Add(AlbumShots.Load(item.id));
            }
            var album = view.AddComponent<AlbumView>();
            album.Setup(Tile(crt), crt, scroll, ids.ToArray(), sprites.ToArray());
            view.SetActive(false);

            var so = new SerializedObject(panel);
            so.FindProperty("listView").objectReferenceValue = paper.Find("Viewport").gameObject;
            so.FindProperty("album").objectReferenceValue = album;
            so.FindProperty("albumButton").objectReferenceValue = button;
            so.FindProperty("albumLabel").objectReferenceValue = button.GetComponentInChildren<TMP_Text>();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Sammelbild: Foto oben, darunter Name und Parteikommentar, neue mit rotem Stempel.</summary>
        static AlbumTile Tile(RectTransform parent)
        {
            var go = new GameObject("TileTemplate", typeof(RectTransform), typeof(Image), typeof(Shadow));
            go.transform.SetParent(parent, false);
            var shadow = go.GetComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.3f);
            shadow.effectDistance = new Vector2(3f, -3f);
            var photo = P.Img(go.transform, "Photo", new Vector2(12f, -12f), new Vector2(278f, 176f), new Color(0.62f, 0.6f, 0.52f, 0.55f), null, false);
            var picture = P.Img(photo.transform, "Picture", new Vector2(12f, -4f), new Vector2(254f, 168f), Color.white, null, false);
            picture.preserveAspect = true;
            var title = P.Text(go.transform, "Title", 21, Ink, new Vector2(12f, -194f), new Vector2(278f, 28f), TextAlignmentOptions.Center);
            var line = P.Text(go.transform, "Line", 18, Ink, new Vector2(12f, -224f), new Vector2(278f, 74f), TextAlignmentOptions.Top);
            line.textWrappingMode = TextWrappingModes.Normal;
            var stamp = P.Text(go.transform, "Stamp", 30, new Color(0.76f, 0.1f, 0.08f), new Vector2(-14f, -18f), new Vector2(90f, 40f), TextAlignmentOptions.Center, UiFonts.Bold);
            stamp.rectTransform.localEulerAngles = new Vector3(0f, 0f, -12f);
            var tile = go.AddComponent<AlbumTile>();
            tile.Setup(go.GetComponent<Image>(), picture, title, line, stamp);
            go.SetActive(false);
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
