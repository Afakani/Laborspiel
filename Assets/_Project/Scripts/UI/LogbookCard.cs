using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlanErfuellt
{
    /// <summary>
    /// Eintrag im Laborheft (D261): Name mit Unterstreichung, Dosis in Worten, Notiz als Fließtext, daneben eine
    /// Tuscheskizze (Kuh oder Huhn, Größe nach A, Euter nach B, gestrichelter Rahmen bei C) und Rotstift des Direktors.
    /// Alle Texte liegen auf den Linien des Hefts.
    /// </summary>
    public class LogbookCard : MonoBehaviour
    {
        [SerializeField] HandwritingText title, sub, body, remark;
        [SerializeField] RectTransform underline;
        [SerializeField] RectTransform sketchRoot;
        [SerializeField] Image animal, udder, frame, blot;
        [SerializeField] TMP_Text stamp;
        [SerializeField] Sprite cowSprite, henSprite;
        [Header("Maße in Heftzeilen bzw. Einheiten")]
        [SerializeField] int sketchRows = 5;
        [SerializeField] float sketchWidth = 212f;
        [SerializeField] float remarkIndent = 150f;
        [SerializeField] float remarkTilt = 1.6f;

        public void Setup(HandwritingText titleText, HandwritingText subText, HandwritingText bodyText, HandwritingText remarkText, RectTransform line,
            RectTransform sketch, Image animalImg, Image udderImg, Image frameImg, Image blotImg, Sprite cow, Sprite hen)
        {
            title = titleText;
            sub = subText;
            body = bodyText;
            remark = remarkText;
            underline = line;
            sketchRoot = sketch;
            animal = animalImg;
            udder = udderImg;
            frame = frameImg;
            blot = blotImg;
            cowSprite = cow;
            henSprite = hen;
        }

        public void SetupStamp(TMP_Text stampText) => stamp = stampText;

        /// <summary>Noch nicht gestempelter neuer Eintrag.</summary>
        public bool AwaitsStamp { get; set; }

        /// <summary>Amtlicher Stempel auf einem neuen Eintrag, knallt nach der Wartezeit aufs Papier (D247).</summary>
        public void Stamp(string text, float delay)
        {
            AwaitsStamp = false;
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

        /// <summary>Beim Umblättern mitten im Stempeln: fertig zeigen.</summary>
        void OnDisable()
        {
            if (stamp != null) stamp.rectTransform.localScale = Vector3.one;
        }

        /// <summary>Eintrag schreiben; gibt die Höhe in Heftzeilen zurück (ohne Leerzeile).</summary>
        public int Fill(LogbookEntry e, string remarkText, int index, float width, GameConfig cfg)
        {
            bool sketch = e.section != LogbookSection.Records && !e.locked;
            float w = sketch ? width - sketchWidth : width;
            int rows = 0;
            title.gameObject.SetActive(!e.locked);
            underline.gameObject.SetActive(!e.locked);
            blot.gameObject.SetActive(e.locked && index % 2 == 0);
            if (!e.locked)
            {
                rows += title.Write(e.title, 0f, rows, w);
                underline.anchoredPosition = new Vector2(-6f, -rows * HandwritingText.Rule + 1f);
                underline.sizeDelta = new Vector2(Mathf.Min(w, title.GetComponent<TMP_Text>().preferredWidth + 26f), 11f);
            }
            bool hasSub = !string.IsNullOrEmpty(e.noteSub);
            sub.gameObject.SetActive(hasSub);
            if (hasSub) rows += sub.Write(e.noteSub, 0f, rows, w);
            rows += body.Write(e.note, e.locked ? 30f : 0f, rows, e.locked ? w - 140f : w);
            sketchRoot.gameObject.SetActive(sketch);
            if (sketch)
            {
                rows = Mathf.Max(rows, sketchRows);
                Sketch(e, index, cfg);
            }
            bool note = remarkText != null && !e.locked;
            remark.gameObject.SetActive(note);
            if (note)
            {
                remark.transform.localEulerAngles = new Vector3(0f, 0f, index % 4 == 0 ? remarkTilt : -remarkTilt);
                rows += remark.Write(remarkText, remarkIndent, rows, width - remarkIndent);
            }
            return rows;
        }

        void Sketch(LogbookEntry e, int index, GameConfig cfg)
        {
            sketchRoot.localEulerAngles = new Vector3(0f, 0f, (index * 37 % 9 - 4) * 0.9f);
            animal.sprite = e.kind == AnimalKind.Hen ? henSprite : cowSprite;
            LogbookLogic.SketchShape(e.sketch, cfg, out float scale, out int udders, out bool dashed);
            float max = 1f + cfg.animalVisuals.growPerA * cfg.animalVisuals.growCapA;
            animal.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.72f, 1f, (scale - 1f) / (max - 1f));
            udder.gameObject.SetActive(e.kind == AnimalKind.Cow && udders > 0);
            udder.rectTransform.localScale = Vector3.one * (0.6f + 0.25f * udders);
            frame.gameObject.SetActive(dashed);
        }
    }
}
