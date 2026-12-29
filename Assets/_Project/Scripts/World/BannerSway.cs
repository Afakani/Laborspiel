using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Dezentes Stoff-Wehen für große rote Propaganda-Banner in der Halle (D227).
    /// Dreht das Banner leicht um die obere Haltestange mit individueller Phase.
    /// </summary>
    public class BannerSway : MonoBehaviour
    {
        [SerializeField] float amplitudeDeg = 1.6f;
        [SerializeField] float speed = 1.15f;

        Quaternion baseRot;
        float phase;

        void Awake()
        {
            baseRot = transform.localRotation;
            phase = (transform.position.x * 0.73f + transform.position.z * 0.41f);
        }

        void Update()
        {
            float t = Time.time * speed + phase;
            float angle = Mathf.Sin(t) * amplitudeDeg + Mathf.Sin(t * 2.17f) * (amplitudeDeg * 0.25f);
            transform.localRotation = baseRot * Quaternion.Euler(angle, 0f, 0f);
        }
    }
}
