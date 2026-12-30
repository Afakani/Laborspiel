using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Die „Nummer“ eines mutierten Tiers (D238): Es steht normal da und führt dann plötzlich etwas auf (Kasatschok,
    /// Breakdance, Hüpfball, Propeller, Pupsantrieb). Liefert nur Lage, Drehung und Stauchung, ohne Wirkung auf Werte.
    /// </summary>
    public class AnimalAct
    {
        public const string Group = "act";
        public const string Dance = "kasatschok", Break = "breakdance", Bounce = "bounce", Propeller = "propeller", Fart = "fart";

        /// <summary>0..1: wie weit das Tier gerade in der Nummer ist.</summary>
        public float K { get; private set; }
        public Vector3 Offset { get; private set; }
        public Quaternion Rot { get; private set; } = Quaternion.identity;
        public Vector3 Scale { get; private set; } = Vector3.one;
        /// <summary>Aufrichten in Grad (die Standbeine gleichen es aus).</summary>
        public float Tilt { get; private set; }
        /// <summary>Strampeln der Beine in Grad.</summary>
        public float Kick { get; private set; }
        /// <summary>Takt in Schlägen seit Beginn der Nummer.</summary>
        public float Beat { get; private set; }
        /// <summary>0..1 seit dem letzten Pups, 1 = verflogen.</summary>
        public float Puff { get; private set; } = 1f;

        string id, cue;
        float clock;
        int step;

        public void Reset()
        {
            id = cue = null;
            clock = 0f;
            step = -1;
            Clear();
        }

        void Clear()
        {
            K = Tilt = Kick = 0f;
            Puff = 1f;
            Offset = Vector3.zero;
            Rot = Quaternion.identity;
            Scale = Vector3.one;
        }

        /// <summary>Klang, der jetzt beginnen soll, sonst null (wird nur einmal gemeldet).</summary>
        public string TakeCue()
        {
            var c = cue;
            cue = null;
            return c;
        }

        /// <summary>hip = Hüfte der Standbeine, top = Höhe des Rückens, beides in m über dem Boden der Kammer.</summary>
        public void Tick(string act, bool allowed, bool upright, Vector3 hip, float top, float dt, MutationsConfig c)
        {
            if (act != id)
            {
                Reset();
                id = act;
            }
            float len = c.actOnSec + c.actOffSec;
            if (id == null) return;
            // Unterbrochen (Band, Schweben, Krise): zügig zurück in die normale Haltung und später neu anfangen
            if (!allowed)
            {
                clock = 0f;
                step = -1;
                if (K <= 0f) return;
            }
            else clock += dt;
            float p = Mathf.Repeat(clock - c.actFirstSec, len);
            bool on = allowed && clock >= c.actFirstSec && p < c.actOnSec - c.actBlendSec;
            K = Mathf.MoveTowards(K, on ? 1f : 0f, dt / c.actBlendSec);
            if (K <= 0f)
            {
                Clear();
                step = -1;
                return;
            }
            float k = Mathf.SmoothStep(0f, 1f, K);
            Beat = p * c.actBeat;
            Scale = Vector3.one;
            Tilt = Kick = 0f;
            Rot = Quaternion.identity;
            Offset = Vector3.zero;
            switch (id)
            {
                case Dance:
                {
                    if (on) Cue(0, "act_dance");
                    Tilt = (upright ? c.danceTiltHen : c.danceTiltCow) * k;
                    float hop = Mathf.Abs(Mathf.Sin(Beat * Mathf.PI)) * c.danceHop * k;
                    // Alle acht Schläge eine ganze Drehung, sonst im Takt hin und her
                    float bar = Mathf.Repeat(Beat, 8f);
                    float yaw = Mathf.Sin(Beat * Mathf.PI * 0.5f) * c.danceYawDeg * k + 360f * Mathf.SmoothStep(0f, 1f, bar - 6f);
                    Rot = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, Tilt);
                    Offset = Vector3.Lerp(hip, new Vector3(0f, hip.y, 0f), k) + Vector3.up * hop - Rot * hip;
                    Kick = c.actKickDeg * k;
                    Squash(-0.08f * Mathf.Cos(Beat * Mathf.PI * 2f) * k);
                    break;
                }
                case Break:
                    if (on) Cue(0, "act_dance");
                    Rot = Quaternion.Euler(0f, p * c.breakSpinDeg * k, 0f) * Quaternion.Euler(180f * k, 0f, 0f);
                    Offset = Vector3.up * (top * k + Mathf.Sin(K * Mathf.PI) * c.danceHop * 3f);
                    Kick = c.actKickDeg * 1.6f * k;
                    break;
                case Bounce:
                {
                    float b = Beat * 0.5f, phase = Mathf.Repeat(b, 1f);
                    if (on) Cue((int)b, "act_boing");
                    Offset = Vector3.up * (4f * phase * (1f - phase) * c.bounceHeight * k);
                    // Beim Aufprall platt wie ein Pfannkuchen, im Flug lang gezogen
                    float ground = Mathf.Clamp01(1f - Mathf.Min(phase, 1f - phase) / 0.16f);
                    Squash(Mathf.Lerp(-0.12f, c.bounceSquash, ground) * k);
                    Kick = c.actKickDeg * 0.6f * k;
                    break;
                }
                case Propeller:
                    if (on) Cue((int)(p / c.propCueSec), "act_propeller");
                    Rot = Quaternion.Euler(0f, p * c.propYawDeg * k, 0f) * Quaternion.Euler(Mathf.Sin(p * 3.1f) * 14f * k, 0f, Mathf.Sin(p * 2.3f) * 16f * k);
                    Offset = Vector3.up * ((c.propLift + Mathf.Sin(p * 4f) * 0.15f) * k);
                    Kick = c.actKickDeg * k;
                    break;
                case Fart:
                {
                    float n = p / c.fartEverySec, phase = Mathf.Repeat(n, 1f);
                    const float press = 0.5f;
                    if (phase < press)
                    {
                        // Drücken: zusammenkauern und zittern
                        float f = phase / press;
                        Squash(c.bounceSquash * 0.8f * f * k);
                        Rot = Quaternion.Euler(Mathf.Sin(p * 70f) * 3f * f * k, 0f, 12f * f * k);
                    }
                    else
                    {
                        if (on) Cue((int)n, "act_fart");
                        float f = (phase - press) / (1f - press);
                        Offset = new Vector3(Mathf.Sin(f * Mathf.PI) * 0.35f, 4f * f * (1f - f) * c.fartJump, 0f) * k;
                        Rot = Quaternion.Euler(0f, 0f, -Mathf.Sin(f * Mathf.PI) * 28f * k);
                        Squash(-0.2f * Mathf.Sin(f * Mathf.PI) * k);
                        Kick = c.actKickDeg * k;
                    }
                    Puff = p < c.fartEverySec * press ? 1f : Mathf.Clamp01(Mathf.Repeat(n - press, 1f) / 0.8f);
                    break;
                }
            }
        }

        /// <summary>Platt (positiv) oder lang gezogen (negativ), das Volumen bleibt ungefähr gleich.</summary>
        void Squash(float s) => Scale = new Vector3(1f + s * 0.7f, 1f - s, 1f + s * 0.7f);

        void Cue(int n, string sound)
        {
            if (n == step) return;
            step = n;
            cue = sound;
        }
    }
}
