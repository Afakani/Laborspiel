using System;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Zeigt die zufälligen Veränderungen eines Tiers (D232): Zusatzteile wachsen weich heraus, andere verschwinden, Fell und
    /// Flecken wechseln die Farbe. Welche gerade gelten, steht in AnimalStats.mutations; AnimalVisuals ruft Tick jedes Bild.
    /// </summary>
    public class AnimalMutations : MonoBehaviour
    {
        [Serializable]
        public class Look
        {
            public string id;
            /// <summary>Teile, die herauswachsen.</summary>
            public Transform[] show = new Transform[0];
            /// <summary>Teile, die dafür verschwinden.</summary>
            public Renderer[] hide = new Renderer[0];
            /// <summary>Teile bewegen sich: Anteil am Ausschlag (0 = still), Tempo und Versatz von Teil zu Teil.</summary>
            public float flap;
            public float flapSpeed = 1f;
            public float flapPhase = Mathf.PI;

            [NonSerialized] public float k;
            [NonSerialized] public Vector3[] pos, scale;
            [NonSerialized] public Quaternion[] rot;
        }

        [SerializeField] Look[] looks = new Look[0];
        [SerializeField] Transform spine;
        /// <summary>Hat das Tier von Natur aus Flecken (Kuh)?</summary>
        [SerializeField] bool spotted;

        /// <summary>0..1: nackt statt Fell oder Federn.</summary>
        public float BaldK { get; private set; }
        /// <summary>0..1: Sichtbarkeit der Flecken.</summary>
        public float SpotsK { get; private set; }
        /// <summary>0..1: bunte statt normale Fleckenfarbe.</summary>
        public float ColorK { get; private set; }

        /// <summary>0..1: Fell schillert durch alle Farben.</summary>
        public float RainbowK { get; private set; }
        /// <summary>Faktor für die Kopfgröße (Riesenkopf, Schrumpfkopf).</summary>
        public float HeadScale { get; private set; } = 1f;

        public void Setup(Look[] list, Transform spineBone, bool hasSpots)
        {
            looks = list;
            spine = spineBone;
            spotted = hasSpots;
        }

        void Awake()
        {
            foreach (var l in looks)
            {
                int n = l.show.Length;
                l.pos = new Vector3[n];
                l.scale = new Vector3[n];
                l.rot = new Quaternion[n];
                for (int i = 0; i < n; i++)
                {
                    l.pos[i] = l.show[i].localPosition;
                    l.scale[i] = l.show[i].localScale;
                    l.rot[i] = l.show[i].localRotation;
                }
            }
            ResetLook();
        }

        /// <summary>Neues Tier: alles sofort zurück auf normal.</summary>
        public void ResetLook()
        {
            BaldK = ColorK = RainbowK = 0f;
            HeadScale = 1f;
            SpotsK = spotted ? 1f : 0f;
            foreach (var l in looks)
            {
                l.k = 0f;
                foreach (var t in l.show) t.gameObject.SetActive(false);
                foreach (var r in l.hide) r.enabled = true;
            }
        }

        /// <summary>swell = Lage eines am Rumpf hängenden Teils nach dem Aufblähen.</summary>
        public void Tick(AnimalStats s, Func<Vector3, Vector3> swell, float dt, float t, MutationsConfig c)
        {
            float step = dt * c.growSpeed;
            bool colored = s.mutations.Contains("colorSpots"), bald = s.mutations.Contains("bald");
            bool spots = colored || (spotted ? !bald && !s.mutations.Contains("noSpots") : s.mutations.Contains("spots"));
            BaldK = Mathf.MoveTowards(BaldK, bald ? 1f : 0f, step);
            SpotsK = Mathf.MoveTowards(SpotsK, spots ? 1f : 0f, step);
            ColorK = Mathf.MoveTowards(ColorK, colored ? 1f : 0f, step);
            RainbowK = Mathf.MoveTowards(RainbowK, s.mutations.Contains("rainbow") ? 1f : 0f, step);
            float head = s.mutations.Contains("bigHead") ? c.bigHeadScale : s.mutations.Contains("tinyHead") ? c.tinyHeadScale : 1f;
            HeadScale = Mathf.MoveTowards(HeadScale, head, step);
            float body = Mathf.Max(1f, spine.localScale.z * swell(Vector3.forward).z);
            foreach (var l in looks)
            {
                bool on = s.mutations.Contains(l.id);
                if (!on && l.k <= 0f) continue;
                l.k = Mathf.MoveTowards(l.k, on ? 1f : 0f, step);
                // Weich mit leichtem Überschwingen herauswachsen
                float u = l.k - 1f, e = Mathf.Max(0f, 1f + 2.7f * u * u * u + 1.7f * u * u);
                for (int i = 0; i < l.show.Length; i++)
                {
                    var tr = l.show[i];
                    if (tr.gameObject.activeSelf != l.k > 0f) tr.gameObject.SetActive(l.k > 0f);
                    tr.localScale = l.scale[i] * Mathf.Max(0.001f, e);
                    if (tr.parent == spine) tr.localPosition = swell(l.pos[i]);
                    else if (tr.parent == transform)
                    {
                        // Teile, die auf dem Boden stehen (Spinnenbeine), wachsen von dort aus mit dem Körper mit
                        tr.localPosition = l.pos[i] * body;
                        tr.localScale *= body;
                    }
                    if (l.flap > 0f) tr.localRotation = Quaternion.Euler(Mathf.Sin(t * c.flapFreq * l.flapSpeed + i * l.flapPhase) * c.flapDeg * l.flap, 0f, 0f) * l.rot[i];
                }
                foreach (var r in l.hide) r.enabled = l.k < 0.35f;
            }
        }
    }
}
