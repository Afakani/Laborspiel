using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlanErfuellt
{
    /// <summary>
    /// Forschungslogbuch (GDD 12), Taste L: Notizbuch mit Karten (Skizze, Name, Dosis, Vor- und Nachteile),
    /// Abschnitte Geheimakte, Kuriositäten, Rekordtafel. Nur Entdecktes. Karten werden aus einer Vorlage gebaut.
    /// </summary>
    public class LogbookPanel : PanelBase
    {
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text intro;
        [SerializeField] TMP_Text closeLabel;
        [SerializeField] Button closeButton;
        [SerializeField] RectTransform content;
        [SerializeField] LogbookCard cardTemplate;
        [SerializeField] TMP_Text sectionTemplate;
        [SerializeField] GameObject listView;
        [SerializeField] AlbumView album;
        [SerializeField] Button albumButton;
        [SerializeField] TMP_Text albumLabel;
        [SerializeField] Color proColor = new Color(0.16f, 0.45f, 0.15f);
        [SerializeField] Color conColor = new Color(0.62f, 0.12f, 0.1f);

        readonly List<GameObject> spawned = new List<GameObject>();
        string shownKey;

        protected override void Awake()
        {
            base.Awake();
            cardTemplate.gameObject.SetActive(false);
            sectionTemplate.gameObject.SetActive(false);
            closeButton.onClick.AddListener(Close);
            albumButton.onClick.AddListener(() => ShowPage(!album.gameObject.activeSelf));
        }

        protected override void Update()
        {
            base.Update();
            var dc = DayCycle.Instance;
            var gm = GM;
            if (gm == null || dc == null) return;
            if (!InputReader.LogbookPressed) return;
            if (IsOpen) Close();
            else if (dc.Mode == DayMode.Play && !gm.PanelOpen && !gm.Clock.Paused && (BuildMode.Instance == null || !BuildMode.Instance.Active)) Open();
        }

        protected override void OnOpened()
        {
            // Sind nur Mutationen neu, gleich das Album aufschlagen (D248)
            bool other = false, mutation = false;
            foreach (var k in GM.State.logbookNew)
            {
                if (k.StartsWith("M:")) mutation = true;
                else other = true;
            }
            ShowPage(mutation && !other);
        }

        /// <summary>Zwischen Rezepten und Mutationsalbum umschalten (D248).</summary>
        void ShowPage(bool showAlbum)
        {
            album.gameObject.SetActive(showAlbum);
            listView.SetActive(!showAlbum);
            int n = AlbumLogic.Found(GM.State, GM.Config, GameSettings.Creepy), max = AlbumLogic.Items(GM.Config, GameSettings.Creepy).Length;
            albumLabel.text = showAlbum ? GM.Texts.Get("ui.album.tabBack") : GM.Texts.Format("ui.album.tab", ("n", n), ("max", max));
            if (showAlbum)
            {
                title.text = GM.Texts.Format("ui.album.title", ("n", n), ("max", max));
                intro.text = GM.Texts.Format("ui.album.intro", ("sum", GM.Texts.Format("ui.common.money", ("n", GM.Config.album.foundBonus))));
                closeLabel.text = GM.Texts.Get("ui.logbook.close");
                album.Fill(GM.State, GM.Config, GM.Texts, GameSettings.Creepy);
            }
            else ListHeader();
        }

        void ListHeader()
        {
            var t = GM.Texts;
            var s = GM.State;
            var cfg = GM.Config;
            int combos = 0, secrets = 0;
            if (s != null)
            {
                foreach (var k in s.discoveredRecipes)
                {
                    if (k.StartsWith("U:")) secrets++;
                    else combos++;
                }
            }
            int secretsMax = cfg.ultimates != null ? cfg.ultimates.Count : 0;
            int funFound = s != null ? s.foundFunRecipes.Count : 0;
            int funMax = cfg.funRecipes != null ? cfg.funRecipes.Count : 0;

            title.text = $"{t.Get("ui.logbook.title")}  ·  {combos} Rezepte · {secrets}/{secretsMax} Geheim · {funFound}/{funMax} Kuriositäten";
            string controls = "Steuerung: [LMB] Bedienen, Aufheben & Einsetzen · [1–6/Rad] Inventar · [TAB] Checkboard";
            if (s != null && s.quota != null)
            {
                var q = s.quota;
                intro.text = $"{controls}\nAktueller Plan {s.planIdx + 1}: Milch {Mathf.FloorToInt(q.prod.m)}/{Mathf.RoundToInt(q.target.m)} t · Eier {Mathf.FloorToInt(q.prod.e)}/{Mathf.RoundToInt(q.target.e)} t · Fleisch {Mathf.FloorToInt(q.prod.f)}/{Mathf.RoundToInt(q.target.f)} t";
            }
            else intro.text = $"{t.Get("ui.logbook.intro")}\n{controls}";
            closeLabel.text = t.Get("ui.logbook.close");
        }

        /// <summary>Beim Schließen gilt alles als gelesen.</summary>
        protected override void OnClosed()
        {
            if (GM != null && GM.State != null) GM.State.logbookNew.Clear();
            shownKey = null;
        }

        public override void Refresh(bool force)
        {
            var gm = GM;
            var s = gm.State;
            string key = $"{s.discoveredRecipes.Count}|{s.foundFunRecipes.Count}|{RecordsKey(s)}";
            if (!force && key == shownKey) return;
            shownKey = key;
            foreach (var go in spawned) Destroy(go);
            spawned.Clear();

            var t = gm.Texts;
            var entries = LogbookLogic.Build(s, gm.Config, t);
            bool anyCombo = entries.Exists(e => e.section == LogbookSection.Combo);
            if (!anyCombo) Section(t.Get("ui.logbook.empty"), false);
            var current = LogbookSection.Combo;
            // Neues zuerst, mit Stempel (D247)
            var fresh = entries.FindAll(e => e.isNew);
            if (fresh.Count > 0)
            {
                Section(t.Get("ui.logbook.fresh"));
                var stamps = t.GetList("ui.logbook.stamps");
                for (int i = 0; i < fresh.Count; i++)
                {
                    AddCard(fresh[i], gm.Config).Stamp(stamps[(fresh[i].title.Length + i) % stamps.Count], 0.25f + i * 0.35f);
                }
                if (entries.Exists(e => e.section == LogbookSection.Combo && !e.isNew)) Section(t.Get("ui.logbook.known"));
            }
            foreach (var e in entries)
            {
                if (e.isNew) continue;
                if (e.section != current)
                {
                    current = e.section;
                    Section(t.Get(current == LogbookSection.Secret ? "ui.logbook.secretFile" : current == LogbookSection.Curiosity ? "ui.logbook.curiosities" : "ui.logbook.records"));
                }
                AddCard(e, gm.Config);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        }

        LogbookCard AddCard(LogbookEntry e, GameConfig cfg)
        {
            var card = Instantiate(cardTemplate, content);
            card.gameObject.SetActive(true);
            card.Fill(e, Lists(e), cfg);
            spawned.Add(card.gameObject);
            return card;
        }

        static string RecordsKey(GameState s)
        {
            float sum = 0f;
            foreach (var v in s.records.Values) sum += v;
            return sum.ToString("0.0");
        }

        /// <summary>Abschnittszeile; Hinweise in normaler Schrift, nur Überschriften fett (D219).</summary>
        void Section(string text, bool heading = true)
        {
            var h = Instantiate(sectionTemplate, content);
            h.gameObject.SetActive(true);
            h.text = text;
            if (!heading) h.font = intro.font;
            spawned.Add(h.gameObject);
        }

        string Lists(LogbookEntry e)
        {
            var sb = new StringBuilder();
            string pc = ColorUtility.ToHtmlStringRGB(proColor), cc = ColorUtility.ToHtmlStringRGB(conColor);
            foreach (var p in e.pros) sb.Append("<color=#").Append(pc).Append(">+ ").Append(p).Append("</color>\n");
            foreach (var c in e.cons) sb.Append("<color=#").Append(cc).Append(">− ").Append(c).Append("</color>\n");
            return sb.ToString();
        }
    }
}
