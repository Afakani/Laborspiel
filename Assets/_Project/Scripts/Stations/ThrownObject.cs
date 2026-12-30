using System;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>Vom Direktor geworfener Gegenstand (D242): fliegt im Bogen, trudelt, meldet die Landung und bleibt kurz liegen.</summary>
    public class ThrownObject : MonoBehaviour
    {
        const float LieSec = 6f;

        Vector3 from, to, spin;
        float t, flySec, arc, floorY;
        Action<Vector3> landed;
        bool down;

        public void Launch(Vector3 target, float seconds, float height, float floor, Action<Vector3> onLanded)
        {
            from = transform.position;
            to = target;
            flySec = Mathf.Max(0.1f, seconds);
            arc = height;
            floorY = floor;
            landed = onLanded;
            spin = new Vector3(UnityEngine.Random.Range(400f, 700f), 120f, UnityEngine.Random.Range(-300f, 300f));
        }

        void Update()
        {
            var gm = GameManager.Instance;
            float dt = gm != null ? gm.Clock.DeltaTime : 0f;
            if (dt <= 0f) return;
            t += dt;
            if (!down)
            {
                float k = Mathf.Clamp01(t / flySec);
                transform.position = Vector3.Lerp(from, to, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * arc);
                transform.Rotate(spin * dt, Space.Self);
                if (k < 1f) return;
                down = true;
                t = 0f;
                landed?.Invoke(to);
                return;
            }
            // Fällt nach dem Aufprall zu Boden und verschwindet nach einer Weile
            var p = transform.position;
            p.y = Mathf.MoveTowards(p.y, floorY + 0.08f, dt * 5f);
            transform.position = p;
            if (t > LieSec) Destroy(gameObject);
        }
    }
}
