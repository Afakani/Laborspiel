using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlanErfuellt
{
    /// <summary>
    /// Karte im Logbuch: Skizze (Kuh oder Huhn, Größe nach A, Euter nach B, gestrichelter Rahmen bei C), Name,
    /// Dosiszeile, Vor- und Nachteile. Ultimative golden, Kuriositäten rosa, Rekorde ohne Skizze.
    /// </summary>
    public class LogbookCard : MonoBehaviour
    {
        [SerializeField] Image paper;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text sub;
        [SerializeField] TMP_Text body;
        [SerializeField] RectTransform sketchRoot;
        [SerializeField] Image animal;
        [SerializeField] Image udder;
        [SerializeField] Image frame;
        [SerializeField] TMP_Text stamp;
        [SerializeField] Sprite cowSprite;
        [SerializeField] Sprite henSprite;
        [SerializeField] Color paperNormal = new Color(0.95f, 0.91f, 0.8f);
        [SerializeField] Color paperSecret = new Color(1f, 0.88f, 0.55f);
        [SerializeField] Color paperFun = new Color(1f, 0.85f, 0.93f);
        [SerializeField] Color paperRecords = new Color(0.9f, 0.93f, 0.85f);
        [SerializeField] Color paperLocked = new Color(0.76f, 0.74f, 0.68f);
        [Header("Layout (Texte wachsen mit, nichts überlappt)")]
        [SerializeField] float textLeftSketch = 184f;
        [SerializeField] float textLeftPlain = 24f;
        [SerializeField] float textRight = 24f;
        [SerializeField] float bodyTop = 76f;
        [SerializeField] float bottomPad = 18f;
        [SerializeField] float minHeightSketch = 190f;
        [SerializeField] float minHeightPlain = 90f;
        [SerializeField] float fallbackWidth = 1500f;

        public void Setup(Image paperImg, TMP_Text titleText, TMP_Text subText, TMP_Text bodyText, RectTransform sketch,
            Image animalImg, Image udderImg, Image frameImg, Sprite cow, Sprite hen)
        {
            paper = paperImg;
            title = titleText;
            sub = subText;
            body = bodyText;
            sketchRoot = sketch;
            animal = animalImg;
            udder = udderImg;
            frame = frameImg;
            cowSprite = cow;
            henSprite = hen;
        }

        public void SetupStamp(TMP_Text stampText) => stamp = stampText;

        /// <summary>Amtlicher Stempel auf einem neuen Eintrag, knallt nach der Wartezeit aufs Papier (D247).</summary>
        public void Stamp(string text, float delay)
        {
            stamp.text = text;
            StartCoroutine(Slam(delay));
        }

        System.Collections.IEnumerator Slam(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            stamp.gameObject.SetActive(true);
            AudioService.Instance?.Play("stamp", 1f, 0.8f);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.16f)
            {
                stamp.rectTransform.localScale = Vector3.one * Mathf.Lerp(2.4f, 1f, t * t);
                yield return null;
            }
            stamp.rectTransform.localScale = Vector3.one;
        }

        public void Fill(LogbookEntry e, string lists, GameConfig cfg)
        {
            title.text = e.title;
            sub.text = e.sub;
            body.text = lists;
            paper.color = e.locked ? paperLocked : e.section switch
            {
                LogbookSection.Secret => paperSecret,
                LogbookSection.Curiosity => paperFun,
                LogbookSection.Records => paperRecords,
                _ => paperNormal
            };
            bool sketch = e.section != LogbookSection.Records;
            sketchRoot.gameObject.SetActive(sketch);
            LayoutText(sketch);
            if (!sketch) return;
            animal.sprite = e.kind == AnimalKind.Hen ? henSprite : cowSprite;
            if (e.locked)
            {
                animal.color = new Color(0.18f, 0.16f, 0.14f, 0.72f);
                animal.rectTransform.localScale = Vector3.one * 0.72f;
                udder.gameObject.SetActive(false);
                frame.gameObject.SetActive(false);
                return;
            }
            animal.color = Color.white;
            LogbookLogic.SketchShape(e.sketch, cfg, out float scale, out int udders, out bool dashed);
            animal.rectTransform.localScale = Vector3.one * scale / (1f + cfg.animalVisuals.growPerA * cfg.animalVisuals.growCapA);
            udder.gameObject.SetActive(e.kind == AnimalKind.Cow && udders > 0);
            udder.rectTransform.localScale = Vector3.one * (0.6f + 0.25f * udders);
            frame.gameObject.SetActive(dashed);
        }

        /// <summary>Texte auf die volle Kartenbreite legen und die Kartenhöhe nach dem Text richten.</summary>
        void LayoutText(bool sketch)
        {
            var parent = transform.parent as RectTransform;
            float cardW = parent != null && parent.rect.width > 100f ? parent.rect.width - 20f : fallbackWidth;
            float left = sketch ? textLeftSketch : textLeftPlain;
            float w = Mathf.Max(200f, cardW - left - textRight);
            foreach (var t in new[] { title, sub, body })
            {
                var r = t.rectTransform;
                r.anchoredPosition = new Vector2(left, r.anchoredPosition.y);
                r.sizeDelta = new Vector2(w, r.sizeDelta.y);
            }
            float h = body.GetPreferredValues(body.text, w, 0f).y;
            body.rectTransform.sizeDelta = new Vector2(w, h + 4f);
            var le = GetComponent<LayoutElement>();
            if (le != null) le.minHeight = Mathf.Max(sketch ? minHeightSketch : minHeightPlain, bodyTop + h + bottomPad);
        }
    }
}
