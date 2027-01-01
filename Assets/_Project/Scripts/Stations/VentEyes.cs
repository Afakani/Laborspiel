using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Augen im Lüftungsgitter (Deko, D254): schauen dem Spieler nach, blinzeln und kneifen sich zu, sobald er nahe kommt.
    /// </summary>
    public class VentEyes : MonoBehaviour
    {
        [SerializeField] Transform eyes;
        [SerializeField] Transform[] pupils;
        [SerializeField] float pupilRange = 0.035f, hideDistance = 5.5f, hideDepth = 0.28f, blinkEvery = 4f;

        Vector3 home;
        Vector3[] pupilHome;
        Transform cam;
        float hide, blinkAt;

        public void Setup(Transform eyeRoot, Transform[] pupilParts)
        {
            eyes = eyeRoot;
            pupils = pupilParts;
        }

        void Start()
        {
            home = eyes.localPosition;
            pupilHome = System.Array.ConvertAll(pupils, p => p.localPosition);
            if (Camera.main != null) cam = Camera.main.transform;
        }

        void Update()
        {
            if (cam == null) return;
            var to = transform.InverseTransformPoint(cam.position);
            bool near = new Vector2(to.x, to.z).magnitude < hideDistance;
            hide = Mathf.MoveTowards(hide, near ? 1f : 0f, Time.deltaTime * (near ? 5f : 0.5f));
            eyes.localPosition = home + Vector3.down * (hideDepth * Mathf.SmoothStep(0f, 1f, hide));
            var look = new Vector3(to.x, to.y, 0f).normalized * pupilRange;
            for (int i = 0; i < pupils.Length; i++)
                pupils[i].localPosition = Vector3.Lerp(pupils[i].localPosition, pupilHome[i] + look, Time.deltaTime * 6f);
            if (Time.time > blinkAt + 0.13f) blinkAt = Time.time + blinkEvery * Random.Range(0.5f, 1.5f);
            eyes.localScale = new Vector3(1f, Mathf.Max(0.001f, (Time.time >= blinkAt ? 0.08f : 1f) * (1f - hide)), 1f);
        }
    }
}
