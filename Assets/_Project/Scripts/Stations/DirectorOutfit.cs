using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Färbt die Uniform nach der Wahl in der Umkleide (D230). Sitzt am Direktor und an der Schneiderpuppe und schaut selbst
    /// nach Änderungen, damit auch „Neues Spiel“ und „Weiterspielen“ stimmen. Farbe 0 behält das ursprüngliche Material.
    /// </summary>
    public class DirectorOutfit : MonoBehaviour
    {
        /// <summary>Ein Teil der Figur, zu welchem Kleidungsstück es gehört und wie hell es gegenüber der Farbe ist.</summary>
        [Serializable]
        public class Piece
        {
            public string part;
            public float shade;
            public Renderer renderer;
            public Material original;
        }

        [SerializeField] Material cloth;
        [SerializeField] Piece[] pieces = new Piece[0];

        readonly Dictionary<string, int> shown = new Dictionary<string, int>();
        readonly Dictionary<string, Material> dyed = new Dictionary<string, Material>();

        public void Setup(Material clothTemplate, Piece[] all)
        {
            cloth = clothTemplate;
            pieces = all;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State == null) return;
            foreach (var part in gm.Config.sideRooms.wardrobe.parts)
            {
                int color = RoomLogic.OutfitColor(gm.State, part);
                shown.TryGetValue(part.id, out int now);
                if (now == color) continue;
                shown[part.id] = color;
                Dye(part, color);
            }
        }

        void Dye(OutfitPartConfig part, int color)
        {
            foreach (var p in pieces)
                if (p.part == part.id && p.renderer != null)
                    p.renderer.sharedMaterial = color == 0 ? p.original : Dyed(part.colors[color], p.shade);
        }

        Material Dyed(string hex, float shade)
        {
            string key = hex + shade;
            if (dyed.TryGetValue(key, out var m)) return m;
            ColorUtility.TryParseHtmlString(hex, out var c);
            m = new Material(cloth);
            m.SetColor("_BaseColor", new Color(c.r * shade, c.g * shade, c.b * shade));
            return dyed[key] = m;
        }

        void OnDestroy()
        {
            foreach (var m in dyed.Values) Destroy(m);
        }
    }
}
