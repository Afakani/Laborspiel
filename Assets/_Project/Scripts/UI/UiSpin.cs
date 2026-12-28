using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>Dreht ein UI-Bild langsam und gleichmäßig (Zahnrad im Hauptmenü, D220).</summary>
    public class UiSpin : MonoBehaviour
    {
        [SerializeField] float degreesPerSecond = -12f;

        void Update() => transform.Rotate(0f, 0f, degreesPerSecond * Time.unscaledDeltaTime);
    }
}
