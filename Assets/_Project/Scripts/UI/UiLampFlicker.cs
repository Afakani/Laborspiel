using UnityEngine;
using UnityEngine.UI;

namespace PlanErfuellt
{
    /// <summary>
    /// Schwache Lampe über dem Direktor im Hauptmenü (D220): eine schwarze Fläche schwankt leicht in der Deckkraft und
    /// sackt ab und zu kurz ab. Bewusst weich und selten, kein Blitzen.
    /// </summary>
    public class UiLampFlicker : MonoBehaviour
    {
        [SerializeField] Graphic shade;
        [SerializeField] float baseAlpha = 0.06f;
        [SerializeField] float swing = 0.1f;
        [SerializeField] float swingSpeed = 0.7f;
        [SerializeField] float dipAlpha = 0.5f;
        [SerializeField] float dipSeconds = 0.45f;
        [SerializeField] Vector2 dipPause = new Vector2(5f, 12f);

        float nextDip, dipLeft;

        public void Setup(Graphic g) => shade = g;

        void OnEnable()
        {
            dipLeft = 0f;
            nextDip = Random.Range(dipPause.x, dipPause.y);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dipLeft > 0f) dipLeft -= dt;
            else if ((nextDip -= dt) <= 0f)
            {
                dipLeft = dipSeconds;
                nextDip = Random.Range(dipPause.x, dipPause.y);
                if (AudioService.Instance != null) AudioService.Instance.Play("lamp_dip");
            }
            float dip = dipLeft > 0f ? Mathf.Sin(Mathf.Clamp01(dipLeft / dipSeconds) * Mathf.PI) * dipAlpha : 0f;
            var c = shade.color;
            c.a = Mathf.Clamp01(baseAlpha + Mathf.PerlinNoise(Time.unscaledTime * swingSpeed, 0.5f) * swing + dip);
            shade.color = c;
        }
    }
}
