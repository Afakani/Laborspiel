using System.Globalization;
using TMPro;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>Leerer Platz einer noch nicht gekauften Maschine (D249): Umriss am Boden und Schild mit dem Preis.</summary>
    public class UpgradeSpot : MonoBehaviour
    {
        [SerializeField] string typeId;
        [SerializeField] GameObject visual;
        [SerializeField] TMP_Text label;

        bool? unlocked;

        public void Setup(string id, GameObject visualRoot, TMP_Text text)
        {
            typeId = id;
            visual = visualRoot;
            label = text;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State == null) return;
            var s = gm.State;
            bool show = !s.levelMode && !BuildLogic.Owned(s, typeId);
            if (visual.activeSelf != show) visual.SetActive(show);
            if (!show) return;
            var m = BuildLogic.Type(gm.Config, typeId);
            bool free = BuildLogic.Unlocked(s, m) || s.creativeMode;
            if (free == unlocked) return;
            unlocked = free;
            label.text = gm.Texts.Format(free ? "ui.upgrades.sign" : "ui.upgrades.signLocked", ("name", m.displayName),
                ("sum", gm.Texts.Format("ui.common.money", ("n", m.price.ToString("N0", CultureInfo.GetCultureInfo("de-DE"))))));
        }
    }
}
