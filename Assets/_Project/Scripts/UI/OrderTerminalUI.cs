using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlanErfuellt
{
    /// <summary>
    /// Bestellterminal im Lager (GDD 6.9, D225): eine Liste für den nächsten Morgen, die man bis Schichtende ändern kann.
    /// Die bestellten Mengen bleiben stehen; bezahlt oder erstattet wird nur der Unterschied. Ohne Bestellung kommt die
    /// Standardlieferung. „Empfohlene Menge“ übernimmt die Liste nach dem Plan von morgen (orderHelp).
    /// </summary>
    public class OrderTerminalUI : PanelBase
    {
        static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");
        /// <summary>Text-Schlüssel der Artikel in Bestellreihenfolge (OrderLogic.Items).</summary>
        public static readonly string[] ItemKeys = { "A", "B", "C", "Antidote", "Vodka", "Caviar", "Cloth" };

        [System.Serializable]
        public class Row
        {
            public TMP_Text name;
            public TMP_Text desc;
            public TMP_Text stock;
            public TMP_Text count;
            public TMP_Text price;
            public Button minus;
            public Button plus;
        }

        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text info;
        [SerializeField] TMP_Text pending;
        [SerializeField] TMP_Text headItem;
        [SerializeField] TMP_Text headStock;
        [SerializeField] TMP_Text headCount;
        [SerializeField] TMP_Text headPrice;
        [SerializeField] TMP_Text sum;
        [SerializeField] Button confirm;
        [SerializeField] TMP_Text confirmLabel;
        [SerializeField] Button closeButton;
        [SerializeField] TMP_Text closeLabel;
        [SerializeField] Button recommend;
        [SerializeField] TMP_Text recommendLabel;
        [SerializeField] Color countNone = Color.white;
        [SerializeField] Color countOrdered = Color.green;
        [SerializeField] Row[] rows = new Row[OrderLogic.Items];

        readonly int[] amounts = new int[OrderLogic.Items];

        protected override void Awake()
        {
            base.Awake();
            for (int i = 0; i < rows.Length; i++)
            {
                int idx = i;
                rows[i].minus.onClick.AddListener(() => Change(idx, -1));
                rows[i].plus.onClick.AddListener(() => Change(idx, 1));
            }
            confirm.onClick.AddListener(OnConfirm);
            closeButton.onClick.AddListener(Close);
            recommend.onClick.AddListener(Recommend);
        }

        protected override void OnOpened()
        {
            var gm = GM;
            var t = gm.Texts;
            var s = gm.State;
            var cfg = gm.Config;
            // Schon bestellte Mengen stehen wieder da und lassen sich ändern
            for (int i = 0; i < amounts.Length; i++)
                amounts[i] = s.pendingOrder != null && i < s.pendingOrder.Length ? s.pendingOrder[i] : 0;
            title.text = t.Format("ui.order.title", ("n", s.dayNum + 1));
            var need = TutorialLogic.RequiredOrder(s, cfg);
            info.text = need != null
                ? t.Format("ui.order.infoTutorial", ("list", OrderLogic.List(need, DayCycle.Instance.ItemNames())))
                : s.infected ? t.Format("ui.order.infoInfected", ("n", s.infectedUntilDay)) : t.Get("ui.order.info");
            headItem.text = t.Get("ui.order.headItem");
            headStock.text = t.Get("ui.order.headStock");
            headCount.text = t.Get("ui.order.headCount");
            headPrice.text = t.Get("ui.order.headPrice");
            closeLabel.text = t.Get("ui.order.close");
            recommendLabel.text = t.Get("ui.order.recommend");
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i].name.text = t.Get("ui.order.item" + ItemKeys[i]);
                rows[i].desc.text = t.Get("ui.order.desc" + ItemKeys[i]);
                rows[i].price.text = Money(OrderLogic.Price(cfg, i));
            }
        }

        /// <summary>Wer mit offener Änderung schließt, erfährt, dass sie nicht bestellt ist.</summary>
        protected override void OnClosed()
        {
            if (GM != null && OrderLogic.Changed(GM.State, amounts)) GM.Toast("ui.toasts.orderDiscarded", ToastKind.Warn);
        }

        void Change(int i, int delta)
        {
            int before = amounts[i];
            amounts[i] = Mathf.Max(0, before + delta);
            if (delta > 0 && !Affordable) amounts[i] = before;
            Refresh(false);
        }

        bool Affordable => GM.State.creativeMode || OrderLogic.ChangeCost(GM.State, GM.Config, amounts) <= GM.State.Money;

        public override void Refresh(bool force)
        {
            var gm = GM;
            var t = gm.Texts;
            var s = gm.State;
            bool any = false;
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i].stock.text = OrderLogic.Stock(s, i).ToString();
                rows[i].count.text = amounts[i].ToString();
                rows[i].count.color = amounts[i] > 0 ? countOrdered : countNone;
                rows[i].minus.interactable = amounts[i] > 0;
                any |= amounts[i] > 0;
            }
            sum.text = t.Format("ui.order.sum", ("sum", Money(OrderLogic.Sum(gm.Config, amounts))), ("cash", Money(s.Money)));
            bool changed = OrderLogic.Changed(s, amounts);
            float cost = OrderLogic.ChangeCost(s, gm.Config, amounts);
            confirm.interactable = changed && Affordable;
            confirmLabel.text = !changed ? t.Get(any ? "ui.order.done" : "ui.order.empty")
                : cost > 0f ? t.Format("ui.order.confirm", ("sum", Money(cost)))
                : cost < 0f ? t.Format("ui.order.refund", ("sum", Money(-cost)))
                : t.Get("ui.order.change");
            pending.text = any ? "" : t.Get("ui.order.pendingNone");
        }

        /// <summary>Empfohlene Bestellung für morgen übernehmen (gekürzt auf die Kasse).</summary>
        void Recommend()
        {
            var r = OrderLogic.Recommended(GM.State, GM.Config, true);
            if (r == null) return;
            for (int i = 0; i < amounts.Length; i++) amounts[i] = r[i];
            Refresh(false);
        }

        void OnConfirm()
        {
            if (DayCycle.Instance.PlaceOrder(amounts)) Refresh(true);
        }

        string Money(float v) => GM.Texts.Format("ui.common.money", ("n", Mathf.RoundToInt(v).ToString("N0", German)));
    }
}
