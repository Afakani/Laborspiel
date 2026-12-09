using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PlanErfuellt
{
    /// <summary>
    /// Physisches Checkboard (Klemmbrett) in der Hand (D177):
    /// Mit TAB hochklappen/wegstecken. Zeigt live den aktuellen Plan (Milch/Eier/Fleisch Soll & Ist) auf dem Papier.
    /// </summary>
    public class ClipboardView : MonoBehaviour
    {
        public static bool IsRaised { get; private set; }

        [SerializeField] Transform board;
        [SerializeField] TMP_Text headerText;
        [SerializeField] TMP_Text bodyText;

        static readonly Vector3 HiddenPos = new Vector3(-0.34f, -0.58f, 0.36f);
        static readonly Vector3 HiddenRot = new Vector3(45f, 14f, 8f);
        static readonly Vector3 RaisedPos = new Vector3(-0.14f, -0.06f, 0.44f);
        static readonly Vector3 RaisedRot = new Vector3(-8f, 12f, 2f);

        float blend;
        float refreshTimer;
        readonly StringBuilder sb = new StringBuilder(256);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() => IsRaised = false;

        public void Setup(Transform boardTf, TMP_Text header, TMP_Text body)
        {
            board = boardTf;
            headerText = header;
            bodyText = body;
        }

        void Start()
        {
            IsRaised = false;
            if (board != null)
            {
                board.localPosition = HiddenPos;
                board.localEulerAngles = HiddenRot;
                board.gameObject.SetActive(false);
            }
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || board == null) return;
            var dc = DayCycle.Instance;
            bool inPlay = dc == null || dc.Mode == DayMode.Play;

            if (!inPlay || gm.PanelOpen || gm.Clock.Paused)
            {
                IsRaised = false;
            }
            else if (gm.PlayerControlEnabled)
            {
                var kb = Keyboard.current;
                if (kb != null && kb.tabKey.wasPressedThisFrame)
                {
                    IsRaised = !IsRaised;
                    if (AudioService.Instance != null) AudioService.Instance.Play("click", 0.45f);
                    refreshTimer = 0f;
                }
            }

            float target = IsRaised ? 1f : 0f;
            blend = Mathf.MoveTowards(blend, target, Time.unscaledDeltaTime * 7.5f);
            bool vis = blend > 0.01f;
            if (board.gameObject.activeSelf != vis) board.gameObject.SetActive(vis);
            if (!vis) return;

            float s = blend * blend * (3f - 2f * blend);
            board.localPosition = Vector3.Lerp(HiddenPos, RaisedPos, s);
            board.localRotation = Quaternion.Slerp(Quaternion.Euler(HiddenRot), Quaternion.Euler(RaisedRot), s);

            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer <= 0f)
            {
                refreshTimer = 0.2f;
                RefreshText(gm);
            }
        }

        void RefreshText(GameManager gm)
        {
            var s = gm.State;
            var q = s.quota;
            if (q == null)
            {
                if (headerText != null) headerText.text = "CHECKBOARD";
                if (bodyText != null) bodyText.text = "Kein aktiver Plan.";
                return;
            }

            if (headerText != null)
            {
                int sec = Mathf.Max(0, Mathf.CeilToInt(q.left));
                string timeStr = s.levelMode ? $"{Mathf.FloorToInt(q.elapsed)}s" : $"{sec / 60}:{sec % 60:00}";
                headerText.text = s.levelMode
                    ? $"LEVEL {s.planIdx + 1}/5   {timeStr}"
                    : $"PLAN {s.planIdx + 1}/{gm.Config.day.plans}   {timeStr}";
            }

            sb.Clear();
            AppendRow("MILCH", s.totals.m, q.target.m);
            AppendRow("EIER", s.totals.e, q.target.e);
            AppendRow("FLEISCH", s.totals.f, q.target.f);
            sb.AppendLine();
            sb.AppendLine(s.pultTank != null
                ? "PULT: Tank eingesetzt"
                : "PULT: Leer (F einsetzen)");
            sb.Append($"INVENTAR: {s.serums.Count}/{PultTankLogic.SlotCount} Tanks");
            if (bodyText != null) bodyText.text = sb.ToString();
        }

        void AppendRow(string name, float cur, float goal)
        {
            if (goal <= 0.01f) return;
            bool ok = cur >= goal - 0.01f;
            sb.Append(ok ? "[X] " : "[ ] ");
            sb.Append(name);
            sb.Append(": ");
            sb.Append(Mathf.FloorToInt(cur));
            sb.Append(" / ");
            sb.Append(Mathf.RoundToInt(goal));
            sb.AppendLine(" t");
        }
    }
}
