using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlanErfuellt
{
    /// <summary>Overlay fürs Spielende (D162/D229): Kinobalken, Untertitel, Tastenhinweis und Blende.</summary>
    public class CinemaOverlay : MonoBehaviour
    {
        [SerializeField] RectTransform barTop, barBottom;
        [SerializeField] Image fade;
        [SerializeField] TMP_Text subtitle, prompt;

        bool cinema;

        public void Setup(RectTransform top, RectTransform bottom, Image fadeImage, TMP_Text subtitleText, TMP_Text promptText)
        {
            barTop = top;
            barBottom = bottom;
            fade = fadeImage;
            subtitle = subtitleText;
            prompt = promptText;
        }

        /// <summary>Zeigen: mit Kinobalken (Szene) oder nur mit durchscheinendem Untertitel-Streifen (im Spiel).</summary>
        public void Open(bool cinemaBars, float letterbox)
        {
            cinema = cinemaBars;
            gameObject.SetActive(true);
            barTop.gameObject.SetActive(cinema);
            barTop.anchorMin = new Vector2(0f, 1f - letterbox);
            barBottom.anchorMax = new Vector2(1f, letterbox);
            barBottom.GetComponent<Image>().color = new Color(0f, 0f, 0f, cinema ? 1f : 0.6f);
            Say("");
            Prompt("");
            Fade(Color.clear, 0f);
        }

        public void Close() => gameObject.SetActive(false);

        public void Say(string text)
        {
            subtitle.text = text;
            barBottom.gameObject.SetActive(cinema || text.Length > 0);
        }

        public void Prompt(string text) => prompt.text = text;

        public void Fade(Color color, float alpha)
        {
            color.a = Mathf.Clamp01(alpha);
            fade.color = color;
        }
    }
}
