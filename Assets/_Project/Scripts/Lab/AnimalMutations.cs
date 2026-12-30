using System;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Zeigt die Veränderungen eines Tiers (D235): Zusatzteile wachsen weich heraus, andere verschwinden, Fell und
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
            /// <summary>Haltung des ersten Teils (Arm) beim Salutieren, null = salutiert nicht.</summary>
            public Vector3 salute;
            /// <summary>Kulleraugen: Pupillen kreisen um die Blickrichtung (lokale X-Achse).</summary>
            public bool googly;
            /// <summary>Propeller: dreht sich während der Nummer um die lokale Y-Achse.</summary>
            public bool rotor;
            /// <summary>Wölkchen: fliegen beim Pupsantrieb nach hinten weg.</summary>
            public bool puff;

            [NonSerialized] public float k;
            /// <summary>Größe nach Stufe (1 = wie gebaut).</summary>
            [NonSerialized] public float size;
            [NonSerialized] public MutationConfig cfg;
            [NonSerialized] public Vector3[] pos, scale;
            [NonSerialized] public Quaternion[] rot;
        }

        [SerializeField] Look[] looks = new Look[0];
        [SerializeField] Transform spine;
        /// <summary>Hat das Tier von Natur aus Flecken (Kuh)?</summary>
        [SerializeField] bool spotted;
        /// <summary>Augen der Zusatzköpfe: Kulleraugen oder normale (Gruselmodus).</summary>
        [SerializeField] Renderer[] funEyes = new Renderer[0], plainEyes = new Renderer[0];
        bool? creepy;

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

        /// <summary>Streckung des Rumpfs und Länge der Beine (Dackelkörper), 1 = normal.</summary>
        public float LongK { get; private set; } = 1f;
        public float LegK { get; private set; } = 1f;
        float saluteK;

        public void Setup(Look[] list, Transform spineBone, bool hasSpots, Renderer[] fun, Renderer[] plain)
        {
            looks = list;
            spine = spineBone;
            spotted = hasSpots;
            funEyes = fun;
            plainEyes = plain;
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
            HeadScale = LongK = LegK = 1f;
            saluteK = 0f;
            SpotsK = spotted ? 1f : 0f;
            foreach (var l in looks)
            {
                l.k = 0f;
                l.size = 1f;
                foreach (var t in l.show) t.gameObject.SetActive(false);
                foreach (var r in l.hide) r.enabled = true;
            }
        }

        /// <summary>swell = Lage eines am Rumpf hängenden Teils nach dem Aufblähen.</summary>
        public void Tick(AnimalStats s, Func<Vector3, Vector3> swell, bool salute, AnimalAct act, float dt, float t, MutationsConfig c)
        {
            if (creepy != s.creepy)
            {
                // Anderer Modus: Größen aus der anderen Liste, passende Augen an den Zusatzköpfen
                creepy = s.creepy;
                foreach (var l in looks) l.cfg = null;
                foreach (var r in funEyes) r.enabled = !s.creepy;
                foreach (var r in plainEyes) r.enabled = s.creepy;
            }
            float step = dt * c.growSpeed;
            bool colored = s.mutations.Contains("colorSpots"), bald = s.mutations.Contains("bald");
            bool spots = colored || (spotted ? !bald && !s.mutations.Contains("noSpots") : s.mutations.Contains("spots"));
            BaldK = Mathf.MoveTowards(BaldK, bald ? 1f : 0f, step);
            SpotsK = Mathf.MoveTowards(SpotsK, spots ? 1f : 0f, step);
            ColorK = Mathf.MoveTowards(ColorK, colored ? 1f : 0f, step);
            RainbowK = Mathf.MoveTowards(RainbowK, s.mutations.Contains("rainbow") ? 1f : 0f, step);
            float head = s.mutations.Contains("bigHead") ? c.bigHeadScale * MutationLogic.Size(s, MutationLogic.Find(s, c, "bigHead"), c) : s.mutations.Contains("tinyHead") ? c.tinyHeadScale : 1f;
            HeadScale = Mathf.MoveTowards(HeadScale, head, step);
            bool isLong = s.mutations.Contains("long");
            LongK = Mathf.MoveTowards(LongK, isLong ? c.longStretch * MutationLogic.Size(s, MutationLogic.Find(s, c, "long"), c) : 1f, step * 0.6f);
            LegK = Mathf.MoveTowards(LegK, isLong ? c.shortLegs : 1f, step * 0.6f);
            saluteK = Mathf.MoveTowards(saluteK, salute ? 1f : 0f, dt * 5f);
            float slim = Mathf.Sqrt(spine.localScale.z / spine.localScale.x);
            float body = Mathf.Max(1f, spine.localScale.z * swell(Vector3.forward).z);
            foreach (var l in looks)
            {
                bool on = s.mutations.Contains(l.id);
                if (!on && l.k <= 0f) continue;
                l.k = Mathf.MoveTowards(l.k, on ? 1f : 0f, step);
                if (l.cfg == null) l.cfg = MutationLogic.Find(s, c, l.id);
                l.size = Mathf.MoveTowards(l.size, MutationLogic.Size(s, l.cfg, c), step);
                // Weich mit leichtem Überschwingen herauswachsen
                float u = l.k - 1f, e = Mathf.Max(0f, 1f + 2.7f * u * u * u + 1.7f * u * u);
                for (int i = 0; i < l.show.Length; i++)
                {
                    var tr = l.show[i];
                    if (tr.gameObject.activeSelf != l.k > 0f) tr.gameObject.SetActive(l.k > 0f);
                    tr.localScale = l.scale[i] * Mathf.Max(0.001f, e * l.size);
                    if (tr.parent == spine)
                    {
                        tr.localPosition = swell(l.pos[i]);
                        // Streckung des Rumpfs nur gedämpft auf Köpfe und Arme übertragen
                        var along = Quaternion.Inverse(l.rot[i]) * Vector3.right;
                        tr.localScale = Vector3.Scale(tr.localScale, new Vector3(Mathf.Lerp(1f, slim, along.x * along.x), Mathf.Lerp(1f, slim, along.y * along.y), Mathf.Lerp(1f, slim, along.z * along.z)));
                    }
                    else if (tr.parent == transform)
                    {
                        // Teile, die auf dem Boden stehen (Spinnenbeine), wachsen von dort aus mit dem Körper mit
                        tr.localPosition = l.pos[i] * body;
                        tr.localScale *= body;
                    }
                    if (l.flap > 0f) tr.localRotation = Quaternion.Euler(Mathf.Sin(t * c.flapFreq * l.flapSpeed + i * l.flapPhase) * c.flapDeg * l.flap, 0f, 0f) * l.rot[i];
                    if (l.googly) tr.localRotation = l.rot[i] * Quaternion.Euler((Mathf.Sin(t * 1.7f + i * 2.4f) + 0.6f * Mathf.Sin(t * 4.3f + i * 1.3f)) * c.googlySpinDeg * (i % 2 == 0 ? 1f : -1f), 0f, 0f);
                    if (l.rotor) tr.localRotation = l.rot[i] * Quaternion.Euler(0f, t * c.rotorDeg * act.K, 0f);
                    if (l.puff)
                    {
                        float f = Mathf.Clamp01(act.Puff * (1.15f - 0.1f * i));
                        tr.localPosition += new Vector3(-0.35f - 0.25f * i, 0.12f * (i - 1), 0.2f * (i % 3 - 1)) * (f * 1.6f);
                        tr.localScale *= Mathf.Max(0.001f, Mathf.Sin(Mathf.Sqrt(f) * Mathf.PI));
                    }
                    if (i == 0 && l.salute != Vector3.zero) tr.localRotation = Quaternion.Slerp(tr.localRotation, Quaternion.Euler(l.salute) * l.rot[i], saluteK);
                }
                foreach (var r in l.hide) r.enabled = true;
            }
            // Erst danach ausblenden: mehrere Veränderungen können dasselbe Teil verdecken
            foreach (var l in looks)
                if (l.k >= 0.35f)
                    foreach (var r in l.hide) r.enabled = false;
        }
    }
}
