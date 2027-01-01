using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Augenpaare im Wald vor der Mine (D263): Je näher der Spieler dem Schacht kommt, desto mehr gehen auf. Sie blinzeln,
    /// sehen ihm nach und schließen sich, sobald er zu nahe ist.
    /// </summary>
    public class NightEyes : MonoBehaviour
    {
        const float NearDist = 4.2f, OpenSec = 0.5f, BlinkSec = 0.16f;

        [SerializeField] Transform[] pairs = new Transform[0];
        float[] open, blink;

        public void Setup(Transform[] eyePairs) => pairs = eyePairs;

        public void Restart()
        {
            open = new float[pairs.Length];
            blink = new float[pairs.Length];
            for (int i = 0; i < pairs.Length; i++)
            {
                blink[i] = Random.Range(1f, 5f);
                pairs[i].localScale = new Vector3(1f, 0f, 1f);
            }
        }

        /// <summary>progress 0..1 = Weg zum Schacht. Liefert den Index eines Paars, das gerade aufgeht, sonst -1.</summary>
        public int Tick(Vector3 cam, float progress, float dt)
        {
            int opened = -1;
            for (int i = 0; i < pairs.Length; i++)
            {
                var p = pairs[i];
                bool awake = progress >= i / (float)pairs.Length * 0.85f && Vector3.Distance(cam, p.position) > NearDist;
                if (awake && open[i] <= 0f) opened = i;
                open[i] = Mathf.MoveTowards(open[i], awake ? 1f : 0f, dt / (awake ? OpenSec : 0.08f));
                blink[i] -= dt;
                if (blink[i] < -BlinkSec) blink[i] = Random.Range(1.5f, 7f);
                float lid = blink[i] < 0f ? Mathf.Abs(blink[i] / BlinkSec * 2f + 1f) : 1f;
                p.localScale = new Vector3(1f, open[i] * lid, 1f);
                p.rotation = Quaternion.LookRotation(cam - p.position);
            }
            return opened;
        }

        public Vector3 PairPosition(int i) => pairs[i].position;
    }
}
