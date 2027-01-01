using TMPro;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Lässt einen Text von Hand geschrieben wirken (D261): Buchstaben tanzen leicht um die Zeile, kippen, sind
    /// verschieden groß und die Tinte ist ungleich satt. Zeilen liegen genau auf der Liniatur des Hefts.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class HandwritingText : MonoBehaviour
    {
        /// <summary>Zeilenabstand des Hefts in Oberflächen-Einheiten (wie RULE in Tools/gen_logbook_art.py).</summary>
        public const float Rule = 36f;

        [SerializeField] float wobble = 1.1f;
        [SerializeField] float tiltDeg = 2.6f;
        [SerializeField] float sizeVar = 0.05f;
        [SerializeField] float inkVar = 0.16f;
        [Header("Abstand der Schrift über der Linie")]
        [SerializeField] float overLine = 5f;

        TMP_Text text;

        TMP_Text Text => text != null ? text : text = GetComponent<TMP_Text>();

        void OnEnable()
        {
            Text.OnPreRenderText += Scribble;
            Text.ForceMeshUpdate();
        }

        void OnDisable() => Text.OnPreRenderText -= Scribble;

        /// <summary>Text ab einer Heftzeile setzen; gibt die Zahl der benutzten Zeilen zurück.</summary>
        public int Write(string content, float x, int row, float width)
        {
            var t = Text;
            var face = t.font.faceInfo;
            float k = t.fontSize / face.pointSize;
            t.lineSpacing = (Rule - face.lineHeight * k) / (t.fontSize * 0.01f);
            t.text = content;
            var rt = t.rectTransform;
            rt.sizeDelta = new Vector2(width, Rule);
            rt.anchoredPosition = new Vector2(x, -(row + 1) * Rule + overLine + face.ascentLine * k);
            t.ForceMeshUpdate();
            return Mathf.Max(1, t.textInfo.lineCount);
        }

        /// <summary>Fester Zufall je Zeichen, damit die Schrift nicht flackert.</summary>
        static float Rand(int i, int salt)
        {
            float v = Mathf.Sin(i * 12.9898f + salt * 78.233f) * 43758.5453f;
            return (v - Mathf.Floor(v)) * 2f - 1f;
        }

        void Scribble(TMP_TextInfo info)
        {
            int seed = Text.text.Length * 7;
            for (int i = 0; i < info.characterCount; i++)
            {
                var c = info.characterInfo[i];
                if (!c.isVisible) continue;
                var mesh = info.meshInfo[c.materialReferenceIndex];
                int v = c.vertexIndex, n = i + seed;
                // langsames Auf und Ab der Zeile plus Zittern je Buchstabe
                float dy = Mathf.Sin(n * 0.37f) * wobble * 0.8f + Rand(n, 1) * wobble;
                var q = Quaternion.Euler(0f, 0f, Rand(n, 2) * tiltDeg);
                float s = 1f + Rand(n, 3) * sizeVar;
                var mid = new Vector3((mesh.vertices[v].x + mesh.vertices[v + 2].x) * 0.5f, c.baseLine, 0f);
                float ink = 1f - inkVar * (0.5f + 0.5f * Mathf.Sin(n * 0.21f + Rand(n, 4)));
                for (int k = 0; k < 4; k++)
                {
                    mesh.vertices[v + k] = mid + q * ((mesh.vertices[v + k] - mid) * s) + Vector3.up * dy;
                    var col = mesh.colors32[v + k];
                    col.a = (byte)(col.a * ink);
                    mesh.colors32[v + k] = col;
                }
            }
        }
    }
}
