using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PlanErfuellt
{
    /// <summary>
    /// Auftritte des Kommissars während der Kontrolle (D244): Wettsalutieren mit dem Direktor, Schnüffeln bei verseuchter Luft,
    /// herunterfallendes Monokel, Verhör mit drei Antworten, Beschlagnahmung mit Mutation und die Mängelliste am Ende. Werte aus
    /// inspectorActs, Regeln in InspectorActLogic, die Bewegung dazu macht Inspector. Im Level-Modus tritt er nicht auf.
    /// </summary>
    public class InspectorActs : MonoBehaviour
    {
        /// <summary>Weiter hinten (Unity-Z) liegen die Nebenzimmer, dort fragt er nicht nach.</summary>
        const float HallMinZ = -11.5f;

        [SerializeField] HumanMutation mutation;

        Director director;
        DirectorActs boss;
        Chamber chamber;
        FirstPersonController player;

        Inspection visit;
        bool carried, saidAgain, quarrelPlanned, quarreled, sniffed, monocled, asked, seized, read;
        int noted, step;
        float actTime, inHall, forceQuarrel;
        // Scheinwerfer auf beide beim Wettsalutieren (D246)
        Light[] spots;
        readonly List<string> reading = new List<string>();

        GameManager GM => GameManager.Instance;
        GameState S => GM.State;
        InspectorActsConfig C => GM.Config.inspectorActs;
        AudioService Audio => AudioService.Instance;
        AnimalStats Animal => chamber != null && chamber.HasLivingAnimal ? chamber.Stats : null;
        AnimalStats Visible => S.chamberCovered ? null : Animal;

        public void Setup(HumanMutation m) => mutation = m;

        void Awake()
        {
            director = FindAnyObjectByType<Director>();
            boss = FindAnyObjectByType<DirectorActs>();
            chamber = FindAnyObjectByType<Chamber>();
            player = FindAnyObjectByType<FirstPersonController>();
        }

        void Update()
        {
            var dc = DayCycle.Instance;
            if (GM == null || dc == null || dc.Mode != DayMode.Play) return;
            float dt = GM.Clock.DeltaTime;
            if (dt <= 0f) return;
            var ins = S.inspection;
            if (ins != visit) NewVisit(ins);
            if (ins == null || S.levelMode || ins.Arriving || ins.Drinking) return;

            inHall += dt;
            if (carried && !saidAgain && inHall > 1.5f)
            {
                saidAgain = true;
                Say("inspector.again");
            }
            if (ins.act != InspectorAct.None)
            {
                Tick(ins, dt);
                return;
            }
            float cx = GM.Config.layout.chamber.x, mx = GM.Config.layout.Station("mixing").x;
            bool atChamber = Mathf.Abs(ins.x - cx) < GM.Config.inspection.range, atMixing = Mathf.Abs(ins.x - mx) < 1f;
            if (atChamber || atMixing) TakeNotes(ins, atMixing);

            // Der Direktor geht rechtzeitig dorthin, wo ihn die Kammer nicht verdeckt
            bool beforeChamber = !atChamber && ins.x > cx;
            if (quarrelPlanned && !quarreled && beforeChamber && boss != null) boss.Summon(C.quarrelX);
            if (forceQuarrel > 0f)
            {
                forceQuarrel -= dt;
                ins.busy = Mathf.Max(ins.busy, 0.1f);
                if (boss.InPlace || forceQuarrel <= 0f) Quarrel(ins);
                return;
            }
            // Kurz vor der Kammer salutieren sie auch, wenn er noch unterwegs ist
            if (quarrelPlanned && !quarreled && beforeChamber && ins.x < C.quarrelX && boss != null && (boss.InPlace || ins.x < cx + GM.Config.inspection.range + 0.6f)) Quarrel(ins);
            else if (atChamber && !monocled && MutationLogic.ActOf(Visible ?? Nobody, GM.Config.mutations) == AnimalAct.Fart) Begin(ins, InspectorAct.Monocle);
            else if (atChamber && !sniffed && S.contaminated) Begin(ins, InspectorAct.Sniff);
            else if (!asked && ins.x < C.askFromX && ins.x > C.askToX && PlayerNear()) Ask(ins, null);
            else if (!seized && ins.x <= mx && atMixing && !S.rackHidden && S.serums.Count > 0 && S.inspectorMutation == null) Begin(ins, InspectorAct.Seize);
            else if (!read && ins.x < C.readX) Begin(ins, InspectorAct.Read);
        }

        void LateUpdate()
        {
            bool on = GM != null && S?.inspection != null && S.inspection.act == InspectorAct.Quarrel && director != null;
            if (spots == null)
            {
                if (!on) return;
                spots = new[] { MakeSpot(), MakeSpot() };
            }
            for (int i = 0; i < spots.Length; i++)
            {
                if (spots[i].enabled != on) spots[i].enabled = on;
                if (!on) continue;
                var who = i == 0 ? transform.position : boss.transform.position;
                spots[i].transform.position = who + new Vector3(0f, 4.2f, i == 0 ? 1.6f : -2.4f);
                spots[i].transform.LookAt(who + Vector3.up * 1.1f);
            }
        }

        Light MakeSpot()
        {
            var l = new GameObject("SaluteSpot").AddComponent<Light>();
            l.transform.SetParent(transform.parent, false);
            l.type = LightType.Spot;
            l.spotAngle = 38f;
            l.innerSpotAngle = 30f;
            l.range = 9f;
            l.intensity = 32f;
            l.color = new Color(1f, 0.93f, 0.75f);
            l.shadows = LightShadows.None;
            return l;
        }

        /// <summary>In diesem Bild wurde mit einer Zahlentaste geantwortet, sie wählt dann keinen Inventarplatz.</summary>
        public static bool JustAnswered => Time.frameCount == answerFrame;
        static int answerFrame = -1;

        static readonly AnimalStats Nobody = new AnimalStats();

        void NewVisit(Inspection ins)
        {
            // Die Mutation hält bis zum Ende der nächsten Kontrolle
            if (visit != null && carried) S.inspectorMutation = null;
            visit = ins;
            if (Audio != null) Audio.StopInspector();
            if (ins == null) return;
            carried = S.inspectorMutation != null;
            mutation.Show(S.inspectorMutation, true);
            saidAgain = quarreled = sniffed = monocled = asked = seized = read = false;
            quarrelPlanned = Random.value < C.quarrelChance;
            noted = 0;
            forceQuarrel = 0f;
            inHall = 0f;
        }

        bool PlayerNear()
        {
            if (player == null) return false;
            var p = player.transform.position;
            return p.y < 1.5f && p.z > HallMinZ && Vector2.Distance(new Vector2(p.x, p.z), new Vector2(transform.position.x, transform.position.z)) < C.askRange;
        }

        // ---------- Sprechen ----------

        void Say(string path) => Speak(GM.Texts.Pick(path));

        void Speak(string line)
        {
            float sec = Audio != null ? Audio.SpeechLength(line) : 0f;
            if (director != null) director.Hush(sec + 2f);
            EventBus.RaiseInspectorSpeak(line);
            Audio?.SpeakInspector(line, transform.position + Vector3.up * 1.8f, mutation.VoicePitch);
        }

        // ---------- Szenen ----------

        void Begin(Inspection ins, InspectorAct act)
        {
            actTime = 0f;
            step = 0;
            switch (act)
            {
                case InspectorAct.Quarrel:
                    quarreled = true;
                    InspectorActLogic.Begin(ins, act, C.quarrelSec);
                    Say("inspector.quarrel");
                    GM.Toast("ui.toasts.quarrel", ToastKind.Info);
                    Audio?.Play("fanfare", 1.15f, 0.6f);
                    break;
                case InspectorAct.Sniff:
                    sniffed = true;
                    InspectorActLogic.Begin(ins, act, C.sniffSec);
                    break;
                case InspectorAct.Monocle:
                    monocled = true;
                    InspectorActLogic.Begin(ins, act, C.monocleSec);
                    Audio?.PlayAt("ding", transform.position, 2f, 0.8f, 0.45f);
                    break;
                case InspectorAct.React:
                    InspectorActLogic.Begin(ins, act, C.reactSec);
                    break;
                case InspectorAct.Seize:
                    seized = true;
                    InspectorActLogic.Begin(ins, act, C.seizeSec);
                    Say("inspector.seize");
                    break;
                case InspectorAct.Read:
                    read = true;
                    InspectorActLogic.Begin(ins, act, C.readSec);
                    PrepareReading(ins);
                    break;
            }
        }

        void Quarrel(Inspection ins)
        {
            // Der Direktor muss vorn am Geländer stehen und Zeit haben, sonst fällt es aus
            if (boss != null && boss.Quarrel(C.quarrelSec, transform)) Begin(ins, InspectorAct.Quarrel);
        }

        void Ask(Inspection ins, string id)
        {
            asked = true;
            id ??= InspectorActLogic.PickQuestion(S, GM.Config, Visible, Random.value);
            if (id == null) return;
            actTime = 0f;
            ins.question = id;
            ins.order = InspectorActLogic.Shuffle(() => Random.value);
            InspectorActLogic.Begin(ins, InspectorAct.Ask, C.askSec);
            Speak(GM.Texts.Get("inspector.questions." + id + ".ask"));
        }

        void Tick(Inspection ins, float dt)
        {
            actTime += dt;
            switch (ins.act)
            {
                case InspectorAct.Ask:
                    int key = PressedAnswer();
                    if (key >= 0)
                    {
                        answerFrame = Time.frameCount;
                        Answer(ins, ins.order[key]);
                    }
                    else if (ins.busy <= 0f) Answer(ins, -1);
                    return;
                case InspectorAct.Quarrel:
                    if (step == 0 && actTime > 2.4f)
                    {
                        step = 1;
                        if (director != null) director.SayAny("director.quarrel");
                    }
                    break;
                case InspectorAct.Sniff:
                    if (step == 0 && actTime > 1.8f)
                    {
                        step = 1;
                        Say("inspector.sniff");
                    }
                    break;
                case InspectorAct.Monocle:
                    if (step == 0 && actTime > 1f)
                    {
                        step = 1;
                        Say("inspector.monocle");
                    }
                    break;
                case InspectorAct.Seize:
                    if (step == 0 && ins.busy < C.seizeSec * 0.45f)
                    {
                        step = 1;
                        Drink();
                    }
                    break;
                case InspectorAct.Read:
                    if (step < reading.Count && (Audio == null || !Audio.InspectorTalking) && actTime > C.readSec / Mathf.Max(1, reading.Count) * step)
                        Speak(reading[step++]);
                    break;
            }
            // Erst ausreden, dann weitergehen
            if (ins.busy <= 0f && Audio != null && Audio.InspectorTalking) ins.busy = 0.1f;
            if (ins.busy > 0f) return;
            bool quarrel = ins.act == InspectorAct.Quarrel;
            ins.act = InspectorAct.None;
            if (quarrel) Say("inspector.quarrelEnd");
        }

        int PressedAnswer()
        {
            var kb = Keyboard.current;
            if (kb == null || !GM.PlayerControlEnabled) return -1;
            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) return 0;
            if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) return 1;
            if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) return 2;
            return -1;
        }

        void Answer(Inspection ins, int answer)
        {
            float d = InspectorActLogic.Answer(ins, GM.Config, answer);
            Begin(ins, InspectorAct.React);
            Say("inspector." + (answer < 0 ? "silent" : InspectorActLogic.Answers[answer]));
            if (d < -0.5f) GM.Toast("ui.toasts.askGood", ToastKind.Good, ("n", Mathf.RoundToInt(-d)));
            else if (d > 0.5f) GM.Toast("ui.toasts.askHonest", ToastKind.Bad, ("n", Mathf.RoundToInt(d)));
        }

        /// <summary>Er trinkt: Das zuletzt gemischte Serum bestimmt die Mutation, es bleibt dem Spieler erhalten.</summary>
        void Drink()
        {
            var dose = S.serums.Count > 0 ? S.serums[S.serums.Count - 1].dose : new Dose(1, 0, 0);
            Mutate(InspectorActLogic.PickMutation(GM.Config.humanMutations, dose, "inspector", GameSettings.Creepy, Random.value));
            GM.Toast("ui.toasts.seized", ToastKind.Info);
        }

        void Mutate(string id)
        {
            if (id == null) return;
            S.inspectorMutation = id;
            carried = false;
            mutation.Show(id);
            if (GM.Texts.Has("inspector.mutated." + id)) Say("inspector.mutated." + id);
        }

        // ---------- Mängelliste ----------

        void TakeNotes(Inspection ins, bool atMixing)
        {
            if (!InspectorActLogic.Note(ins, S, GM.Config, Animal, atMixing)) return;
            if (noted++ < 2 && (Audio == null || !Audio.InspectorTalking && !Audio.DirectorTalking)) Say("inspector.noted");
        }

        void PrepareReading(Inspection ins)
        {
            reading.Clear();
            foreach (var id in ins.notes)
                if (reading.Count < C.readNotes) reading.Add(GM.Texts.Pick("inspector.notes." + id));
            var any = new List<string>(GM.Texts.GetList("inspector.notes.general"));
            while (reading.Count < C.readNotes && any.Count > 0)
            {
                int i = Random.Range(0, any.Count);
                reading.Add(any[i]);
                any.RemoveAt(i);
            }
        }

        // ---------- Konsole ----------

        /// <summary>Szene sofort spielen (er muss in der Halle sein). false = geht gerade nicht.</summary>
        public bool Trigger(InspectorAct act, string question = null)
        {
            var ins = S.inspection;
            if (ins == null || S.levelMode) return false;
            if (ins != visit) NewVisit(ins);
            ins.act = InspectorAct.None;
            ins.busy = ins.pause = 0f;
            ins.question = null;
            if (act == InspectorAct.Quarrel)
            {
                // Erst holt er den Direktor, dann geht es los
                if (boss == null || !boss.CanQuarrel) return false;
                ins.x = C.quarrelX;
                quarrelPlanned = true;
                quarreled = false;
                forceQuarrel = 12f;
                return true;
            }
            if (act == InspectorAct.Ask) Ask(ins, question);
            else Begin(ins, act);
            return ins.act == act;
        }

        /// <summary>Bestimmte Mutation geben.</summary>
        public void ForceMutation(string id)
        {
            if (S.inspection != visit) NewVisit(S.inspection);
            Mutate(id);
        }
    }
}
