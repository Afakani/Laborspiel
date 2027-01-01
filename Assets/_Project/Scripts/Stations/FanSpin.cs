using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>Dreht den Wandlüfter langsam, mit gelegentlichem Stocken (Deko, D254).</summary>
    public class FanSpin : MonoBehaviour
    {
        [SerializeField] float degPerSec = 70f;
        [SerializeField] float stutter = 0.6f;

        void Update()
        {
            float k = 1f - stutter * Mathf.Pow(Mathf.PerlinNoise(Time.time * 0.35f, 0.5f), 2f);
            transform.Rotate(0f, 0f, degPerSec * k * Time.deltaTime, Space.Self);
        }
    }
}
