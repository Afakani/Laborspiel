using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Spielablauf (GDD 7, Prototyp startDay/endDay/openOrder/confirmOrder/gameOver): Intro → Bestellterminal →
    /// Schicht (180 s) → Schichtende → nächster Tag bzw. Spielende. Steuert Quote, Sonderwünsche, Sonderauftrag,
    /// Einführung, Leerlauf-Wut und Direktor. Overlays halten die Spielzeit an und geben die Maus frei.
    /// Die Regeln stehen in DayLogic.
    /// </summary>
    public class DayCycle : MonoBehaviour
    {
        static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");

        public static DayCycle Instance { get; private set; }

        Director director;
        Chamber chamber;
        InfectionSystem infection;
        FirstPersonController player;
        InteractionSystem interaction;
        readonly List<DayEvent> events = new List<DayEvent>();
        float idleTimer, dayOverTimer, newsTime, levelEndTimer = -1f;
        bool finalAfterDay, newsAfterDay;
        bool tutDestroyed, tutCentrifuged, tutCryoDone, tutTasted, tutCheckboard;

        public DayMode Mode { get; private set; }
        /// <summary>Laufende Sendung im Staats-TV (gültig in Mode News).</summary>
        public NewsCopy CurrentNews { get; private set; }
        /// <summary>Sekunden seit Beginn der Sendung.</summary>
        public float NewsTime => newsTime;
        /// <summary>Darf die Sendung schon übersprungen werden?</summary>
        /// <summary>Läuft gerade die Sendung nach einer Schicht, auf die noch eine folgt (Programmvorschau, D250)?</summary>
        public bool ShowPreview => Mode == DayMode.News && newsAfterDay && !finalAfterDay && !GM.State.levelMode;
        public bool CanSkipNews => Mode == DayMode.News && newsTime >= GM.Config.news.skipAfterSec;
        /// <summary>Grund des Spielendes (gültig in Mode GameOver).</summary>
        public GameOverKind EndKind { get; private set; }

        GameManager GM => GameManager.Instance;

        void Awake()
        {
            Instance = this;
            director = GetComponent<Director>();
            chamber = FindAnyObjectByType<Chamber>();
            infection = FindAnyObjectByType<InfectionSystem>();
            player = FindAnyObjectByType<FirstPersonController>();
            interaction = FindAnyObjectByType<InteractionSystem>();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void OnEnable()
        {
            EventBus.Overfulfilled += OnOverfulfilled;
            EventBus.Machine += OnMachine;
            EventBus.Station += OnStation;
        }

        void OnDisable()
        {
            EventBus.Overfulfilled -= OnOverfulfilled;
            EventBus.Machine -= OnMachine;
            EventBus.Station -= OnStation;
        }

        void OnMachine(MachineEvent e)
        {
            if (e == MachineEvent.CentrifugeReturned) tutCentrifuged = true;
        }

        void OnStation(string id)
        {
            if (id == "tasting") tutTasted = true;
            if (id == "cryo") tutCryoDone = true;
            if (id == "destroy") tutDestroyed = true;
        }

        void ResetTutorialFlags() => tutDestroyed = tutCentrifuged = tutCryoDone = tutTasted = tutCheckboard = false;

        void Start() => ShowIntro();

        // ---------- Abschnitte ----------

        void SetMode(DayMode m)
        {
            Mode = m;
            bool overlay = m != DayMode.Play && m != DayMode.DayOver;
            if (overlay) EventBus.RaisePanelCloseRequested();
            GM.Clock.SetHeld(overlay);
            GM.PanelOpen = overlay;
            director.Active = m == DayMode.Play && !GM.State.levelMode;
        }

        public void ShowIntro() => SetMode(DayMode.Intro);

        /// <summary>Nur für den Autopiloten (wie Prototyp-Testschritt G.idleT = 0): Leerlauf zurücksetzen.</summary>
        internal void DebugResetIdle() => idleTimer = 0f;

        /// <summary>Einsatzbesprechung bestätigt → Tag 1 (mit oder ohne geführte Einführung).</summary>
        public void StartFromIntro(bool tutorial = true)
        {
            ResetTutorialFlags();
            GM.State.levelMode = false;
            GM.State.creativeMode = false;
            if (!tutorial) GM.State.tutorialStep = -1;
            GM.State.hintsOn = tutorial;
            BeginDay();
        }

        /// <summary>
        /// Einführung im Bett abschließen (D212): Lieferung einer evtl. bestellten Ware ausliefern,
        /// Tutorial-Status zurücksetzen und danach startet der echte Tag 1 / Plan 1 sauber von vorn.
        /// </summary>
        public void FinishTutorialAndStartDay1()
        {
            var s = GM.State;
            var cfg = GM.Config;
            TutorialLogic.Complete(s);
            ResetTutorialFlags();
            if (s.pendingOrder != null)
            {
                OrderLogic.Deliver(s, cfg);
                s.NotifyInventoryChanged();
            }
            s.dayNum = 0;
            s.planIdx = 0;
            s.anger = 0f;
            s.failStreak = 0;
            s.totals.m = 0f;
            s.totals.e = 0f;
            s.totals.f = 0f;
            s.pultTank = null;
            s.mix = default;
            s.mixOutput = null;
            s.mixTimer = 0f;
            s.cryo = null;
            s.beltBroken = false;
            s.contaminated = false;
            s.serums.Clear();
            if (chamber != null) chamber.Clear();
            if (PlayerSerumEffects.Instance != null) PlayerSerumEffects.Instance.ClearImmediate();
            TastingMachine.ResetAll();
            EventBus.RaiseSerumRackChanged();
            if (AudioService.Instance != null) AudioService.Instance.Play("fanfare", 1f, 0.8f);
            GM.Toast("ui.toasts.tutorialDone", ToastKind.Good);
            BeginDay();
        }

        /// <summary>
        /// Level-Modus aus dem Hauptmenü: 5 Level à ca. 1 Minute ohne Schichtuhr, Geld und Bestellen, ohne Einführung
        /// und Direktor-Kommentare. Nicht gespeichert.
        /// </summary>
        public void StartLevelMode()
        {
            var s = GM.State;
            s.levelMode = true;
            s.creativeMode = false;
            s.tutorialStep = -1;
            s.hintsOn = false;
            BeginDay();
        }

        /// <summary>Kreativ-Modus aus dem Hauptmenü (D174/D216): Plan 4/5, unendlich Geld &amp; Mixstoffe, alle Stationen &amp; Ultimates freigeschaltet. Nicht gespeichert.</summary>
        public void StartCreativeMode()
        {
            var s = GM.State;
            s.levelMode = false;
            s.creativeMode = true;
            s.planIdx = 3; // Plan 4 von 5 -> Kryokammer, Hühner, Fleisch & Ultimative Seren direkt freigeschaltet
            s.tutorialStep = -1;
            s.hintsOn = false;
            s.AddMoney(999999f - s.Money);
            for (int i = 0; i < 3; i++) s.substances[i] = 999;
            s.antidote = 99;
            s.cloths = 99;
            s.vodka = 99;
            s.caviar = 99;
            s.NotifyInventoryChanged();
            BeginDay();
        }

        /// <summary>
        /// Schichtbeginn: Lieferung der Bestellung vom Vortag (sonst Standardbestellung, nicht an Tag 1), automatisch
        /// speichern (ruhiger Zustand), dann die Schicht starten.
        /// </summary>
        void BeginDay()
        {
            var s = GM.State;
            if (s.dayNum > 0 && !s.levelMode && !s.creativeMode)
            {
                var (amounts, standard) = OrderLogic.Deliver(s, GM.Config);
                s.NotifyInventoryChanged();
                string list = OrderLogic.List(amounts, ItemNames());
                if (standard) GM.Toast("ui.toasts.standardOrder", ToastKind.Warn, ("list", list.Length > 0 ? list : GM.Texts.Get("ui.order.nothing")));
                else if (list.Length > 0) GM.Toast("ui.toasts.delivery", ToastKind.Good, ("list", list));
            }
            if (!s.levelMode && !s.creativeMode) SaveGame.Save(s);
            StartDay();
        }

        /// <summary>Weiterspielen: gespeicherten Stand (Schichtbeginn, Lieferung schon erfolgt) laden und die Schicht starten.</summary>
        public bool ContinueSaved()
        {
            var d = SaveGame.Load();
            if (d == null) return false;
            GM.LoadState(d.state);
            if (chamber != null) chamber.Clear();
            StartDay();
            return true;
        }

        /// <summary>Namen der Artikel in Bestellreihenfolge (OrderLogic.Items).</summary>
        public string[] ItemNames()
        {
            var keys = OrderTerminalUI.ItemKeys;
            var names = new string[keys.Length];
            for (int i = 0; i < keys.Length; i++) names[i] = GM.Texts.Get("ui.order.item" + keys[i]);
            return names;
        }

        /// <summary>Bestellung am Terminal im Lager: sofort bezahlen, Lieferung morgen früh. false = zu wenig Geld.</summary>
        public bool PlaceOrder(int[] amounts)
        {
            var s = GM.State;
            // Einführung: nur die empfohlene Bestellung
            var need = TutorialLogic.RequiredOrder(s, GM.Config);
            if (need != null && !OrderLogic.Same(amounts, need))
            {
                GM.Toast("ui.errors.tutorialOrder", ToastKind.Bad, ("list", OrderLogic.List(need, ItemNames())));
                return false;
            }
            if (!OrderLogic.Place(s, GM.Config, amounts)) return false;
            if (s.pendingOrder == null)
            {
                GM.Toast("ui.toasts.orderCancelled", ToastKind.Info, ("n", s.dayNum + 1));
                return true;
            }
            GM.Toast("ui.toasts.orderPlaced", ToastKind.Good, ("list", OrderLogic.List(s.pendingOrder, ItemNames())), ("n", s.dayNum + 1));
            EventBus.RaiseStation("order");
            return true;
        }

        void StartDay()
        {
            var gm = GM;
            var s = gm.State;
            DayLogic.StartDay(s, gm.Config, () => Random.value);
            InspectionLogic.OnDayStart(s, gm.Config);
            idleTimer = 0f;
            levelEndTimer = -1f;
            director.ResetTimer(s.dayNum == 1);
            if (s.levelMode)
            {
                // Level: Ziel, Vorrat und leeres Labor aus den Level-Daten
                LevelLogic.StartLevel(s, gm.Config);
                if (chamber != null) chamber.Clear();
            }
            SetMode(DayMode.Play);

            if (!s.levelMode)
            {
                string plan = PlanText(s.quota.target);
                if (s.dayNum == 1 && s.tutorialStep == 0) director.Say(gm.Texts.Get("ui.tutorial.steps[0].say"));
                else director.SayTier("director.start", ("plan", plan));
                gm.Toast("ui.toasts.dayStart", ToastKind.Warn, ("day", s.dayNum), ("plan", s.planIdx + 1), ("max", gm.Config.day.plans), ("text", plan));
                if (s.infected)
                    gm.Toast(s.infectedUntilDay <= s.dayNum ? "ui.toasts.infectedLastDay" : "ui.toasts.infectedDeadline", ToastKind.Bad, ("n", s.infectedUntilDay));
            }
            // Auftragskarte: Zeit steht, bis der Spieler die Schicht beginnt
            EventBus.RaisePanelRequested("dayStart");
        }

        void EndDay()
        {
            var gm = GM;
            var s = gm.State;
            // Tagesrekorde (Prototyp endDay)
            var q = s.quota;
            if (q != null)
            {
                Records.Report(RecordLogic.DayMilk, q.prod.m);
                Records.Report(RecordLogic.DayEggs, q.prod.e);
                Records.Report(RecordLogic.DayMeat, q.prod.f);
            }
            bool collapse = infection != null && infection.CheckCollapse();
            var r = DayLogic.EndDay(s, gm.Config, collapse);
            s.lastDayResult = r.met ? 1 : -1;
            s.lastPlanLine = r.met
                ? gm.Texts.Format("ui.news.planMetLine", ("n", s.dayNum), ("plan", s.planIdx), ("max", gm.Config.day.plans))
                : gm.Texts.Format("ui.news.planFailedLine", ("n", s.dayNum));
            if (collapse) director.SayAny("director.collapse");
            if (!r.met)
            {
                if (!collapse) director.SayTier("director.fail");
                gm.Toast("ui.toasts.planFailed", ToastKind.Bad);
            }
            else if (!s.levelMode)
            {
                foreach (var (key, name) in DayLogic.Unlocks(s.planIdx, gm.Config))
                    gm.Toast(key, ToastKind.Good, ("name", name));
            }
            if (r.siberia && !s.levelMode)
            {
                // Festnahme (ArrestEscort), Mine (MineCinematic), danach GameOver(Siberia)
                SetMode(DayMode.Arrest);
                EventBus.RaiseArrest();
                return;
            }
            if (r.fired && !s.levelMode)
            {
                // Direktor rastet oben aus und ruft persönlich die Stasi (D194)
                SetMode(DayMode.Arrest);
                EventBus.RaiseDirectorRageArrest();
                return;
            }
            finalAfterDay = r.final;
            dayOverTimer = gm.Config.ui.dayEndDelaySec;
            SetMode(DayMode.DayOver);
        }

        /// <summary>
        /// Staats-TV (GDD 11): nach jedem Tag automatisch (afterDay), sonst als Sondersendung oder über den Knopf.
        /// Spielzeit steht; danach Bestellterminal, Spielende oder zurück in die Schicht.
        /// </summary>
        public void ShowNews(bool afterDay)
        {
            var gm = GM;
            CurrentNews = NewsLogic.Compose(gm.State, gm.Config, gm.Texts, () => Random.value);
            newsAfterDay = afterDay;
            newsTime = 0f;
            SetMode(DayMode.News);
            if (NewsStudio.Instance != null) NewsStudio.Instance.Play(CurrentNews);
        }

        /// <summary>Sendung überspringen (Knopf „Weiter“ oder Leertaste), sobald erlaubt.</summary>
        public void SkipNews()
        {
            if (CanSkipNews) EndNews();
        }

        void EndNews()
        {
            if (NewsStudio.Instance != null) NewsStudio.Instance.Stop();
            CurrentNews = null;
            if (!newsAfterDay) SetMode(DayMode.Play);
            else if (finalAfterDay) GameOver(GameOverKind.Final);
            else BeginDay();
        }

        public void GameOver(GameOverKind kind)
        {
            EndKind = kind;
            SetMode(DayMode.GameOver);
            EventBus.RaiseGameOver(kind);
        }

        /// <summary>Endbildschirm: neues Spiel mit Intro.</summary>
        public void NewGame()
        {
            ResetTutorialFlags();
            TastingMachine.ResetAll();
            GM.NewGame();
            if (chamber != null) chamber.Clear();
            ShowIntro();
        }

        // ---------- Schicht ----------

        void Update()
        {
            var gm = GM;
            if (gm == null) return;
            if (Mode == DayMode.News)
            {
                newsTime += Time.unscaledDeltaTime;
                if (InputReader.InteractPressed || InputReader.JumpPressed) SkipNews();
                if (Mode == DayMode.News && newsTime >= gm.Config.news.durationSec) EndNews();
                return;
            }
            if (Mode == DayMode.DayOver)
            {
                dayOverTimer -= Time.unscaledDeltaTime;
                if (dayOverTimer > 0f) return;
                // Level-Modus: sofort das nächste Level, die Sendung kommt nur nach dem letzten
                if (gm.State.levelMode && !finalAfterDay) BeginDay();
                else ShowNews(true);
                return;
            }
            if (Mode != DayMode.Play) return;

            var s = gm.State;
            var cfg = gm.Config;
            float dt = gm.Clock.DeltaTime;
            if (dt <= 0f) return;

            events.Clear();
            DayLogic.Tick(s, cfg, dt, events);
            if (ClipboardView.IsRaised) tutCheckboard = true;
            if (chamber != null)
                TutorialLogic.Tick(s, cfg, new TutorialLogic.Context
                {
                    mixingOpen = s.mix.Total > 0 || (interaction != null && interaction.Current is MixingLever),
                    hasAnimal = chamber.State != AnimalState.Empty,
                    animalDosed = chamber.Stats.dose.Total > 0 || chamber.IsUltimate,
                    destroyed = tutDestroyed,
                    centrifuged = tutCentrifuged,
                    cryoDone = tutCryoDone,
                    tasted = tutTasted,
                    checkboardOpened = tutCheckboard
                }, dt, events);
            // Hinweise bei erstem Auftreten (Kontrolle, Band, Not-Stopp …); neuer Hinweis klingt kurz an
            string newHint = HintLogic.Tick(s, cfg, new HintLogic.Context
            {
                unstable = chamber != null && chamber.State == AnimalState.Unstable,
                checkboardOpened = tutCheckboard
            }, dt);
            if (newHint != null && AudioService.Instance != null) AudioService.Instance.Play("coin", 0.8f);
            // Warnmeldungen in der Bildmitte (Wut, Zeit, Kommissar)
            string warning = WarningLogic.Tick(s, cfg);
            if (warning != null) Alert(warning);

            bool busy = gm.PanelOpen || (player != null && player.IsMoving) || (interaction != null && interaction.IsHoldingActive);
            if (!s.levelMode && !TutorialLogic.Active(s, cfg) && DayLogic.TickIdle(ref idleTimer, busy, s, cfg, dt)) director.SayTier("director.idle");
            // Level-Modus: kurz nach erreichtem Ziel endet das Level
            if (levelEndTimer > 0f)
            {
                levelEndTimer -= dt;
                if (levelEndTimer <= 0f)
                {
                    levelEndTimer = -1f;
                    EndDay();
                    return;
                }
            }

            foreach (var e in events)
            {
                Handle(e);
                if (Mode != DayMode.Play) return;
            }
            if (!s.levelMode && s.anger >= cfg.anger.max) CallStasi();
        }

        /// <summary>Der Direktor ruft die Stasi (volle Wut oder zu viele Schläge): Festnahme beginnt. failedPlan = wegen verfehlter Pläne (Konsole).</summary>
        public void CallStasi(bool failedPlan = false)
        {
            if (Mode != DayMode.Play) return;
            SetMode(DayMode.Arrest);
            if (failedPlan) EventBus.RaiseArrest();
            else EventBus.RaiseDirectorRageArrest();
        }

        void Handle(DayEvent e)
        {
            var gm = GM;
            var s = gm.State;
            switch (e)
            {
                case DayEvent.PlanMet when s.levelMode:
                    OnLevelMet();
                    break;
                case DayEvent.PlanMet:
                    director.SayTier("director.met");
                    // Jubel im Fernseher, Konfetti in der Halle
                    EventBus.RaiseQuotaMet();
                    var prize = s.quota.prize;
                    if (prize > 0f) gm.Toast("ui.toasts.planMetPrize", ToastKind.Good, ("money", Money(prize)));
                    else gm.Toast("ui.toasts.planMet", ToastKind.Good);
                    break;
                case DayEvent.TimeUp:
                    EndDay();
                    break;
                case DayEvent.TutorialStep:
                    // Schritt geschafft: heller Klingelton, der Kasten blinkt (TutorialUI)
                    if (AudioService.Instance != null) AudioService.Instance.Play("coin", 1.5f);
                    director.Say(gm.Texts.Get($"ui.tutorial.steps[{s.tutorialStep}].say"));
                    // Notfall-Übungen im Tutorial auslösen (D215)
                    if (TutorialLogic.IsStep(s, gm.Config, "destroy") && chamber != null)
                    {
                        tutDestroyed = false;
                        chamber.SpawnTutorialUnstableCow();
                        if (AudioService.Instance != null) AudioService.Instance.Play("warn");
                    }
                    else if (TutorialLogic.IsStep(s, gm.Config, "beltRepair"))
                    {
                        s.beltBroken = true;
                        if (AudioService.Instance != null) AudioService.Instance.Play("warn");
                    }
                    // Sicherstellen, dass für Zentrifuge / Kryo / Verkostung immer ein Tank im Inventar liegt (D212/D214)
                    if ((TutorialLogic.IsStep(s, gm.Config, "centrifuge") && MachineLogic.FindForCentrifuge(s) < 0)
                        || (TutorialLogic.IsStep(s, gm.Config, "cryo") && MachineLogic.FindForCryo(s) < 0))
                    {
                        s.serums.Add(new Serum(new Dose(1, 1, 1), SerumStage.Ready));
                        s.selectedSerum = s.serums.Count - 1;
                        EventBus.RaiseSerumRackChanged();
                    }
                    else if (TutorialLogic.IsStep(s, gm.Config, "taste") && s.serums.Count == 0)
                    {
                        s.serums.Add(new Serum(new Dose(0, 1, 0), SerumStage.Ready));
                        s.selectedSerum = s.serums.Count - 1;
                        EventBus.RaiseSerumRackChanged();
                    }
                    break;
                case DayEvent.TutorialDone:
                    gm.Toast("ui.toasts.tutorialDone", ToastKind.Good);
                    break;
            }
        }

        /// <summary>
        /// Level-Modus: Ziel erreicht. Zeit festhalten, Bestzeit prüfen, Meldung „Plan erfüllt“ mit Direktor-Satz
        /// und dem nächsten Level; das Level endet nach levels.endDelaySec.
        /// </summary>
        void OnLevelMet()
        {
            var gm = GM;
            var s = gm.State;
            var t = gm.Texts;
            var cfg = gm.Config;
            int lvl = Mathf.Clamp(s.planIdx, 0, LevelLogic.Count(cfg) - 1);
            float sec = s.quota.elapsed;
            s.levelTimes[lvl] = sec;
            bool best = LevelLogic.RecordTime(lvl, sec);
            EventBus.RaiseQuotaMet();
            EventBus.RaiseAlert(t.Format(best ? "ui.levels.doneBest" : "ui.levels.done", ("time", LevelLogic.Clock(sec))), ToastKind.Good);
            if (AudioService.Instance != null) AudioService.Instance.Play("fanfare");
            bool last = lvl >= LevelLogic.Count(cfg) - 1;
            string story = t.Get($"ui.levels.items[{lvl}].done");
            if (last)
            {
                float total = 0f;
                for (int i = 0; i <= lvl; i++) total += s.levelTimes[i];
                gm.Toast("ui.levels.toastFinal", ToastKind.Good, ("story", story), ("total", LevelLogic.Clock(total)));
            }
            else gm.Toast("ui.levels.toastDone", ToastKind.Good, ("story", story), ("next", t.Get($"ui.levels.items[{lvl}].next")));
            levelEndTimer = Mathf.Max(0.1f, cfg.levels.endDelaySec);
        }

        void OnOverfulfilled(char good)
        {
            var gm = GM;
            gm.Toast("ui.toasts.overfulfil", ToastKind.Good, ("good", GoodName(good)));
        }

        /// <summary>Warnmeldung aus WarningLogic in der Bildmitte zeigen (mit Warnton).</summary>
        void Alert(string id)
        {
            var gm = GM;
            var t = gm.Texts;
            var s = gm.State;
            string text;
            if (id == WarningLogic.TimeLow)
            {
                var q = s.quota;
                var parts = new List<string>();
                string[] keys = { "ui.alerts.missingMilk", "ui.alerts.missingEggs", "ui.alerts.missingMeat" };
                float[] miss = { q.target.m - q.prod.m, q.target.e - q.prod.e, q.target.f - q.prod.f };
                for (int i = 0; i < 3; i++)
                    if (miss[i] > 0.5f) parts.Add(t.Format(keys[i], ("n", Mathf.CeilToInt(miss[i]))));
                text = t.Format("ui.alerts.timeLow", ("sec", Mathf.RoundToInt(gm.Config.day.lateNoticeSec)), ("list", string.Join(", ", parts)));
            }
            else text = t.Format("ui.alerts." + id, ("sec", Mathf.RoundToInt(gm.Config.inspection.announceSec)));
            EventBus.RaiseAlert(text, id == WarningLogic.AngerAnnoyed || id == WarningLogic.InspectionSoon ? ToastKind.Warn : ToastKind.Bad);
            if (AudioService.Instance != null) AudioService.Instance.Play("warn");
            if (id == WarningLogic.InspectionSoon) EventBus.RaiseAnnounce(AnnounceLogic.Soon);
        }

        // ---------- Texte ----------

        public string PlanText(GoodsValues t) =>
            GM.Texts.Format("ui.common.planText", ("m", t.m), ("e", t.e), ("f", t.f));

        public string GoodName(char good) =>
            GM.Texts.Get(good == 'm' ? "ui.common.goodMilk" : good == 'e' ? "ui.common.goodEggs" : "ui.common.goodMeat");

        string Money(float v) => GM.Texts.Format("ui.common.money", ("n", Mathf.RoundToInt(v).ToString("N0", German)));
    }
}
