using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlanErfuellt
{
    /// <summary>
    /// Seite „Maschinen“ am Bestellterminal (D249): fünf feste Upgrades, einmal bezahlen, sofort aufgebaut.
    /// In der Einführung ist die Seite nicht zu erreichen.
    /// </summary>
    public class MachineShopUI : MonoBehaviour
    {
        static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");

        [System.Serializable]
        public class Row
        {
            public string id;
            public Image picture;
            public TMP_Text name, desc, label;
            public Button buy;
        }

        [SerializeField] GameObject page;
        [SerializeField] Button toggle;
        [SerializeField] TMP_Text toggleLabel, title, info, cash;
        [SerializeField] Row[] rows = new Row[0];
        [SerializeField] Color owned = new Color(0.45f, 0.9f, 0.5f), open = Color.white, locked = Color.gray;

        public void Setup(GameObject pageRoot, Button toggleButton, TMP_Text titleText, TMP_Text infoText, TMP_Text cashText, Row[] list)
        {
            page = pageRoot;
            toggle = toggleButton;
            toggleLabel = toggleButton.GetComponentInChildren<TMP_Text>();
            title = titleText;
            info = infoText;
            cash = cashText;
            rows = list;
        }

        void Awake()
        {
            toggle.onClick.AddListener(() => page.SetActive(!page.activeSelf));
            foreach (var r in rows)
            {
                var row = r;
                r.buy.onClick.AddListener(() => Buy(row.id));
            }
        }

        void OnEnable() => page.SetActive(false);

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State == null) return;
            var s = gm.State;
            var cfg = gm.Config;
            var t = gm.Texts;
            toggle.gameObject.SetActive(!TutorialLogic.Active(s, cfg));
            toggleLabel.text = t.Get(page.activeSelf ? "ui.upgrades.tabBack" : "ui.upgrades.tab");
            if (!page.activeSelf) return;
            title.text = t.Get("ui.upgrades.title");
            info.text = t.Get("ui.upgrades.info");
            cash.text = t.Format("ui.upgrades.cash", ("cash", Money(t, s.Money)));
            foreach (var r in rows)
            {
                var m = BuildLogic.Type(cfg, r.id);
                bool has = BuildLogic.Owned(s, r.id), free = BuildLogic.Unlocked(s, m) || s.creativeMode;
                r.name.text = m.displayName;
                r.desc.text = t.Format("ui.upgrades.desc." + r.id, ("n", Amount(m).ToString("0.#", German)));
                r.label.text = has ? t.Get("ui.upgrades.owned") : free ? t.Format("ui.upgrades.buy", ("sum", Money(t, m.price))) : t.Format("ui.upgrades.locked", ("n", m.unlockPlanIdx + 1));
                r.label.color = has ? owned : free ? open : locked;
                r.buy.interactable = !has && free && (s.creativeMode || s.Money >= m.price);
                r.picture.color = has || free ? Color.white : new Color(0.1f, 0.09f, 0.08f, 0.9f);
            }
        }

        static float Amount(BuildMachineType m) => m.milkPerSec + m.eggsPerSec + m.intervalSec;

        static string Money(TextDatabase t, float v) => t.Format("ui.common.money", ("n", Mathf.RoundToInt(v).ToString("N0", German)));

        void Buy(string id)
        {
            var gm = GameManager.Instance;
            var m = BuildLogic.Type(gm.Config, id);
            if (!BuildLogic.Buy(gm.State, m).Report(gm)) return;
            gm.Toast("ui.toasts.upgradeBought", ToastKind.Good, ("name", m.displayName));
            EventBus.RaiseStation("buildPlaced");
            AudioService.Instance?.Play("stamp", 0.9f, 0.9f);
        }
    }
}
