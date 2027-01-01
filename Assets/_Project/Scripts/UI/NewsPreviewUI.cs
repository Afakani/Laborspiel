using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>Kasten „Programmvorschau“ in der Sendung nach der Schicht (D250, Inhalt aus PreviewLogic).</summary>
    public class NewsPreviewUI : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] TMP_Text title, body;

        bool shown;

        public void Setup(GameObject rootObj, TMP_Text titleText, TMP_Text bodyText)
        {
            root = rootObj;
            title = titleText;
            body = bodyText;
        }

        void Awake() => root.SetActive(false);

        void Update()
        {
            var dc = DayCycle.Instance;
            bool want = dc != null && dc.ShowPreview;
            if (want == shown) return;
            shown = want;
            if (want)
            {
                var gm = GameManager.Instance;
                List<string> lines = PreviewLogic.Lines(gm.State, gm.Config, gm.Texts, GameSettings.Creepy);
                title.text = gm.Texts.Get("ui.preview.title");
                body.text = string.Join("\n", lines.ConvertAll(l => "• " + l));
            }
            root.SetActive(want);
        }
    }
}
