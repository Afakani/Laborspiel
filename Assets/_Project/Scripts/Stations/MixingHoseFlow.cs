using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Flüssigkeit in den Schläuchen: Solange gemischt wird, wandern leuchtende Tropfen vom Tank zum Mischkessel,
    /// aber nur in den Schläuchen der Stoffe, die in der Mischung stecken. Reine Anzeige.
    /// </summary>
    public class MixingHoseFlow : MonoBehaviour
    {
        const int DotsPerHose = 6;

        [SerializeField] LineRenderer[] hoses = new LineRenderer[3];
        [SerializeField] float dotSize = 0.06f;
        [SerializeField] float speed = 0.9f;

        Vector3[][] paths;
        float[][] lengths;
        Transform[][] dots;

        void Start()
        {
            paths = new Vector3[hoses.Length][];
            lengths = new float[hoses.Length][];
            dots = new Transform[hoses.Length][];
            for (int i = 0; i < hoses.Length; i++)
            {
                var lr = hoses[i];
                if (lr == null) continue;
                var p = new Vector3[lr.positionCount];
                lr.GetPositions(p);
                paths[i] = p;
                var len = new float[p.Length];
                for (int k = 1; k < p.Length; k++) len[k] = len[k - 1] + Vector3.Distance(p[k - 1], p[k]);
                lengths[i] = len;
                dots[i] = new Transform[DotsPerHose];
                for (int k = 0; k < DotsPerHose; k++)
                {
                    var d = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Destroy(d.GetComponent<Collider>());
                    d.name = "FlowDot";
                    d.transform.SetParent(lr.transform, false);
                    d.transform.localScale = Vector3.one * dotSize;
                    d.GetComponent<Renderer>().sharedMaterial = lr.sharedMaterial;
                    d.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    d.SetActive(false);
                    dots[i][k] = d.transform;
                }
            }
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || paths == null) return;
            var s = gm.State;
            bool mixing = MixingLogic.IsMixing(s) && s.mixPending.HasValue;
            for (int i = 0; i < paths.Length; i++)
            {
                if (dots[i] == null) continue;
                bool on = mixing && s.mixPending.Value[i] > 0;
                for (int k = 0; k < DotsPerHose; k++)
                {
                    var d = dots[i][k];
                    if (d.gameObject.activeSelf != on) d.gameObject.SetActive(on);
                    if (!on) continue;
                    float u = Mathf.Repeat(Time.time * speed + k / (float)DotsPerHose, 1f);
                    d.localPosition = Sample(i, u);
                }
            }
        }

        Vector3 Sample(int hose, float u)
        {
            var len = lengths[hose];
            var p = paths[hose];
            float want = len[len.Length - 1] * u;
            for (int k = 1; k < len.Length; k++)
                if (len[k] >= want)
                {
                    float f = Mathf.InverseLerp(len[k - 1], len[k], want);
                    return Vector3.Lerp(p[k - 1], p[k], f);
                }
            return p[p.Length - 1];
        }
    }
}
