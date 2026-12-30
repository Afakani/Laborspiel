using TMPro;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>Kleine Karte rechts oben, solange der Direktor einen Sonderwunsch hat (D242): Tier, Rezept und Restzeit.</summary>
    public class WishHud : MonoBehaviour
    {
        [SerializeField] GameObject card;
        [SerializeField] TMP_Text label, clock;

        DirectorWish shown;
        int shownSec = -1;
        bool shownCreepy;

        void Awake() => card.SetActive(false);

        void LateUpdate()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State == null) return;
            var dc = DayCycle.Instance;
            var w = dc != null && dc.Mode == DayMode.Play ? gm.State.wish : null;
            if (card.activeSelf != (w != null)) card.SetActive(w != null);
            if (w == null)
            {
                shown = null;
                return;
            }
            if (w != shown || shownCreepy != GameSettings.Creepy)
            {
                shown = w;
                shownCreepy = GameSettings.Creepy;
                var d = WishLogic.Recipe(w, gm.Config, shownCreepy);
                string recipe = (d.A > 0 ? " A" + d.A : "") + (d.B > 0 ? " B" + d.B : "") + (d.C > 0 ? " C" + d.C : "");
                label.text = gm.Texts.Format("ui.wish.card", ("animal", gm.Texts.Get(w.kind == AnimalKind.Cow ? "ui.wish.cow" : "ui.wish.hen")),
                    ("what", gm.Texts.Get("mutations." + w.id)), ("recipe", recipe.Trim()));
            }
            int sec = Mathf.CeilToInt(w.left);
            if (sec == shownSec) return;
            shownSec = sec;
            clock.text = $"{sec / 60}:{sec % 60:00}";
        }
    }
}
