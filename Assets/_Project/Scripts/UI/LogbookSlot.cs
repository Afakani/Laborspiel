using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlanErfuellt
{
    /// <summary>
    /// Feld „LOGBUCH [L]“ neben dem Checkboard (D247): Bei ungelesenen Einträgen leuchtet der Rahmen, das Feld wackelt
    /// ungeduldig und trägt einen roten Stempel mit der Anzahl, bis das Logbuch geöffnet wird.
    /// </summary>
    public class LogbookSlot : MonoBehaviour
    {
        /// <summary>Dauer des Hüpfers bei einem neuen Eintrag und Abstand der Wackler danach in s.</summary>
        const float JumpSec = 0.7f, WiggleEvery = 5f, WiggleSec = 0.6f;

        [SerializeField] Image frame;
        [SerializeField] TMP_Text label, badgeText;
        [SerializeField] RectTransform badge;
        [SerializeField] Color normalFrame = new Color(0.28f, 0.31f, 0.28f, 0.9f), newFrame = new Color(1f, 0.82f, 0.29f, 1f), normalText = new Color(0.96f, 0.93f, 0.82f);

        RectTransform rt;
        Vector2 rest;
        int shown = -1;
        float since;

        public void Setup(Image frameImg, TMP_Text name, RectTransform badgeRoot, TMP_Text badgeLabel)
        {
            frame = frameImg;
            label = name;
            badge = badgeRoot;
            badgeText = badgeLabel;
        }

        void Awake()
        {
            rt = (RectTransform)transform;
            rest = rt.anchoredPosition;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State == null) return;
            int n = gm.State.logbookNew.Count;
            if (n != shown)
            {
                if (n > shown && shown >= 0)
                {
                    since = 0f;
                    AudioService.Instance?.Play("stamp", 1.1f, 0.7f);
                }
                shown = n;
                label.text = gm.Texts.Get("ui.logbook.slot");
                badge.gameObject.SetActive(n > 0);
                badgeText.text = gm.Texts.Format("ui.logbook.slotNew", ("n", n));
            }
            since += Time.deltaTime;
            float jump = n > 0 && since < JumpSec ? Mathf.Sin(since / JumpSec * Mathf.PI) : 0f;
            float w = Mathf.Repeat(since - JumpSec, WiggleEvery);
            float wiggle = n > 0 && since > JumpSec && w < WiggleSec ? Mathf.Sin(w * 40f) * (1f - w / WiggleSec) * 5f : 0f;
            rt.anchoredPosition = rest + Vector2.up * (jump * 46f);
            rt.localScale = Vector3.one * (1f + jump * 0.25f);
            rt.localRotation = Quaternion.Euler(0f, 0f, wiggle + jump * Mathf.Sin(since * 38f) * 6f);
            float glow = n > 0 ? Mathf.Sin(since * 4f) * 0.35f + 0.65f : 0f;
            frame.color = Color.Lerp(normalFrame, newFrame, glow);
            label.color = Color.Lerp(normalText, newFrame, glow);
        }
    }
}
