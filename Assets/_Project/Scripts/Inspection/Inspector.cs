using TMPro;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Kommissar-Figur (GDD 9): läuft während der Kontrolle vor der Kammer von rechts nach links, Schild
    /// „KOMMISSAR“ und Verdachtsbalken über dem Kopf, schaut zur Kammer, schwankt beim Wodka.
    /// Zugleich Interaktionsziel „Kommissar Wodka anbieten“.
    /// </summary>
    public class Inspector : Interactable
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] Transform figure;
        [SerializeField] Transform legL, legR, armL, armR, head;
        [SerializeField] GameObject bottle;
        [SerializeField] GameObject loupe;
        /// <summary>Angewinkelter Arm mit der Lupe vor dem Auge, ersetzt den rechten Arm beim Prüfen der Kammer.</summary>
        [SerializeField] GameObject spyArm;
        [SerializeField] Transform overhead;
        [SerializeField] TMP_Text sign;
        [SerializeField] Renderer signPlate;
        [SerializeField] Transform barFill;
        [SerializeField] Color signColor = new Color(0.82f, 0.1f, 0.1f);
        [SerializeField] Color bossSignColor = new Color(0.48f, 0.04f, 0.06f);
        [SerializeField] float headTurnDeg = 55f;
        [SerializeField] float drinkArmDeg = 125f;
        [SerializeField] float loupeArmDeg = 45f, spyTurnDeg = 45f;
        [SerializeField] float scanDeg = 24f, scanFreq = 0.35f, bobHeight = 0.035f;

        // Auftritte (D244)
        [SerializeField] HumanMutation mutation;
        [SerializeField] Transform monocle, list, trail;
        [SerializeField] GameObject spyLoupe;

        const float MonocleDrop = 0.42f, MonocleOut = 0.17f;
        /// <summary>Schleppe der Mängelliste in m je Einheit über der vollen Länge.</summary>
        const float TrailMeters = 3f;

        MaterialPropertyBlock mpb;
        InspectorAct act;
        float actTime, listLen;
        Vector3 monocleRest;
        Transform player, director;
        float phase, drinkK, loupeK, leanK;
        // Wettsalutieren (D246)
        Transform cap;
        Vector3 capRest;
        Quaternion capRestRot;
        int saluteStamps, saluteScore = -1;
        bool shownBoss, visible;
        Camera cam;

        public override string Key => "vodka";

        public void Setup(Transform figureRoot, Transform legLeft, Transform legRight, Transform armLeft, Transform armRight,
            Transform headPivot, GameObject bottleObj, GameObject loupeObj, GameObject spyArmObj, Transform overheadRoot, TMP_Text signText, Renderer plate, Transform fill)
        {
            figure = figureRoot;
            legL = legLeft;
            legR = legRight;
            armL = armLeft;
            armR = armRight;
            head = headPivot;
            bottle = bottleObj;
            loupe = loupeObj;
            spyArm = spyArmObj;
            overhead = overheadRoot;
            sign = signText;
            signPlate = plate;
            barFill = fill;
        }

        public void SetupActs(HumanMutation m, Transform monocleRim, Transform listRoot, Transform listTrail, GameObject loupeAtEye)
        {
            mutation = m;
            monocle = monocleRim;
            list = listRoot;
            trail = listTrail;
            spyLoupe = loupeAtEye;
        }

        void Awake()
        {
            monocleRest = monocle.localPosition;
            cap = head.Find("Cap");
            if (cap != null)
            {
                capRest = cap.localPosition;
                capRestRot = cap.localRotation;
            }
            var fps = FindAnyObjectByType<FirstPersonController>();
            if (fps != null) player = fps.transform;
            var boss = FindAnyObjectByType<UpperDirectorController>();
            if (boss != null) director = boss.transform;
            mpb = new MaterialPropertyBlock();
            SetVisible(false);
        }

        // ---------- Wodka ----------

        public override bool TryGetScore(Vector2 p, out float score)
        {
            score = float.MaxValue;
            if (GM == null || State.inspection == null) return false;
            var c = Cfg.inspector;
            float d = Vector2.Distance(p, new Vector2(State.inspection.x, c.pathZ));
            if (d >= c.vodkaReach) return false;
            score = d - c.vodkaScoreOffset;
            return true;
        }

        public override void GetPrompt(out string text, out bool canUse, out float holdTime)
        {
            var ins = State.inspection;
            if (ins != null && ins.Drinking)
            {
                text = Texts.Get("ui.prompts.vodkaDrinking");
                canUse = false;
            }
            else if (State.vodka > 0)
            {
                text = Texts.Format("ui.prompts.vodkaOffer", ("n", State.vodka));
                canUse = true;
            }
            else
            {
                text = Texts.Get("ui.prompts.vodkaNone");
                canUse = false;
            }
            holdTime = canUse ? Cfg.interaction.hold.vodka : DisabledHold;
        }

        public override void Execute()
        {
            if (!InspectionLogic.OfferVodka(State, Cfg).Report(GM)) return;
            var v = Cfg.inspection.vodka;
            GM.Toast("ui.toasts.vodka", ToastKind.Good, ("sec", Mathf.RoundToInt(v.pauseSec)), ("n", Mathf.RoundToInt(v.suspReduce)));
        }

        // ---------- Darstellung ----------

        void SetVisible(bool on)
        {
            visible = on;
            figure.gameObject.SetActive(on);
            overhead.gameObject.SetActive(on);
        }

        void LateUpdate()
        {
            var gm = GM;
            if (gm == null) return;
            var ins = gm.State.inspection;
            if (ins == null || ins.Arriving)
            {
                if (visible) SetVisible(false);
                return;
            }
            var cfg = gm.Config;
            var c = cfg.inspector;
            if (!visible || shownBoss != ins.boss) ApplyLook(ins.boss, gm);

            float dt = gm.Clock.DeltaTime;
            float t = gm.State.playTime;
            transform.position = LayoutConfig.ToUnity(ins.x, 0f, c.pathZ);

            // Gehen: Beine und Arme pendeln, solange er nicht trinkt
            if (act != ins.act)
            {
                act = ins.act;
                actTime = 0f;
            }
            actTime += dt;
            bool acting = act != InspectorAct.None && !ins.Drinking;
            bool walking = !ins.Drinking && ins.busy <= 0f && dt > 0f;
            if (walking) phase += dt * c.stepFreq * Mathf.PI * 2f;
            float swing = walking ? Mathf.Sin(phase) * c.legSwingDeg : 0f;
            legL.localRotation = Quaternion.Euler(swing, 0f, 0f);
            legR.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            armL.localRotation = Quaternion.Euler(-swing * 0.7f, 0f, 0f);

            // Trinken: rechter Arm mit Flasche zum Mund, ganzer Körper schwankt
            drinkK = Mathf.MoveTowards(drinkK, ins.Drinking || act == InspectorAct.Seize && actTime > 1.6f ? 1f : 0f, dt * 3f);
            // Vor der Kammer hebt er die Lupe ans Auge: Arm anheben, dann auf den angewinkelten Arm wechseln
            // Im Verhör betrachtet er damit den Spieler, beim Wettsalutieren liegt die Hand ohne Lupe an der Mütze
            bool saluting = acting && act == InspectorAct.Quarrel && actTime < cfg.inspectorActs.quarrelSec;
            float beats = SaluteShow.Beats(actTime, true);
            float hand = saluting ? SaluteShow.Hand(beats) : 0f, knee = saluting ? SaluteShow.Knee(beats) : 0f, hit = saluting ? SaluteShow.Impact(beats) : 0f;
            bool nearChamber = Mathf.Abs(ins.x - cfg.layout.chamber.x) < cfg.inspection.range;
            bool spying = !ins.Drinking && (acting ? act == InspectorAct.Ask || act == InspectorAct.React : nearChamber);
            loupeK = Mathf.MoveTowards(loupeK, spying ? 1f : 0f, dt * 2f);
            armR.localRotation = Quaternion.Euler(swing * 0.7f * (1f - loupeK) - Mathf.Max(drinkArmDeg * drinkK, loupeArmDeg * loupeK), 0f, 0f);
            if (saluting)
            {
                // Der Arm holt seitlich weit aus, das Knie geht hoch wie beim Stechschritt
                armR.localRotation = Quaternion.Euler(0f, 0f, hand * 150f);
                legR.localRotation = Quaternion.Euler(-80f * knee, 0f, 0f);
                armL.localRotation = Quaternion.Euler(35f * knee, 0f, 0f);
            }
            bottle.SetActive(drinkK > 0.05f);
            if (loupe != null) loupe.SetActive(drinkK <= 0.05f);
            bool atEye = (spying && loupeK > 0.6f || saluting && hand > 0.85f) && spyArm != null;
            spyLoupe.SetActive(!saluting);
            if (spyArm != null) spyArm.SetActive(atEye);
            armR.gameObject.SetActive(!atEye);
            float sway = ins.Drinking ? Mathf.Sin(t * c.swayFreq) * c.swayDeg : 0f;
            // Schnüffeln: weit vorgebeugt; Verhör: er rückt einem langsam auf die Pelle
            float lean = !acting ? 0f : act == InspectorAct.Sniff ? 14f + Mathf.Sin(actTime * 13f) * 3f : act == InspectorAct.Ask ? Mathf.Min(9f, actTime * 2f) : saluting ? knee * 6f - hand * 9f : 0f;
            leanK = Mathf.MoveTowards(leanK, lean, dt * (saluting ? 150f : 40f));
            figure.localRotation = Quaternion.Euler(leanK, 0f, sway);
            if (dt > 0f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(Facing(acting, cfg)), Mathf.Min(1f, dt * 5f));
            TickProps(ins, cfg.inspectorActs, dt);
            figure.localPosition = new Vector3(0f, walking ? Mathf.Abs(Mathf.Sin(phase)) * bobHeight : knee * 0.13f, 0f);
            figure.localScale = new Vector3(1f + hit * 0.1f, 1f - hit * 0.13f, 1f + hit * 0.1f);
            TickSalute(saluting, beats, gm);

            // Kopf zur Kammer drehen, wenn sie in Reichweite ist
            float nod = !acting ? 0f : act == InspectorAct.Quarrel ? -18f : act == InspectorAct.Read ? 22f : act == InspectorAct.Sniff ? Mathf.Sin(actTime * 13f) * 9f : act == InspectorAct.Monocle ? 24f : 0f;
            float yaw = ins.Drinking || acting ? 0f : Mathf.Sin(t * scanFreq * Mathf.PI * 2f) * scanDeg;
            if (!acting && nearChamber)
            {
                var chamberPos = LayoutConfig.ToUnity(cfg.layout.chamber.x, 0f, cfg.layout.chamber.z);
                var local = transform.InverseTransformDirection(chamberPos - transform.position);
                yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -headTurnDeg, atEye ? spyTurnDeg : headTurnDeg);
            }
            head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(nod, yaw, 0f), Mathf.Min(1f, dt * (act == InspectorAct.Sniff ? 14f : 4f)));
            head.localScale = Vector3.one * mutation.HeadScale;

            // Verdachtsbalken und Schild zur Kamera
            float k = Mathf.Clamp01(ins.suspicion / cfg.inspection.suspMax);
            var s = barFill.localScale;
            barFill.localScale = new Vector3(Mathf.Max(0.001f, k), s.y, s.z);
            if (cam == null) cam = Camera.main;
            if (cam != null)
            {
                var dir = overhead.position - cam.transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.001f) overhead.rotation = Quaternion.LookRotation(dir);
            }
        }

        /// <summary>Blickrichtung: sonst nach links den Weg entlang, in einer Szene zu dem, um den es geht.</summary>
        Vector3 Facing(bool acting, GameConfig cfg)
        {
            var target = transform.position + Vector3.left;
            if (acting)
                switch (act)
                {
                    case InspectorAct.Quarrel: if (director != null) target = director.position; break;
                    case InspectorAct.Sniff: case InspectorAct.Monocle: target = LayoutConfig.ToUnity(cfg.layout.chamber.x, 0f, cfg.layout.chamber.z); break;
                    case InspectorAct.Seize: target = LayoutConfig.ToUnity(cfg.layout.Station("mixing").x, 0f, cfg.layout.Station("mixing").z); break;
                    default: if (player != null) target = player.position; break;
                }
            var d = target - transform.position;
            d.y = 0f;
            return d.sqrMagnitude > 0.01f ? d : Vector3.left;
        }

        /// <summary>Hüpfende Mütze, Aufstampfen und der Punktestand auf dem Schild.</summary>
        void TickSalute(bool saluting, float beats, GameManager gm)
        {
            if (cap != null)
            {
                cap.localPosition = capRest + Vector3.up * (saluting ? SaluteShow.CapHop(beats) : 0f);
                cap.localRotation = saluting ? Quaternion.Euler(0f, SaluteShow.CapSpin(beats), 0f) * capRestRot : capRestRot;
            }
            if (!saluting)
            {
                // Das Ergebnis bleibt stehen, bis er weitergeht
                if (saluteScore >= 0 && act != InspectorAct.Quarrel) sign.text = SignText(gm);
                if (act != InspectorAct.Quarrel) saluteScore = -1;
                saluteStamps = 0;
                return;
            }
            if (SaluteShow.Stamps(beats) > saluteStamps)
            {
                saluteStamps = SaluteShow.Stamps(beats);
                AudioService.Instance?.PlayAt("stasi_boot", transform.position, 1.15f, 0.9f);
            }
            int mine = SaluteShow.Count(beats), his = SaluteShow.Count(SaluteShow.Beats(actTime, false));
            if (mine + his == saluteScore) return;
            saluteScore = mine + his;
            sign.text = gm.Texts.Format("ui.signs.salute", ("a", mine), ("b", his));
        }

        string SignText(GameManager gm) => gm.Texts.Get(shownBoss ? "ui.signs.inspectorBoss" : "ui.signs.inspector");

        /// <summary>Monokel am Kettchen und die wachsende Mängelliste.</summary>
        void TickProps(Inspection ins, InspectorActsConfig c, float dt)
        {
            float fall = 0f;
            if (act == InspectorAct.Monocle)
            {
                // Fallen, am Kettchen nachfedern, am Ende setzt er es wieder auf
                float t = Mathf.Max(0f, actTime - 0.3f);
                fall = Mathf.Min(1f, t * t * 9f) * (1f - 0.25f * Mathf.Abs(Mathf.Sin(t * 9f)) * Mathf.Exp(-t * 1.6f));
                fall *= Mathf.Clamp01((c.monocleSec - actTime) * 2.5f);
            }
            monocle.localPosition = monocleRest + new Vector3(Mathf.Sin(actTime * 7f) * 0.05f * fall, -MonocleDrop * fall, MonocleOut * fall);

            listLen = Mathf.MoveTowards(listLen, c.listStart + ins.notes.Count * c.listPerNote, dt * 0.5f);
            // Mit Gummiarmen hängt das Klemmbrett tiefer
            float room = Mathf.Clamp01(1f - (mutation.ArmScale - 1f) * 0.85f);
            list.localScale = new Vector3(1f, Mathf.Min(1f, listLen) * room, 1f);
            float over = (listLen - 1f) * TrailMeters;
            if (trail.gameObject.activeSelf != over > 0.05f) trail.gameObject.SetActive(over > 0.05f);
            if (over > 0.05f) trail.localScale = new Vector3(1f, 1f, over);
        }

        void ApplyLook(bool boss, GameManager gm)
        {
            SetVisible(true);
            shownBoss = boss;
            float scale = boss ? gm.Config.inspector.bossScale : 1f;
            transform.localScale = Vector3.one * scale;
            saluteScore = -1;
            sign.text = SignText(gm);
            signPlate.GetPropertyBlock(mpb);
            mpb.SetColor(BaseColorId, boss ? bossSignColor : signColor);
            signPlate.SetPropertyBlock(mpb);
            listLen = gm.Config.inspectorActs.listStart;
            // Laufrichtung: nach links (−X)
            transform.rotation = Quaternion.LookRotation(Vector3.left);
        }
    }
}
