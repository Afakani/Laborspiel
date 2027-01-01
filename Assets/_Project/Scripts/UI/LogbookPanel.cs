using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PlanErfuellt
{
    /// <summary>
    /// Forschungslogbuch (GDD 12, D261), Taste L: altes Laborheft zum Umblättern (Knöpfe, Mausrad, Pfeiltasten) mit
    /// handgeschriebenen Einträgen, hinten das Mutationsalbum. Einträge werden aus einer Vorlage gebaut und auf die
    /// Heftseiten verteilt.
    /// </summary>
    public class LogbookPanel : PanelBase
    {
        [SerializeField] HandwritingText title, counts, sectionTemplate;
        [SerializeField] TMP_Text closeLabel, albumLabel, prevLabel, nextLabel, pageLeft, pageRight;
        [SerializeField] Button closeButton, albumButton, prevButton, nextButton;
        [SerializeField] RectTransform leftPage, rightPage;
        [SerializeField] LogbookCard cardTemplate;
        [SerializeField] GameObject listView;
        [SerializeField] AlbumView album;
        [Header("Heftseite")]
        [SerializeField] int rowsPerPage = 22;
        [SerializeField] float flipPause = 0.12f;

        readonly List<GameObject> pages = new List<GameObject>();
        readonly List<(LogbookCard card, int page)> fresh = new List<(LogbookCard, int)>();
        string shownKey;
        int spread, albumSpread, row, index;
        float flipAt;

        bool AlbumOpen => album.gameObject.activeSelf;
        int Spreads => AlbumOpen ? album.Spreads : Mathf.Max(1, (pages.Count + 1) / 2);

        protected override void Awake()
        {
            base.Awake();
            cardTemplate.gameObject.SetActive(false);
            sectionTemplate.gameObject.SetActive(false);
            closeButton.onClick.AddListener(Close);
            albumButton.onClick.AddListener(() => ShowAlbum(!AlbumOpen));
            prevButton.onClick.AddListener(() => Flip(-1));
            nextButton.onClick.AddListener(() => Flip(1));
        }

        protected override void Update()
        {
            base.Update();
            var dc = DayCycle.Instance;
            var gm = GM;
            if (gm == null || dc == null) return;
            if (IsOpen) FlipInput();
            if (!InputReader.LogbookPressed) return;
            if (IsOpen) Close();
            else if (dc.Mode == DayMode.Play && !gm.PanelOpen && !gm.Clock.Paused && (BuildMode.Instance == null || !BuildMode.Instance.Active)) Open();
        }

        void FlipInput()
        {
            if (Time.unscaledTime < flipAt) return;
            float wheel = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
            var k = Keyboard.current;
            if (wheel < 0f || k != null && k.rightArrowKey.wasPressedThisFrame) Flip(1);
            else if (wheel > 0f || k != null && k.leftArrowKey.wasPressedThisFrame) Flip(-1);
        }

        void Flip(int dir)
        {
            int at = AlbumOpen ? albumSpread : spread, to = Mathf.Clamp(at + dir, 0, Spreads - 1);
            if (to == at) return;
            flipAt = Time.unscaledTime + flipPause;
            AudioService.Instance?.Play("page", Random.Range(0.92f, 1.08f), 0.7f);
            if (AlbumOpen) albumSpread = to;
            else spread = to;
            ShowSpread();
        }

        protected override void OnOpened()
        {
            closeLabel.text = GM.Texts.Get("ui.logbook.close");
            prevLabel.text = GM.Texts.Get("ui.logbook.notes.pagePrev");
            nextLabel.text = GM.Texts.Get("ui.logbook.notes.pageNext");
            Refresh(true);
            // Beim ersten neuen Eintrag aufschlagen; sind nur Mutationen neu, gleich das Album (D248)
            bool mutation = false;
            foreach (var k in GM.State.logbookNew) mutation |= k.StartsWith("M:");
            if (fresh.Count > 0) spread = fresh[0].page / 2;
            ShowAlbum(mutation && fresh.Count == 0);
        }

        /// <summary>Zwischen Notizen und Mutationsalbum umschalten (D248).</summary>
        void ShowAlbum(bool on)
        {
            album.gameObject.SetActive(on);
            listView.SetActive(!on);
            var t = GM.Texts;
            int n = AlbumLogic.Found(GM.State, GM.Config, GameSettings.Creepy), max = AlbumLogic.Items(GM.Config, GameSettings.Creepy).Length;
            albumLabel.text = on ? t.Get("ui.album.tabBack") : t.Format("ui.album.tab", ("n", n), ("max", max));
            if (on)
            {
                albumSpread = 0;
                album.Fill(GM.State, GM.Config, t, GameSettings.Creepy);
                Head(t.Format("ui.album.title", ("n", n), ("max", max)),
                    t.Format("ui.album.intro", ("sum", t.Format("ui.common.money", ("n", GM.Config.album.foundBonus)))));
            }
            else ListHead();
            ShowSpread();
        }

        void Head(string left, string right)
        {
            title.Write(left, 0f, 0, leftPage.rect.width);
            counts.Write(right, 0f, 0, rightPage.rect.width);
        }

        void ListHead()
        {
            var s = GM.State;
            var cfg = GM.Config;
            int combos = 0, secrets = 0;
            foreach (var k in s.discoveredRecipes)
            {
                if (k.StartsWith("U:")) secrets++;
                else combos++;
            }
            Head(GM.Texts.Get("ui.logbook.title"), GM.Texts.Format("ui.logbook.notes.counts", ("combos", combos), ("secrets", secrets),
                ("secretsMax", cfg.ultimates.Count), ("fun", s.foundFunRecipes.Count), ("funMax", cfg.funRecipes.Count)));
        }

        /// <summary>Aufgeschlagene Doppelseite zeigen, neue Einträge darauf stempeln.</summary>
        void ShowSpread()
        {
            int at = AlbumOpen ? albumSpread : spread;
            if (AlbumOpen) album.ShowSpread(at);
            for (int i = 0; i < pages.Count; i++) pages[i].SetActive(i / 2 == at);
            prevButton.gameObject.SetActive(at > 0);
            nextButton.gameObject.SetActive(at < Spreads - 1);
            pageLeft.text = (at * 2 + 1).ToString();
            pageRight.text = (at * 2 + 2).ToString();
            if (AlbumOpen) return;
            var stamps = GM.Texts.GetList("ui.logbook.stamps");
            int n = 0;
            foreach (var (card, page) in fresh)
                if (page / 2 == at && card.AwaitsStamp) card.Stamp(LogbookNotes.Choose(stamps, page * 3 + n), 0.25f + n++ * 0.35f);
        }

        /// <summary>Beim Schließen gilt alles als gelesen.</summary>
        protected override void OnClosed()
        {
            if (GM != null && GM.State != null)
            {
                GM.State.logbookNew.Clear();
                // Wer das Heft schon gefunden hat, braucht den Hinweis darauf nicht mehr (D268)
                GM.State.hintsSeen.Add("logbook");
            }
            shownKey = null;
        }

        public override void Refresh(bool force)
        {
            var gm = GM;
            var s = gm.State;
            string key = $"{s.discoveredRecipes.Count}|{s.foundFunRecipes.Count}|{RecordsKey(s)}";
            if (key == shownKey) return;
            shownKey = key;
            foreach (var go in pages) Destroy(go);
            pages.Clear();
            fresh.Clear();
            index = 0;
            // Ausgeschaltete Texte lassen sich nicht messen, sonst rutschen die Einträge übereinander
            bool shown = listView.activeSelf;
            listView.SetActive(true);
            NewPage();

            var t = gm.Texts;
            var entries = LogbookLogic.Build(s, gm.Config, t);
            if (!entries.Exists(e => e.section == LogbookSection.Combo)) Section(t.Get("ui.logbook.empty"), 0);
            var current = LogbookSection.Combo;
            foreach (var e in entries)
            {
                if (e.section != current)
                {
                    current = e.section;
                    Section(t.Get(current == LogbookSection.Secret ? "ui.logbook.secretFile" : current == LogbookSection.Curiosity ? "ui.logbook.curiosities" : "ui.logbook.records"), 4);
                }
                Add(e, gm.Config, t);
            }
            spread = Mathf.Clamp(spread, 0, Mathf.Max(0, (pages.Count - 1) / 2));
            listView.SetActive(shown);
            if (!force) ShowSpread();
        }

        void NewPage()
        {
            var go = new GameObject("Page" + pages.Count, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(pages.Count % 2 == 0 ? leftPage : rightPage, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            pages.Add(go);
            row = 0;
        }

        /// <summary>Block an die nächste freie Zeile setzen; passt er nicht mehr, kommt eine neue Seite.</summary>
        void Place(RectTransform block, int rows, int keepWith)
        {
            if (row > 0 && row + rows + keepWith > rowsPerPage)
            {
                NewPage();
                block.SetParent(pages[pages.Count - 1].transform, false);
            }
            block.anchoredPosition = new Vector2(0f, -row * HandwritingText.Rule);
            row += rows + 1;
        }

        void Add(LogbookEntry e, GameConfig cfg, TextDatabase t)
        {
            var card = Instantiate(cardTemplate, pages[pages.Count - 1].transform);
            card.gameObject.SetActive(true);
            int rows = card.Fill(e, LogbookNotes.Remark(index, t), index, leftPage.rect.width, cfg);
            Place((RectTransform)card.transform, rows, 0);
            index++;
            if (!e.isNew) return;
            card.AwaitsStamp = true;
            fresh.Add((card, pages.Count - 1));
        }

        void Section(string text, int keepWith)
        {
            var host = new GameObject("Section", typeof(RectTransform));
            var rt = (RectTransform)host.transform;
            rt.SetParent(pages[pages.Count - 1].transform, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(leftPage.rect.width, HandwritingText.Rule);
            var h = Instantiate(sectionTemplate, rt);
            h.gameObject.SetActive(true);
            Place(rt, h.Write(text, 0f, 0, leftPage.rect.width), keepWith);
        }

        static string RecordsKey(GameState s)
        {
            float sum = 0f;
            foreach (var v in s.records.Values) sum += v;
            return sum.ToString("0.0");
        }
    }
}
