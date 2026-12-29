using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlanErfuellt
{
    /// <summary>
    /// Farbauswahl für die Uniform des Direktors (D230): je Kleidungsstück eine Zeile mit Farbfeldern, links daneben die
    /// Schneiderpuppe. Jede Wahl gilt sofort; darunter steht, was der Direktor davon hält.
    /// </summary>
    public class WardrobeUI : PanelBase
    {
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text info;
        [SerializeField] TMP_Text comment;
        [SerializeField] TMP_Text[] rowNames = new TMP_Text[0];
        /// <summary>Farbfelder zeilenweise, je Zeile gleich viele.</summary>
        [SerializeField] Button[] swatches = new Button[0];
        [SerializeField] Image[] fills = new Image[0];
        [SerializeField] GameObject[] marks = new GameObject[0];
        [SerializeField] Button resetButton;
        [SerializeField] TMP_Text resetLabel;
        [SerializeField] Button closeButton;
        [SerializeField] TMP_Text closeLabel;

        int PerRow => swatches.Length / rowNames.Length;
        OutfitPartConfig[] Parts => GM.Config.sideRooms.wardrobe.parts;

        protected override void Awake()
        {
            base.Awake();
            for (int i = 0; i < swatches.Length; i++)
            {
                int row = i / PerRow, color = i % PerRow;
                swatches[i].onClick.AddListener(() => Choose(row, color));
            }
            resetButton.onClick.AddListener(ResetOutfit);
            closeButton.onClick.AddListener(Close);
        }

        protected override void OnOpened()
        {
            var t = GM.Texts;
            title.text = t.Get("ui.wardrobe.title");
            info.text = t.Get("ui.wardrobe.info");
            resetLabel.text = t.Get("ui.wardrobe.reset");
            closeLabel.text = t.Get("ui.wardrobe.close");
            comment.text = "";
            for (int i = 0; i < swatches.Length; i++)
            {
                int row = i / PerRow, color = i % PerRow;
                bool has = row < Parts.Length && color < Parts[row].colors.Length;
                swatches[i].gameObject.SetActive(has);
                if (has && ColorUtility.TryParseHtmlString(Parts[row].colors[color], out var c)) fills[i].color = c;
            }
            if (WardrobeStation.Instance != null) WardrobeStation.Instance.ShowPreview(true);
            // Beim Einkleiden vergeht keine Schichtzeit
            GM.Clock.SetHeld(true);
        }

        protected override void OnClosed()
        {
            if (WardrobeStation.Instance != null) WardrobeStation.Instance.ShowPreview(false);
            if (GM != null) GM.Clock.SetHeld(false);
        }

        public override void Refresh(bool force)
        {
            for (int row = 0; row < rowNames.Length; row++)
            {
                bool has = row < Parts.Length;
                rowNames[row].gameObject.SetActive(has);
                if (!has) continue;
                var part = Parts[row];
                int color = RoomLogic.OutfitColor(GM.State, part);
                string key = "ui.wardrobe.parts." + part.id;
                rowNames[row].text = GM.Texts.Format("ui.wardrobe.row", ("part", GM.Texts.Get(key + ".name")), ("color", GM.Texts.Get($"{key}.colors[{color}]")));
                for (int i = 0; i < PerRow; i++) marks[row * PerRow + i].SetActive(i == color);
            }
        }

        void Choose(int row, int color)
        {
            if (!RoomLogic.SetOutfit(GM.State, Parts[row], color)) return;
            string line = GM.Texts.Get($"ui.wardrobe.parts.{Parts[row].id}.comments[{color}]");
            comment.text = GM.Texts.Get("ui.hud.subtitleSpeaker") + line;
            AudioService.Instance?.SpeakDirector(line, false);
            EventBus.RaiseStation("wardrobe");
            Refresh(true);
        }

        void ResetOutfit()
        {
            GM.State.outfit.Clear();
            comment.text = "";
            Refresh(true);
        }
    }
}
