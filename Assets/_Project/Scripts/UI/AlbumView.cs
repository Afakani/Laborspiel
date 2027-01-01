using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlanErfuellt
{
    /// <summary>
    /// Seite „Mutationsalbum“ im Logbuch (D248): alle Mutationen des eingestellten Modus als Felder, neue zuerst.
    /// Fehlende sind schwarze Umrisse mit einem Hinweis auf Tier und Stoffe.
    /// </summary>
    public class AlbumView : MonoBehaviour
    {
        [SerializeField] AlbumTile template;
        [SerializeField] RectTransform content;
        [SerializeField] ScrollRect scroll;
        [SerializeField] string[] ids = new string[0];
        [SerializeField] Sprite[] sprites = new Sprite[0];

        readonly List<AlbumTile> tiles = new List<AlbumTile>();

        public void Setup(AlbumTile tile, RectTransform contentRt, ScrollRect scrollRect, string[] spriteIds, Sprite[] spriteList)
        {
            template = tile;
            content = contentRt;
            scroll = scrollRect;
            ids = spriteIds;
            sprites = spriteList;
        }

        public void Fill(GameState s, GameConfig cfg, TextDatabase t, bool creepy)
        {
            template.gameObject.SetActive(false);
            var items = new List<MutationConfig>(AlbumLogic.Items(cfg, creepy));
            var fresh = items.FindAll(c => s.logbookNew.Contains(AlbumLogic.Key(c.id)));
            items.RemoveAll(c => fresh.Contains(c));
            items.InsertRange(0, fresh);
            while (tiles.Count < items.Count) tiles.Add(Instantiate(template, content));
            for (int i = 0; i < tiles.Count; i++)
            {
                bool used = i < items.Count;
                tiles[i].gameObject.SetActive(used);
                if (!used) continue;
                var c = items[i];
                bool found = s.foundMutations.Contains(c.id);
                int k = System.Array.IndexOf(ids, c.id);
                tiles[i].Fill(k >= 0 ? sprites[k] : null, found, i < fresh.Count,
                    t.Get(found ? "mutations." + c.id : "ui.album.unknown"),
                    found ? t.Get("ui.album.lines." + c.id) : AlbumLogic.Hint(c, cfg, t), t.Get("ui.album.stamp"));
            }
            scroll.verticalNormalizedPosition = 1f;
        }
    }
}
