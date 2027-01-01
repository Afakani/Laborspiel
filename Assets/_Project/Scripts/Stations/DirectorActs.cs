using System.Collections.Generic;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Macht den Direktor vom Zuschauer zum Mitspieler (D242): reagiert auf das Tier in der Kammer, äußert Sonderwünsche,
    /// droht und wirft bei großer Wut mit Gegenständen, macht einen Kontrollgang durch die Halle, hält ab Plan 2 ein
    /// Nickerchen oder telefoniert mit Moskau und mutiert, wenn man ihm Serum in den Kaviar mischt. Werte aus directorActs.
    /// Bewegung und Haltung setzt UpperDirectorController um.
    /// </summary>
    public class DirectorActs : MonoBehaviour
    {
        /// <summary>So lange ruft er nach einem eigenen Satz nichts Zufälliges dazwischen.</summary>
        const float HushSec = 9f;

        [SerializeField] Transform throwHand;
        [SerializeField] GameObject[] throwables = new GameObject[0];
        /// <summary>Was ihm nach dem Serum im Kaviar wächst.</summary>
        [SerializeField] HumanMutation mutation;

        UpperDirectorController ctrl;
        Director director;
        Chamber chamber;
        FirstPersonController player;
        CameraShake shake;

        Quota shift;
        float time, throwIn, quietIn, reactIn;
        bool wished, toured, threatened, callNext;
        string seenAct;
        GameObject held;
        float windUp;
        /// <summary>Über die Konsole angestoßener Auftritt, wartet, bis er Zeit hat.</summary>
        DirectorEvent forced;
        // Kontrollgang
        enum Tour { None, Down, Stop, Back }
        Tour tour;
        int stop;
        float stopLeft;
        // Serum im Kaviar
        float spiceLeft, spiceVoiceIn, spiceLineIn;
        string spiceId;
        // Wettsalutieren mit dem Kommissar
        float quarrelLeft, summonLeft;

        GameManager GM => GameManager.Instance;
        DirectorActsConfig C => GM.Config.directorActs;
        GameState S => GM.State;
        bool Later => S.planIdx + 1 >= C.laterFromPlan;
        /// <summary>Er hat gerade nichts Besonderes vor.</summary>
        bool Free => tour == Tour.None && windUp <= 0f && ctrl.Pose == DirectorPose.None && !ctrl.IsDown && !ctrl.Furious;

        public bool OnTour => tour != Tour.None;
        public bool Spiced => spiceLeft > 0f;

        public void Setup(Transform hand, GameObject[] items, HumanMutation changes)
        {
            throwHand = hand;
            throwables = items;
            mutation = changes;
        }

        void Awake()
        {
            ctrl = GetComponent<UpperDirectorController>();
            director = FindAnyObjectByType<Director>();
            chamber = FindAnyObjectByType<Chamber>();
            player = FindAnyObjectByType<FirstPersonController>();
            shake = FindAnyObjectByType<CameraShake>();
        }

        void OnEnable() => EventBus.Risk += OnRisk;
        void OnDisable() => EventBus.Risk -= OnRisk;

        void Update()
        {
            var dc = DayCycle.Instance;
            if (GM == null || dc == null || dc.Mode != DayMode.Play || S.quota == null || S.levelMode) return;
            float dt = GM.Clock.DeltaTime;
            if (dt <= 0f) return;
            if (S.quota != shift) NewShift();
            if (TutorialLogic.Active(S, GM.Config)) return;
            time += dt;

            TickSpice(dt);
            TickQuarrel(dt);
            if (ctrl.IsDown)
            {
                CancelThrow();
                if (S.directorAsleep) WakeUp(null);
                return;
            }
            TickSleep();
            TickReactions(dt);
            TickForced();
            TickWish(dt);
            TickThrow(dt);
            TickTour(dt);
            TickQuiet(dt);
        }

        void NewShift()
        {
            shift = S.quota;
            time = 0f;
            throwIn = C.throwGapSec[0] * 0.5f;
            quietIn = C.quietEverySec;
            wished = toured = threatened = false;
            tour = Tour.None;
            forced = DirectorEvent.None;
            S.wish = null;
            S.directorAsleep = false;
            spiceLeft = quarrelLeft = 0f;
            mutation.Show(null, true);
            ctrl.LookAt(null);
            CancelThrow();
            ctrl.ResetPlace();
        }

        void Say(string path)
        {
            if (director == null) return;
            director.SayAny(path);
            director.Hush(HushSec);
        }

        AnimalStats Living => chamber != null && chamber.HasLivingAnimal ? chamber.Stats : null;

        // ---------- Beobachten ----------

        void OnRisk(RiskEvent e)
        {
            if (GM == null || S.levelMode || (e != RiskEvent.Explosion && e != RiskEvent.ProcessingExplosion)) return;
            if (ctrl.IsDown) return;
            CancelThrow();
            if (S.directorAsleep) WakeUp("director.napWoken");
            ctrl.SetPose(DirectorPose.Duck, C.duckSec);
        }

        void TickReactions(float dt)
        {
            reactIn -= dt;
            if (reactIn > 0f) return;
            reactIn = 0.4f;
            var a = Living;
            string act = a != null && !chamber.IsUltimate && !S.chamberCovered ? MutationLogic.ActOf(a, GM.Config.mutations) : null;
            if (act == seenAct) return;
            seenAct = act;
            if (act == null || !Free) return;
            ctrl.SetPose(act == AnimalAct.Fart ? DirectorPose.HoldNose : DirectorPose.Laugh, C.laughSec);
        }

        // ---------- Sonderwunsch ----------

        void TickWish(float dt)
        {
            if (S.wish != null)
            {
                var e = WishLogic.Tick(S, GM.Config, S.chamberCovered ? null : Living, dt);
                if (e != WishEvent.None) WishOver(e == WishEvent.Done);
                return;
            }
            if (wished || time < C.wishAtSec || !Free || S.inspection != null) return;
            wished = true;
            if (WishLogic.Start(S, GM.Config, Living, Random.value)) SayWish();
        }

        void SayWish()
        {
            AudioService.Instance?.Play("ding", 1.1f, 0.8f);
            Say("director.wish." + S.wish.id);
        }

        void WishOver(bool done)
        {
            if (!done)
            {
                Say("director.wishMissed");
                return;
            }
            GM.Toast("ui.toasts.wishDone", ToastKind.Good, ("n", Mathf.RoundToInt(C.wishMoney)));
            Say("director.wishDone");
            if (Free) ctrl.CelebrateCaviar();
        }

        /// <summary>Konsole: bestimmten Wunsch äußern (id null = auslosen). false = gibt es nicht.</summary>
        public bool Wish(string id)
        {
            var w = System.Array.Find(C.wishes, x => string.Equals(x.id, id, System.StringComparison.OrdinalIgnoreCase));
            if (id != null && w == null) return false;
            S.wish = null;
            wished = true;
            if (w != null) S.wish = new DirectorWish { id = w.id, kind = WishLogic.KindOf(w), left = C.wishSec };
            else if (!WishLogic.Start(S, GM.Config, Living, Random.value)) return false;
            SayWish();
            return true;
        }

        /// <summary>Konsole: laufenden Wunsch erfüllen oder platzen lassen. false = keiner da.</summary>
        public bool EndWish(bool done)
        {
            if (S.wish == null) return false;
            if (done) WishLogic.Pay(S, GM.Config);
            S.wish = null;
            WishOver(done);
            return true;
        }

        // ---------- Konsole ----------

        /// <summary>Auftritt anstoßen: beendet, was er gerade tut, und beginnt, sobald er frei ist.</summary>
        public void Trigger(DirectorEvent e)
        {
            forced = e;
            if (S.directorAsleep) WakeUp(null);
            else if (ctrl.Pose != DirectorPose.None && windUp <= 0f) ctrl.SetPose(DirectorPose.None, 0f);
        }

        void TickForced()
        {
            if (forced == DirectorEvent.None || !Free) return;
            switch (forced)
            {
                case DirectorEvent.Threat: Say("director.threat"); break;
                case DirectorEvent.Throw:
                    if (!CanSee()) return;
                    StartThrow();
                    break;
                case DirectorEvent.Tour:
                    if (!ctrl.CallToFront()) return;
                    StartTour();
                    break;
                case DirectorEvent.Nap:
                    if (!ctrl.CallToFront()) return;
                    StartNap();
                    break;
                case DirectorEvent.Moscow:
                    if (!ctrl.CallToFront()) return;
                    StartCall();
                    break;
            }
            forced = DirectorEvent.None;
        }

        // ---------- Drohen und Werfen ----------

        void TickThrow(float dt)
        {
            if (windUp > 0f)
            {
                windUp -= dt;
                if (windUp <= 0f) Release();
                return;
            }
            if (S.anger < C.throwFromAnger)
            {
                threatened = false;
                return;
            }
            throwIn -= dt;
            if (throwIn > 0f || throwables.Length == 0 || S.directorAsleep || tour != Tour.None || !Free) return;
            // Erst die Drohung, der erste Wurf folgt einige Sekunden später
            if (!threatened)
            {
                threatened = true;
                throwIn = 7f;
                Say("director.threat");
                return;
            }
            if (GM.PanelOpen || !CanSee())
            {
                throwIn = 2f;
                return;
            }
            throwIn = Random.Range(C.throwGapSec[0], C.throwGapSec[1]);
            StartThrow();
        }

        void StartThrow()
        {
            Say("director.throwing");
            windUp = C.throwWindupSec;
            ctrl.SetPose(DirectorPose.WindUp, C.throwWindupSec + 0.25f);
            held = Instantiate(throwables[Random.Range(0, throwables.Length)], throwHand);
            held.transform.localPosition = Vector3.zero;
            held.transform.localRotation = Quaternion.identity;
            held.SetActive(true);
        }

        Vector3 Eyes => transform.position + Vector3.up * 2.3f;

        /// <summary>Freie Wurfbahn zum Spieler, sonst flöge es durch Wände.</summary>
        bool CanSee()
        {
            if (player == null) return false;
            var head = player.Camera.transform.position;
            var d = head - Eyes;
            if (d.magnitude > C.throwRange) return false;
            foreach (var h in Physics.RaycastAll(Eyes, d.normalized, d.magnitude - 0.6f, ~0, QueryTriggerInteraction.Ignore))
                if (!h.collider.transform.IsChildOf(player.transform) && !h.collider.transform.IsChildOf(transform)) return false;
            return true;
        }

        void Release()
        {
            windUp = 0f;
            if (held == null) return;
            var go = held;
            held = null;
            go.transform.SetParent(null, true);
            // Zielt dorthin, wo der Spieler jetzt steht: Wer weitergeht, wird nicht getroffen
            var aim = player.Camera.transform.position + Vector3.down * 0.25f;
            AudioService.Instance?.PlayAt("whoosh", Eyes, 0.9f, 1f);
            go.AddComponent<ThrownObject>().Launch(aim, C.throwFlySec, C.throwArc, player.transform.position.y, OnLanded);
        }

        void OnLanded(Vector3 p)
        {
            var d = player.Camera.transform.position - p;
            bool hit = new Vector2(d.x, d.z).magnitude < C.throwHitRadius && Mathf.Abs(d.y) < 1.5f;
            AudioService.Instance?.PlayAt("stamp", p, hit ? 0.7f : 1.2f, hit ? 1f : 0.7f);
            if (!hit) return;
            player.Stun(C.stunSec, C.stunFactor);
            if (shake != null) shake.Add(C.stunShake);
            GM.Toast("ui.toasts.thrownHit", ToastKind.Bad);
        }

        void CancelThrow()
        {
            windUp = 0f;
            if (held != null) Destroy(held);
            held = null;
        }

        // ---------- Kontrollgang ----------

        Vector3 StopPos(int i) => new Vector3(GM.Config.layout.Station(C.tourStops[i]).x, 0f, C.tourZ);

        void TickTour(float dt)
        {
            switch (tour)
            {
                case Tour.None:
                    if (toured || time < C.tourAtSec || !Free || S.directorAsleep || S.inspection != null || S.quota.left < 60f) return;
                    // Losgehen kann er nur vom vorderen Laufsteg aus
                    if (!ctrl.CallToFront()) return;
                    StartTour();
                    return;
                case Tour.Down:
                    if (!ctrl.GuideDone) return;
                    tour = Tour.Stop;
                    stopLeft = C.tourStopSec;
                    ctrl.LookAt(StopPos(stop) + Vector3.forward * 4f);
                    Say(Finding());
                    return;
                case Tour.Stop:
                    stopLeft -= dt;
                    if (stopLeft > 0f) return;
                    ctrl.LookAt(null);
                    stop++;
                    // Kommt die Parteikontrolle, macht er sich davon
                    if (stop < C.tourStops.Length && S.inspection == null)
                    {
                        tour = Tour.Down;
                        ctrl.Guide(new List<Vector3> { StopPos(stop) }, C.tourSpeed);
                        return;
                    }
                    tour = Tour.Back;
                    var way = new List<Vector3> { new Vector3(ctrl.StairsDown[ctrl.StairsDown.Length - 1].x, 0f, C.tourZ) };
                    for (int i = ctrl.StairsDown.Length - 1; i >= 0; i--) way.Add(ctrl.StairsDown[i]);
                    ctrl.Guide(way, C.tourSpeed * (S.inspection != null ? 1.6f : 1.15f));
                    return;
                case Tour.Back:
                    if (!ctrl.GuideDone) return;
                    ctrl.EndGuide();
                    tour = Tour.None;
                    return;
            }
        }

        void StartTour()
        {
            toured = true;
            tour = Tour.Down;
            stop = 0;
            Say("director.tourStart");
            ctrl.Guide(new List<Vector3>(ctrl.StairsDown) { new Vector3(ctrl.StairsDown[ctrl.StairsDown.Length - 1].x, 0f, C.tourZ), StopPos(0) }, C.tourSpeed);
        }

        /// <summary>Was ihm auffällt: der schlimmste Mangel, sonst ein widerwilliges Lob. Wirkt nicht auf die Wut.</summary>
        string Finding()
        {
            if (S.contaminated) return "director.tourContaminated";
            if (S.beltBroken) return "director.tourBelt";
            if (chamber != null && chamber.State == AnimalState.Unstable) return "director.tourUnstable";
            if (GM.Texts.Has("director.tourAt." + C.tourStops[stop]) && Random.value < 0.7f) return "director.tourAt." + C.tourStops[stop];
            return "director.tourClean";
        }

        // ---------- Nickerchen und Moskau ----------

        void TickQuiet(float dt)
        {
            if (!Later || !Free || S.directorAsleep) return;
            quietIn -= dt;
            if (quietIn > 0f || S.wish != null || S.inspection != null) return;
            bool canNap = S.anger < C.napMaxAnger;
            if (!canNap && !callNext) callNext = true;
            if (!ctrl.CallToFront()) return;
            quietIn = C.quietEverySec;
            if (callNext) StartCall();
            else StartNap();
            callNext = !callNext;
        }

        void StartCall()
        {
            AudioService.Instance?.PlayAt("ding", Eyes, 1.7f, 1f);
            AudioService.Instance?.PlayAt("ding", Eyes, 1.7f, 1f, 0.25f);
            ctrl.SetPose(DirectorPose.Phone, C.callSec);
            Say("director.moscow");
        }

        void StartNap()
        {
            ctrl.SetPose(DirectorPose.Nap, C.napSec);
            S.directorAsleep = true;
        }

        /// <summary>Ausgeschlafen, oder er redet aus anderem Grund und ist damit wach.</summary>
        void TickSleep()
        {
            if (S.directorAsleep && ctrl.Pose != DirectorPose.Nap) WakeUp(ctrl.Speaking ? null : "director.napWoken");
        }

        void WakeUp(string line)
        {
            S.directorAsleep = false;
            if (ctrl.Pose == DirectorPose.Nap) ctrl.SetPose(DirectorPose.None, 0f);
            if (line != null) Say(line);
        }

        // ---------- Serum im Kaviar ----------

        /// <summary>Er hat Serum gegessen: Der stärkste Stoff bestimmt, was ihm wächst.</summary>
        public void Spice(Dose d) => Spice(InspectorActLogic.PickMutation(GM.Config.humanMutations, d, "director", GameSettings.Creepy, Random.value));

        /// <summary>Bestimmte Mutation (Id aus humanMutations).</summary>
        /// <param name="side">Nebenwirkung, null = auslosen</param>
        public void Spice(string id, string side = null)
        {
            spiceId = id;
            spiceLeft = C.spiceSec;
            spiceVoiceIn = 3f;
            spiceLineIn = HushSec;
            mutation.Show(id, false, side ?? HumanSide.Pick(GM.Config.humanMutations, Random.value));
        }

        void TickSpice(float dt)
        {
            ctrl.HeadScale = mutation.HeadScale;
            ctrl.SkinTint = mutation.SkinTint;
            mutation.Still = ctrl.IsDown || ctrl.Pose == DirectorPose.Nap;
            if (spiceLeft <= 0f) return;
            spiceLeft -= dt;
            if (spiceLeft <= 0f)
            {
                mutation.Show(null);
                Say("director.spiceOver");
                return;
            }
            if (spiceLineIn > 0f)
            {
                spiceLineIn -= dt;
                if (spiceLineIn <= 0f && Free && GM.Texts.Has("director.spiced." + spiceId)) Say("director.spiced." + spiceId);
            }
            spiceVoiceIn -= dt;
            if (spiceVoiceIn > 0f) return;
            spiceVoiceIn = C.spiceVoiceSec;
            if (spiceId == "udder" || spiceId == "beak") AudioService.Instance?.PlayAt(spiceId == "udder" ? "moo" : "cluck", Eyes, 0.8f, 1f);
            else if (spiceId == "propeller") AudioService.Instance?.PlayAt("act_propeller", Eyes, 1f, 0.7f);
            else if (spiceId == "spring" || spiceId == "round") AudioService.Instance?.PlayAt("act_boing", Eyes, spiceId == "round" ? 0.7f : 1f, 0.7f);
        }

        // ---------- Streit mit dem Kommissar ----------

        /// <summary>Kann er gerade zum Wettsalutieren kommen?</summary>
        public bool CanQuarrel => !S.levelMode && !TutorialLogic.Active(S, GM.Config) && !S.directorAsleep && Free;

        /// <summary>Er steht dort, wo man ihn beim Wettsalutieren gut sieht.</summary>
        public bool InPlace => ctrl.AtCall;

        /// <summary>Holt ihn ans Geländer neben die Kammer (D246); gilt nur, solange der Kommissar weiter ruft.</summary>
        public void Summon(float x)
        {
            if (!CanQuarrel) return;
            summonLeft = 1f;
            ctrl.CallTo(x);
        }

        /// <summary>Beide salutieren um die Wette (D244). false = er hat gerade keine Zeit oder steht nicht vorn am Geländer.</summary>
        public bool Quarrel(float sec, Transform rival)
        {
            if (!CanQuarrel || !ctrl.CallToFront()) return false;
            quarrelLeft = sec;
            ctrl.LookAt(rival.position);
            ctrl.SetPose(DirectorPose.Salute, sec);
            return true;
        }

        void TickQuarrel(float dt)
        {
            if (summonLeft > 0f && quarrelLeft <= 0f)
            {
                summonLeft -= dt;
                if (summonLeft <= 0f) ctrl.CallTo(null);
            }
            if (quarrelLeft <= 0f) return;
            quarrelLeft -= dt;
            if (quarrelLeft > 0f && ctrl.Pose == DirectorPose.Salute) return;
            quarrelLeft = summonLeft = 0f;
            ctrl.CallTo(null);
            ctrl.LookAt(null);
        }
    }
}
