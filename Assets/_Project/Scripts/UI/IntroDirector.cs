using UnityEngine;
using UnityEngine.UI;

namespace PlanErfuellt
{
    /// <summary>
    /// Direktor in der Eröffnungsszene (D221) aus den Ebenen von Tools/gen_director.py: Solange er spricht, bewegen
    /// sich Mund, Brauen und Kopf; sonst blickt er streng und blinzelt ab und zu.
    /// </summary>
    public class IntroDirector : MonoBehaviour
    {
        [SerializeField] RectTransform head;
        [SerializeField] RawImage mouth;
        [SerializeField] GameObject lids;
        [SerializeField] RectTransform browL, browR;
        [Tooltip("0 zufrieden, 1 streng, 2 offen, 3 brüllt")]
        [SerializeField] Texture[] mouthFrames;
        [SerializeField] float mouthRate = 9f;
        [SerializeField] float browDeg = 9f;
        [SerializeField] float browLift = 4f;
        [SerializeField] float swayDeg = 0.8f, talkDeg = 1.6f;
        [SerializeField] float blinkMin = 2.5f, blinkMax = 6f, blinkDur = 0.13f;

        Vector2 browLPos, browRPos;
        float blinkAt;

        /// <summary>Spricht er gerade?</summary>
        public bool Speaking { get; set; }

        void Awake()
        {
            browLPos = browL.anchoredPosition;
            browRPos = browR.anchoredPosition;
            browL.localEulerAngles = new Vector3(0f, 0f, -browDeg);
            browR.localEulerAngles = new Vector3(0f, 0f, browDeg);
            blinkAt = blinkMin;
        }

        void Update()
        {
            float t = Time.unscaledTime;
            blinkAt -= Time.unscaledDeltaTime;
            if (blinkAt < -blinkDur) blinkAt = Random.Range(blinkMin, blinkMax);
            if (lids.activeSelf != blinkAt < 0f) lids.SetActive(blinkAt < 0f);

            int frame = Speaking && Mathf.PerlinNoise(t * mouthRate, 0.3f) > 0.42f ? 2 : 1;
            if (mouth.texture != mouthFrames[frame]) mouth.texture = mouthFrames[frame];

            var lift = Speaking ? Vector2.up * (Mathf.Sin(t * 6f) * browLift) : Vector2.zero;
            browL.anchoredPosition = browLPos + lift;
            browR.anchoredPosition = browRPos + lift;
            head.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 0.7f) * swayDeg + (Speaking ? Mathf.Sin(t * 3.1f) * talkDeg : 0f));
        }
    }
}
