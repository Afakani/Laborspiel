using System.Collections.Generic;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Mutationsalbum hinten im Logbuch (D248, D261): alle Mutationen des eingestellten Modus als eingeklebte Fotos, neue
    /// zuerst, acht je Doppelseite. Fehlende sind schwarze Umrisse mit einem Hinweis auf Tier und Stoffe.
    /// </summary>
    public class AlbumView : MonoBehaviour
    {
        [SerializeField] AlbumTile[] tiles = new AlbumTile[0];
        [SerializeField] string[] ids = new string[0];
        [SerializeField] Sprite[] sprites = new Sprite[0];

        readonly List<MutationConfig> items = new List<MutationConfig>();
        int freshCount;

        public int Spreads => Mathf.Max(1, Mathf.CeilToInt(items.Count / (float)tiles.Length));

        public void Setup(AlbumTile[] tileList, string[] spriteIds, Sprite[] spriteList)
        {
            tiles = tileList;
            ids = spriteIds;
            sprites = spriteList;
        }

        public void Fill(GameState s, GameConfig cfg, TextDatabase t, bool creepy)
        {
            items.Clear();
            items.AddRange(AlbumLogic.Items(cfg, creepy));
            var fresh = items.FindAll(c => s.logbookNew.Contains(AlbumLogic.Key(c.id)));
            items.RemoveAll(c => fresh.Contains(c));
            items.InsertRange(0, fresh);
            freshCount = fresh.Count;
        }

        public void ShowSpread(int spread)
        {
            var gm = GameManager.Instance;
            var t = gm.Texts;
            for (int i = 0; i < tiles.Length; i++)
            {
                int at = spread * tiles.Length + i;
                tiles[i].gameObject.SetActive(at < items.Count);
                if (at >= items.Count) continue;
                var c = items[at];
                bool found = gm.State.foundMutations.Contains(c.id);
                int k = System.Array.IndexOf(ids, c.id);
                tiles[i].Fill(k >= 0 ? sprites[k] : null, found, at < freshCount,
                    t.Get(found ? "mutations." + c.id : "ui.album.unknown"),
                    found ? t.Get("ui.album.lines." + c.id) : AlbumLogic.Hint(c, gm.Config, t), t.Get("ui.album.stamp"));
            }
        }
    }
}
