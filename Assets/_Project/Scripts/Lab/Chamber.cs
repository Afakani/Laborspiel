using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Kammer B-12 mit dem Tier (GDD 5, Prototyp updateSubject/cloneAnimal/applySerum/finishProc).
    /// Zustände: Empty → Enter → Ok ↔ Unstable → Exit | Destroy | Flying → Empty.
    /// Risiken kommen aus RiskLogic; Effekte, Kamerawackeln und Infektion hören auf EventBus.Risk.
    /// </summary>
    public class Chamber : MonoBehaviour
    {
        static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");

        [SerializeField] AnimalVisuals cowModel;
        [SerializeField] AnimalVisuals henModel;
        [SerializeField] AnimalLabel label;
        [SerializeField] Light glowLight;
        [SerializeField] ChamberDoors doors;
        [SerializeField] ParticleSystem exitSteam;

        readonly AnimalStats stats = new AnimalStats();
        readonly List<RiskEvent> riskEvents = new List<RiskEvent>();
        // Zufall als feste Funktion (eine Methodengruppe würde jedes Bild ein neues Delegate-Objekt anlegen)
        static readonly System.Func<float> Rand = RandomValue;
        // Schild über dem Tier: nur neu bauen, wenn sich etwas Sichtbares geändert hat (sonst jedes Bild Texte und Speichermüll)
        int labelHash;
        bool labelBuilt;
        AnimalVisuals model;
        float x, exitZ, drop, pop = 1f, sink, destroyTimer;
        float spinVel, spinAngle, spinHold;
        ButcherRoom butcher;
        bool striking;
        float exitYaw;

        GameManager GM => GameManager.Instance;
        GameState S => GM.State;
        GameConfig Cfg => GM.Config;

        // ---------- Zustand nach außen ----------
        public AnimalState State { get; private set; } = AnimalState.Empty;
        public AnimalKind Kind => stats.kind;
        public int ExperimentNo { get; private set; }
        public float Stability => stats.stability;
        public float UnstableTimer => stats.unstableTimer;
        public float Heat => stats.heat;
        public float FloatHeight => stats.floatHeight;
        public bool InCrisis => stats.crisis != CrisisKind.None;
        public bool IsUltimate => stats.IsUltimate;
        public AnimalStats Stats => stats;
        /// <summary>Meldung über EventBus.Station: das Huhn hat ein Ei gelegt (EggPileFx).</summary>
        public const string EggLaidEvent = "eggLaid";
        /// <summary>Sichtbares Tiermodell (für Effekte, die dem Tier folgen) oder null.</summary>
        public Transform ModelTransform => model != null ? model.transform : null;
        public bool HasLivingAnimal => State == AnimalState.Ok || State == AnimalState.Unstable;
        /// <summary>Lebt ein mutiertes Tier in der Kammer (für Parteikontrolle, Kommissar)?</summary>
        public bool HasMutatedAnimal => HasLivingAnimal && stats.IsMutated;

        /// <summary>Verstärkt Tierleuchten und Glühlicht (Ultimativ-Zwischensequenz).</summary>
        public float GlowBoost
        {
            set
            {
                cowModel.GlowBoost = value;
                henModel.GlowBoost = value;
            }
        }

        /// <summary>Glühen des Tiers 0..1 (für die Parteikontrolle).</summary>
        public float Glow => model != null && HasLivingAnimal ? model.Glow : 0f;

        /// <summary>Sicht von Parteikontrolle und Kommissar auf das Tier.</summary>
        public ChamberView View => new ChamberView
        {
            mutated = HasMutatedAnimal,
            ok = State == AnimalState.Ok,
            unstable = State == AnimalState.Unstable,
            stability = stats.stability,
            floatHeight = stats.floatHeight,
            glow = Glow,
            ultimateId = stats.ultimate != null ? stats.ultimate.id : null,
            funId = stats.fun != null ? stats.fun.id : null,
            doseTotal = stats.dose.Total
        };

        public void SetModels(AnimalVisuals cow, AnimalVisuals hen, AnimalLabel lbl, Light light)
        {
            cowModel = cow;
            henModel = hen;
            label = lbl;
            glowLight = light;
        }

        /// <summary>Hubtüren (Look-Pass). Ohne Türen läuft das Tier wie im Prototyp direkt durch.</summary>
        public void SetDoors(ChamberDoors d) => doors = d;
        public void SetExitSteam(ParticleSystem ps) => exitSteam = ps;

        GameObject contamSlime;
        ParticleSystem cleanSteam;
        Material slimeMat;

        void Start()
        {
            butcher = FindAnyObjectByType<ButcherRoom>();
            GameSettings.Changed += SyncCreepy;
            SyncCreepy();
            cowModel.gameObject.SetActive(false);
            henModel.gameObject.SetActive(false);
            label.Show(false);
            glowLight.intensity = 0f;
            glowLight.enabled = false;
            BuildContaminationFx();
        }

        void OnDestroy()
        {
            if (slimeMat != null) Destroy(slimeMat);
            GameSettings.Changed -= SyncCreepy;
        }

        /// <summary>Gruselmodus aus den Einstellungen übernehmen, auch für das Tier in der Kammer.</summary>
        void SyncCreepy() => MutationLogic.SetCreepy(stats, GameSettings.Creepy, Cfg, Rand);

        /// <summary>Grüne Schleimflecken vorn auf der Kammer-Scheibe bei Verseuchung + weißer Reinigungs-Dampf (D210).</summary>
        void BuildContaminationFx()
        {
            float r = Cfg != null ? Cfg.layout.chamber.radius : 2.1f;
            contamSlime = new GameObject("ContamSlime");
            contamSlime.transform.SetParent(transform, false);
            contamSlime.transform.localPosition = new Vector3(0f, 0f, -r - 0.03f);

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            slimeMat = new Material(shader);
            slimeMat.SetColor("_BaseColor", new Color(0.28f, 0.88f, 0.2f, 1f));
            slimeMat.SetFloat("_Smoothness", 0.92f);
            slimeMat.EnableKeyword("_EMISSION");
            slimeMat.SetColor("_EmissionColor", new Color(0.18f, 0.72f, 0.14f) * 0.75f);

            var spots = new[]
            {
                (new Vector3(-0.75f, 1.95f, 0f), new Vector3(0.55f, 0.42f, 0.03f)),
                (new Vector3(0.45f, 2.35f, 0f), new Vector3(0.68f, 0.50f, 0.03f)),
                (new Vector3(-0.15f, 1.45f, 0f), new Vector3(0.82f, 0.48f, 0.03f)),
                (new Vector3(0.85f, 1.65f, 0f), new Vector3(0.45f, 0.55f, 0.03f)),
                (new Vector3(-0.95f, 2.55f, 0f), new Vector3(0.42f, 0.36f, 0.03f)),
                (new Vector3(0.15f, 2.85f, 0f), new Vector3(0.52f, 0.34f, 0.03f)),
                (new Vector3(-0.45f, 0.95f, 0f), new Vector3(0.58f, 0.32f, 0.03f))
            };
            for (int i = 0; i < spots.Length; i++)
            {
                var blob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(blob.GetComponent<Collider>());
                blob.name = "Slime_" + i;
                blob.transform.SetParent(contamSlime.transform, false);
                blob.transform.localPosition = spots[i].Item1;
                blob.transform.localScale = spots[i].Item2;
                var mr = blob.GetComponent<MeshRenderer>();
                mr.sharedMaterial = slimeMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            contamSlime.SetActive(false);

            var steamGo = new GameObject("CleanSteam");
            steamGo.transform.SetParent(transform, false);
            steamGo.transform.localPosition = new Vector3(0f, 1.85f, -r - 0.12f);
            cleanSteam = steamGo.AddComponent<ParticleSystem>();
            cleanSteam.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = cleanSteam.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.55f);
            main.startColor = new Color(0.92f, 0.96f, 1f, 0.45f);
            main.maxParticles = 60;
            var em = cleanSteam.emission;
            em.rateOverTime = 26f;
            var sh = cleanSteam.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(2.2f, 1.9f, 0.15f);
            var rdr = steamGo.GetComponent<ParticleSystemRenderer>();
            rdr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var pShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            var pMat = new Material(pShader);
            pMat.SetColor("_BaseColor", new Color(0.95f, 0.98f, 1f, 0.4f));
            rdr.sharedMaterial = pMat;
        }

        // ---------- Ablauf ----------

        void Update()
        {
            float dt = GM.Clock.DeltaTime;
            UpdateCleaning(dt);
            UpdateBlackout(dt);
            S.currentRate = 0f;
            UpdateDoorWishes();
            UpdateButcher();
            if (dt <= 0f || State == AnimalState.Empty || model == null) return;

            var a = Cfg.animal;
            switch (State)
            {
                case AnimalState.Enter:
                    if (drop > 0f)
                    {
                        // Phase 1: Materialisierung in der Klonröhre (weiches Absenken + Aufpoppen bevor das Band startet, D188)
                        float speed = a.enterDropSpeed * Mathf.Lerp(0.55f, 1.35f, 1f - Mathf.Clamp01(drop / Mathf.Max(0.1f, a.enterDropHeight)));
                        drop = Mathf.Max(0f, drop - dt * speed);
                    }
                    else
                    {
                        // Phase 2: Sobald auf dem Band gelandet, fährt das Tier flüssig in Kammer B-12
                        x = HoldAtDoor(x, Mathf.Min(CenterX, x + dt * a.enterSpeed), LeftDoorX, doors == null || doors.LeftOpen >= 1f);
                    }
                    if (x >= CenterX && drop <= 0f) SetState(AnimalState.Ok);
                    break;
                case AnimalState.Exit:
                    if (x < ProcX)
                    {
                        x = HoldAtDoor(x, Mathf.Min(ProcX, x + dt * a.exitSpeed), RightDoorX, doors == null || doors.RightOpen >= 1f);
                    }
                    else
                    {
                        if (butcher != null)
                        {
                            if (WalkToButcher(dt)) return;
                            break;
                        }
                        float targetZ = -Cfg.layout.room.frontWallZ - 0.4f;
                        exitZ = Mathf.Min(targetZ, exitZ + dt * a.exitSpeed);
                        if (exitZ >= targetZ - 0.5f)
                        {
                            pop = Mathf.Max(0f, pop - dt * a.popOutSpeed);
                            if (pop <= 0.03f) { FinishProcessing(); return; }
                        }
                    }
                    break;
                case AnimalState.Destroy:
                    destroyTimer -= dt;
                    sink += dt * a.sinkSpeed;
                    if (destroyTimer <= 0f) { Empty(); return; }
                    break;
                case AnimalState.Flying:
                    stats.floatHeight += a.flyRiseSpeed * dt;
                    x += a.flyDriftSpeed * dt;
                    if (stats.floatHeight > a.flyGoneHeight) { Empty(); return; }
                    break;
                default:
                    UpdateLiving(dt);
                    if (State == AnimalState.Empty) return;
                    break;
            }
            if (State != AnimalState.Exit) pop = Mathf.Min(1f, pop + dt * a.popInSpeed);
            UpdateVisuals(dt);
        }

        // ---------- Hubtüren ----------

        float DoorX => Cfg.layout.chamber.radius + Cfg.chamberDoors.radialOffset;
        float LeftDoorX => CenterX - DoorX;
        float RightDoorX => CenterX + DoorX;
        float SizeK => model != null ? model.transform.localScale.x / (stats.kind == AnimalKind.Cow ? 1f : Cfg.animalVisuals.henScale) : 1f;
        float WaitGap => (stats.kind == AnimalKind.Cow ? Cfg.chamberDoors.waitGapCow : Cfg.chamberDoors.waitGapHen) * SizeK;
        float ClearGap => (stats.kind == AnimalKind.Cow ? Cfg.chamberDoors.clearGapCow : Cfg.chamberDoors.clearGapHen) * SizeK;

        /// <summary>Links auf zum Einlass, rechts auf zum Auslass; zu, sobald das Tier ganz hindurch ist.</summary>
        void UpdateDoorWishes()
        {
            if (doors == null) return;
            doors.WantLeft = State == AnimalState.Enter && x < LeftDoorX + ClearGap;
            doors.WantRight = State == AnimalState.Exit && x < RightDoorX + ClearGap;
        }

        /// <summary>Vor einer noch nicht ganz offenen Tür bleibt das Tier stehen; wer schon hindurch ist, läuft weiter.</summary>
        float HoldAtDoor(float from, float to, float doorX, bool open)
        {
            if (open || from > doorX) return to;
            float stop = doorX - WaitGap;
            return from >= stop ? from : Mathf.Min(to, stop);
        }

        /// <summary>Durch die Glastür zum Schlächter (D256); wahr, sobald der Schlag sitzt und das Tier verbucht ist.</summary>
        bool WalkToButcher(float dt)
        {
            var b = Cfg.butcher;
            float wall = -Cfg.layout.room.frontWallZ;
            float next = Mathf.Min(wall + b.standDepth, exitZ + dt * Cfg.animal.exitSpeed);
            // Vor der geschlossenen Scheibe warten
            if (butcher.DoorOpen < 1f && exitZ <= wall - b.doorWaitGap) next = Mathf.Min(next, wall - b.doorWaitGap);
            exitZ = next;
            if (!striking && exitZ > wall - b.doorWaitGap) butcher.Raise();
            if (exitZ < wall + b.standDepth - 0.01f || butcher.DoorOpen > 0f) return false;
            if (!striking)
            {
                striking = true;
                butcher.Strike();
            }
            if (!butcher.TakeHit()) return false;
            FinishProcessing();
            butcher.Delivered();
            return true;
        }

        /// <summary>Glastür auf, solange das Tier noch nicht ganz hindurch ist; bricht der Vorgang ab, Axt herunter.</summary>
        void UpdateButcher()
        {
            if (butcher == null) return;
            bool exit = State == AnimalState.Exit;
            butcher.WantDoor = exit && x > RightDoorX && exitZ < -Cfg.layout.room.frontWallZ + Cfg.butcher.doorClearGap;
            if (!exit) butcher.Cancel();
        }

        void UpdateLiving(float dt)
        {
            riskEvents.Clear();
            RiskLogic.Step(stats, State, S, Cfg, dt, Rand, riskEvents);
            foreach (var e in riskEvents)
            {
                HandleRisk(e);
                if (State == AnimalState.Flying || State == AnimalState.Empty) return;
            }

            if (State == AnimalState.Unstable)
            {
                stats.unstableTimer -= dt;
                stats.currentRate = 0f;
                if (stats.unstableTimer <= 0f) Explode();
                return;
            }

            stats.boost = S.mealBoost;
            float rate = stats.Rate(S.blackoutTimer > 0f, Cfg);
            stats.currentRate = rate;
            stats.maxRate = Mathf.Max(stats.maxRate, rate);
            S.currentRate = rate;
            Production.Deliver(S, Cfg, stats.Produces(Cfg), rate * dt, stats.Quality(Cfg));

            // Eier zählen (Münzhuhn: Stalinmünzen pro Ei)
            if (stats.kind == AnimalKind.Hen && stats.Produces(Cfg) != Cfg.animals.cow.produces[0])
            {
                stats.eggTimer -= dt * rate;
                if (stats.eggTimer <= 0f)
                {
                    stats.eggTimer = Cfg.animal.eggInterval;
                    EventBus.RaiseStation(EggLaidEvent);
                    if (stats.fun != null && stats.fun.coinsPerEgg > 0f)
                    {
                        S.AddMoney(stats.fun.coinsPerEgg);
                        EventBus.RaiseStation("coinEgg");
                    }
                }
            }
        }

        /// <summary>Risiko-Ereignis in Meldung und Zustand übersetzen, dann an Effekte weitergeben.</summary>
        void HandleRisk(RiskEvent e)
        {
            switch (e)
            {
                case RiskEvent.WarnHeat: GM.Toast("ui.toasts.warnHeat", ToastKind.Warn); break;
                case RiskEvent.WarnAcid: GM.Toast("ui.toasts.warnAcid", ToastKind.Warn); break;
                case RiskEvent.WarnFloat: GM.Toast("ui.toasts.warnFloat", ToastKind.Warn); break;
                case RiskEvent.WarnStab: GM.Toast("ui.toasts.warnStab", ToastKind.Warn); break;
                case RiskEvent.AcidMilk: GM.Toast("ui.toasts.acidMilk", ToastKind.Bad); break;
                case RiskEvent.BeltBroken: GM.Toast("ui.toasts.beltBroken", ToastKind.Bad); break;
                case RiskEvent.CableTorn: GM.Toast("ui.toasts.cableTorn", ToastKind.Bad); break;
                case RiskEvent.FlyAway: FlyAway(); break;
                case RiskEvent.Unstable:
                    SetState(AnimalState.Unstable);
                    GM.Toast("ui.toasts.unstable", ToastKind.Bad);
                    break;
            }
            EventBus.RaiseRisk(e);
        }

        /// <summary>Stromausfall läuft ab (GDD 5.2: 12 s).</summary>
        void UpdateBlackout(float dt)
        {
            if (S.blackoutTimer <= 0f) return;
            S.blackoutTimer -= dt;
            if (S.blackoutTimer > 0f) return;
            S.blackoutTimer = 0f;
            GM.Toast("ui.toasts.powerBack", ToastKind.Good);
            EventBus.RaiseRisk(RiskEvent.PowerBack);
        }

        static float RandomValue() => Random.value;

        void UpdateCleaning(float dt)
        {
            if (contamSlime != null)
            {
                bool show = S.contaminated;
                if (contamSlime.activeSelf != show) contamSlime.SetActive(show);
                if (show)
                {
                    float frac = S.cleanTimer > 0f ? Mathf.Clamp01(S.cleanTimer / Mathf.Max(0.1f, Cfg.pult.cleanSec)) : 1f;
                    contamSlime.transform.localScale = Vector3.one * (0.25f + 0.75f * frac);
                }
            }
            if (cleanSteam != null)
            {
                bool steaming = S.contaminated && S.cleanTimer > 0f;
                if (steaming && !cleanSteam.isPlaying) cleanSteam.Play();
                else if (!steaming && cleanSteam.isPlaying) cleanSteam.Stop();
            }

            if (S.cleanTimer <= 0f) return;
            S.cleanTimer -= dt;
            if (S.cleanTimer > 0f) return;
            S.cleanTimer = 0f;
            S.contaminated = false;
            GM.Toast("ui.toasts.cleaned", ToastKind.Good);
        }

        void UpdateVisuals(float dt)
        {
            var a = Cfg.animal;
            var v = Cfg.animalVisuals;
            float t = GM.Clock.Time;
            bool walk = State == AnimalState.Enter || State == AnimalState.Exit;
            model.Salute = AudioService.Instance != null && AudioService.Instance.DirectorTalking;
            model.AllowAct = State == AnimalState.Ok && pop >= 1f && spinVel <= 1f && stats.floatHeight < 0.05f;
            model.Apply(stats, State, walk, pop, dt, t, Cfg);
            if (model.TakeActCue() is string cue) AudioService.Instance?.PlayAt(cue, transform.position + Vector3.up * 1.4f, 1f, Cfg.mutations.actVolume, 0f, false, 0.8f, 3.5f, 24f);

            float bob = stats.floatHeight > v.floatBobFrom ? v.floatBobAmp * Mathf.Sin(t * v.floatBobFreq) : 0f;
            float y = a.standY + stats.floatHeight + bob + (State == AnimalState.Enter ? drop : 0f) - (State == AnimalState.Destroy ? sink : 0f);
            model.transform.localPosition = new Vector3(x - CenterX, y, exitZ) + model.ActOffset;
            // Auf dem letzten Bandstück dreht sich das Tier mit; es behält seine Größe
            bool spur = State == AnimalState.Exit && butcher != null && exitZ > 0.1f;
            float yawGoal = spur && exitZ < -Cfg.layout.room.frontWallZ + Cfg.butcher.turnDepth ? -90f : 0f;
            exitYaw = spur ? Mathf.MoveTowards(exitYaw, yawGoal, dt * 260f) : 0f;

            // Alberner Zentrifugen-Kreisel: Tier dreht sich nach zentrifugiertem Serum wie verrückt um sich selbst (D195)
            if (spinVel > 1f)
            {
                if (spinHold > 0f) spinHold -= dt;
                else spinVel = Mathf.Max(0f, spinVel - dt * 185f);
                spinAngle = (spinAngle + spinVel * dt) % 360f;
                float tilt = Mathf.Clamp(spinVel / 55f, 0f, 12f);
                float rad = spinAngle * Mathf.Deg2Rad * 2f;
                model.transform.localRotation = Quaternion.Euler(Mathf.Sin(rad) * tilt * 0.65f, spinAngle, Mathf.Cos(rad) * tilt);
            }
            else if (spur) model.transform.localRotation = Quaternion.Euler(0f, exitYaw, 0f);
            else if (!model.Acting && model.transform.localRotation != Quaternion.identity)
            {
                model.transform.localRotation = Quaternion.Slerp(model.transform.localRotation, Quaternion.identity, Mathf.Min(1f, dt * 8f));
            }

            glowLight.color = model.GlowColor;
            glowLight.intensity = model.Glow * v.lightFactor * model.Pulse * model.GlowBoost;
            glowLight.enabled = glowLight.intensity > 0.01f;
            glowLight.transform.localPosition = new Vector3(x - CenterX, y + v.lightOffsetY, v.lightOffsetZ + exitZ);

            UpdateLabel(y);
        }

        void UpdateLabel(float y)
        {
            var a = Cfg.animal;
            var t = GM.Texts;
            bool visible = exitZ < 0.5f && State != AnimalState.Destroy && State != AnimalState.Flying && !(S.chamberCovered && Mathf.Abs(x - CenterX) < Cfg.layout.chamber.radius);
            label.Show(visible);
            if (!visible) return;

            float grow = model.transform.localScale.y / (stats.kind == AnimalKind.Cow ? 1f : Cfg.animalVisuals.henScale);
            label.transform.localPosition = new Vector3(x - CenterX, y + (stats.kind == AnimalKind.Cow ? a.labelHeightCow : a.labelHeightHen) * grow, 0f);

            bool unstable = State == AnimalState.Unstable;
            int stab = Formula.RoundHalfUp(stats.stability);
            int sec = Mathf.CeilToInt(stats.unstableTimer);
            int hash = System.HashCode.Combine(System.HashCode.Combine((int)stats.kind, stats.dose.A, stats.dose.B, stats.dose.C, stats.ultimate, stats.fun),
                stats.stamped, (int)State, (int)stats.crisis, stab, unstable ? sec : 0);
            if (labelBuilt && hash == labelHash) return;
            labelBuilt = true;
            labelHash = hash;
            string key = hash.ToString();

            string top;
            Color topColor = Color.white;
            Color? frame = null;
            if (stats.IsUltimate)
            {
                top = stats.ultimate.displayName;
                topColor = stats.ultimate.Color;
                frame = topColor;
            }
            else if (stats.fun != null)
            {
                top = stats.fun.displayName;
                ColorUtility.TryParseHtmlString(Cfg.animalVisuals.funLabelColor, out topColor);
            }
            else top = DoseLine(stats.dose);

            string status = unstable ? t.Format("ui.animalLabel.unstable", ("sec", sec))
                : stats.crisis == CrisisKind.Overheat ? t.Get("ui.animalLabel.overheated")
                : stats.crisis == CrisisKind.Acid ? t.Get("ui.animalLabel.acid")
                : stats.crisis == CrisisKind.Escape ? t.Get("ui.animalLabel.escape")
                : t.Format("ui.animalLabel.stability", ("n", stab));
            label.Set(key, top, topColor, status, unstable || stats.crisis != CrisisKind.None, frame, stats.stamped, t.Get("ui.animalLabel.stamp"));
        }

        string DoseLine(Dose d)
        {
            var t = GM.Texts;
            var parts = new string[3];
            for (int i = 0; i < 3; i++)
            {
                var sub = Cfg.substances[i];
                parts[i] = t.Format("ui.animalLabel.dose", ("color", sub.color.TrimStart('#')), ("id", sub.id), ("n", d[i]));
            }
            return string.Join("  ", parts);
        }

        // ---------- Aktionen am Pult ----------

        public Feedback Clone(AnimalKind kind)
        {
            if (State != AnimalState.Empty) return Feedback.Error("ui.errors.chamberBusy");
            if (kind == AnimalKind.Hen && !LevelLogic.HenOn(S, Cfg)) return Feedback.Error("ui.errors.levelNoHen");
            if (S.beltBroken) return Feedback.Error("ui.errors.beltBrokenRepair");
            if (S.contaminated) return Feedback.Error("ui.errors.contaminated");
            if (S.blackoutTimer > 0f) return Feedback.Error("ui.errors.blackoutClone");
            // Klonen kostet (auf Wunsch, eigener Wert prices.cloneCow/cloneHen)
            float cost = OrderLogic.CloneCost(Cfg, kind);
            if (!S.TrySpend(cost)) return Feedback.Error("ui.errors.noMoneyClone", ("money", Mathf.RoundToInt(cost)));

            stats.Reset(Cfg.animal.eggInterval);
            labelBuilt = false;
            stats.kind = kind;
            model = kind == AnimalKind.Cow ? cowModel : henModel;
            cowModel.gameObject.SetActive(kind == AnimalKind.Cow);
            henModel.gameObject.SetActive(kind == AnimalKind.Hen);
            model.ResetLook();
            x = CloneX;
            exitZ = 0f;
            spinVel = 0f;
            spinAngle = 0f;
            spinHold = 0f;
            model.transform.localRotation = Quaternion.identity;
            pop = 0f;
            drop = Cfg.animal.enterDropHeight;
            sink = 0f;
            S.experiments++;
            ExperimentNo = S.experiments;
            SetState(AnimalState.Enter);
            EventBus.RaiseLeverPulled(1);
            GM.Toast("ui.toasts.cloned", ToastKind.Good,
                ("kind", GM.Texts.Get(kind == AnimalKind.Cow ? "ui.common.kindCow" : "ui.common.kindHen")),
                ("id", GM.Texts.Format("ui.common.animalId", ("n", ExperimentNo.ToString("00")))));
            UpdateVisuals(0f);
            return Feedback.Ok;
        }

        /// <summary>Am Pult eingesetzten Serum-Tank versprühen (D172).</summary>
        public Feedback SprayPultTank()
        {
            if (S.pultTank == null) return Feedback.Error("ui.errors.noSerum");
            var check = CanSprayNow();
            if (!check.IsOk) return check;
            var serum = S.pultTank;
            S.pultTank = null;
            return ApplySprayedSerum(serum, false);
        }

        /// <summary>Serum aus dem Regal/Inventar sprühen; auto = Auto-Sprüher.</summary>
        public Feedback Spray(int serumIndex, bool auto = false)
        {
            if (serumIndex < 0 || serumIndex >= S.serums.Count) return Feedback.Error("ui.errors.noSerum");
            var check = CanSprayNow();
            if (!check.IsOk) return check;

            var serum = S.serums[serumIndex];
            S.serums.RemoveAt(serumIndex);
            S.selectedSerum = Mathf.Min(S.selectedSerum, Mathf.Max(0, S.serums.Count - 1));
            return ApplySprayedSerum(serum, auto);
        }

        Feedback CanSprayNow()
        {
            if (State != AnimalState.Ok) return Feedback.Error("ui.errors.noAnimalReady");
            if (doors != null && !doors.BothClosed) return Feedback.Error("ui.errors.doorsMoving");
            if (S.chamberCovered) return Feedback.Error("ui.errors.covered");
            if (S.blackoutTimer > 0f) return Feedback.Error("ui.errors.blackoutSpray");
            if (IsUltimate) return Feedback.Error("ui.errors.alreadyUltimate");
            return Feedback.Ok;
        }

        Feedback ApplySprayedSerum(Serum serum, bool auto)
        {
            S.lastSprayed = serum;
            EventBus.RaiseLeverPulled(0);
            EventBus.RaiseSerumSprayed(SerumTexts.Color(serum, Cfg));

            // Zentrifugiertes oder Ultimativ-Serum: Tier dreht sich wie ein Kreisel um den eigenen Mittelpunkt (D195)
            if (serum.IsConcentrated || serum.stage == SerumStage.Centrifuged || serum.IsUltimate)
            {
                float speed = serum.IsUltimate
                    ? 1080f
                    : 380f + serum.conc * 540f + Mathf.Min(10, serum.dose.Total) * 32f;
                spinVel = Mathf.Max(spinVel, speed) + (spinVel > 10f ? 150f : 0f);
                spinHold = serum.IsUltimate ? 6.0f : 4.2f;
            }

            if (serum.IsUltimate)
            {
                var u = Cfg.UltimateById(serum.ultimateId);
                var kind = stats.kind;
                stats.Reset(Cfg.animal.eggInterval);
            labelBuilt = false;
                stats.kind = kind;
                stats.ultimate = u;
                stats.dose = u.Recipe;
                if (S.discoveredRecipes.Add(SerumTexts.RecipeKey(serum))) S.logbookNew.Add(SerumTexts.RecipeKey(serum));
                GM.Toast("ui.toasts.ultimate", ToastKind.Good, ("name", u.displayName));
                bool first = !S.ultimateSeen;
                S.ultimateSeen = true;
                if (S.quota != null) S.quota.ultDone = true;
                if (first && InspectionLogic.ScheduleBoss(S, Cfg)) GM.Toast("ui.toasts.bossIncoming", ToastKind.Bad);
                EventBus.RaiseUltimateSprayed(u, first);
            }
            else
            {
                stats.dose += serum.dose;
                if (serum.IsConcentrated) stats.conc = Mathf.Max(stats.conc, serum.conc);
                if (serum.frozen) stats.stabBonus += Cfg.formulas.frozenStabBonus;

                var fun = Cfg.FunRecipeFor(stats.kind, stats.dose);
                var before = stats.fun;
                stats.fun = fun;
                if (fun != null && fun != before)
                {
                    bool firstFun = S.foundFunRecipes.Add(fun.id);
                    GM.Toast("ui.toasts.curiosity", ToastKind.Good, ("name", fun.displayName), ("pro", fun.pros.Length > 0 ? fun.pros[0] : ""));
                    if (firstFun)
                    {
                        S.logbookNew.Add(LogbookLogic.FunKey(fun.id));
                        var director = FindAnyObjectByType<Director>();
                        if (director != null) director.SayAny("director.fun");
                        S.newsFacts.Add("newsFacts." + fun.id);
                    }
                }

                string key = serum.dose.Key;
                bool first = S.discoveredRecipes.Add(key);
                if (first) S.logbookNew.Add(key);
                float stab = Formula.Stability(stats.dose, Cfg);
                var a = Cfg.animal;
                var kindToast = stab < a.sprayToastBad ? ToastKind.Bad : stab < a.sprayToastWarn ? ToastKind.Warn : ToastKind.Good;
                GM.Toast(auto ? (first ? "ui.toasts.sprayAutoNew" : "ui.toasts.sprayAuto") : first ? "ui.toasts.sprayGasNew" : "ui.toasts.sprayGas", kindToast,
                    ("name", Formula.ComboName(serum.dose, Cfg, GM.Texts)), ("stab", Formula.RoundHalfUp(stab)));

                // Sichtbare Folgen: neue Stufen dazu, vorhandene Teile wachsen weiter
                var fresh = MutationLogic.Apply(stats, serum.dose, Cfg, () => Random.value, out var grown);
                var found = AlbumLogic.Add(S, Cfg, fresh, out float bonus);
                if (found.Count > 0)
                    GM.Toast(bonus > 0f ? "ui.toasts.albumNew" : "ui.toasts.albumNewFree", ToastKind.Good, ("n", AlbumLogic.Found(S, Cfg, stats.creepy)),
                        ("max", AlbumLogic.Items(Cfg, stats.creepy).Length), ("list", MutationNames(found)), ("sum", GM.Texts.Format("ui.common.money", ("n", bonus))));
                else if (fresh.Count > 0) GM.Toast("ui.toasts.mutation", ToastKind.Info, ("list", MutationNames(fresh)));
                var sayable = fresh.FindAll(id => GM.Texts.Has("director.mutations." + id));
                if (sayable.Count > 0 && FindAnyObjectByType<Director>() is Director boss) boss.SayAny("director.mutations." + sayable[Random.Range(0, sayable.Count)]);
                if (grown.Count > 0 && fresh.Count == 0) GM.Toast("ui.toasts.mutationGrow", ToastKind.Info, ("list", MutationNames(grown)));
            }
            S.totalDoses += serum.dose.Total;
            EventBus.RaiseSerumRackChanged();
            return Feedback.Ok;
        }

        /// <summary>Die auffälligsten Veränderungen als Aufzählung (Überraschung und hohe Stufen stehen vorn).</summary>
        string MutationNames(List<string> ids)
        {
            int n = Mathf.Min(ids.Count, Cfg.mutations.toastNames);
            string list = string.Join(", ", ids.GetRange(0, n).ConvertAll(id => GM.Texts.Get("mutations." + id)));
            return n < ids.Count ? GM.Texts.Get("ui.toasts.mutationMore").Replace("{list}", list) : list;
        }

        public Feedback SendToProcessing()
        {
            if (!HasLivingAnimal) return Feedback.Error("ui.errors.noProcAnimal");
            if (S.beltBroken) return Feedback.Error("ui.errors.beltBroken");
            if (S.blackoutTimer > 0f) return Feedback.Error("ui.errors.blackoutBelt");
            stats.brave = State == AnimalState.Unstable || stats.minStability < Cfg.processing.braveMinStab;
            if (stats.brave) GM.Toast("ui.toasts.braveStart", ToastKind.Warn);
            striking = false;
            SetState(AnimalState.Exit);
            EventBus.RaiseLeverPulled(2);
            return Feedback.Ok;
        }

        void FinishProcessing()
        {
            var p = Cfg.processing;
            // Mut-Bonus (GDD 5.6): instabil oder fast instabil gewesen → Explosion möglich, sonst Bonus
            if (stats.brave && Random.value < p.braveExplodeChance)
            {
                S.explosions++;
                S.AddAnger(Cfg.anger.explode, Cfg);
                GM.Toast("ui.toasts.procExploded", ToastKind.Bad);
                S.newsFacts.Add("newsFacts.procExplosion");
                EventBus.RaiseRisk(RiskEvent.ProcessingExplosion);
                BreakStreak();
                Empty();
                return;
            }
            stats.boost = S.mealBoost;
            float meat = stats.Meat(Cfg);
            float quality = stats.Quality(Cfg);
            Production.Deliver(S, Cfg, 'f', meat, quality);
            if (exitSteam != null && butcher == null) exitSteam.Emit(24);
            AudioService.Instance?.Play("steam", 1.05f, 0.65f);
            AudioService.Instance?.Play("ding", 0.95f, 0.45f);
            GM.Toast("ui.toasts.processed", ToastKind.Good, ("n", meat.ToString("0.0", German)));
            int place = FameLogic.Add(S, Cfg, stats, l => l[Random.Range(0, l.Count)], GM.Texts.GetList(stats.kind == AnimalKind.Cow ? "ui.fame.cowNames" : "ui.fame.henNames"));
            if (place > 0) GM.Toast("ui.toasts.fameNew", ToastKind.Good, ("name", S.fame[place - 1].name), ("n", place));
            // Lohn-Serie (D223): zählt ab dem nächsten Verkauf
            if (StreakLogic.Add(S, Cfg) && !S.levelMode && !S.creativeMode)
                GM.Toast("ui.toasts.streakUp", ToastKind.Good, ("n", S.cleanStreak), ("p", StreakLogic.BonusPercent(S, Cfg)));
            Records.Report(RecordLogic.Rate, stats.maxRate);
            Records.Report(RecordLogic.Meat, meat);
            if (stats.brave)
            {
                S.AddMoney(p.braveBonus);
                GM.Toast("ui.toasts.braveBonus", ToastKind.Good, ("money", GM.Texts.Format("ui.common.money", ("n", p.braveBonus))));
            }
            if (stats.ultimate != null && stats.ultimate.id == UltimateIds.Koloss && Random.value < p.kolossBeltBreakChance)
            {
                S.beltBroken = true;
                GM.Toast("ui.toasts.kolossBelt", ToastKind.Bad);
                EventBus.RaiseRisk(RiskEvent.BeltBroken);
            }
            Empty();
        }

        /// <summary>Zwischenfall: Lohn-Serie endet (D223), Meldung nur, wenn eine Lohnstufe verloren geht.</summary>
        void BreakStreak()
        {
            if (StreakLogic.Break(S, Cfg) && !S.levelMode && !S.creativeMode) GM.Toast("ui.toasts.streakLost", ToastKind.Bad);
        }

        public Feedback NotStop()
        {
            if (!HasLivingAnimal) return Feedback.Error("ui.errors.noAnimal");
            destroyTimer = Cfg.animal.destroySec;
            sink = 0f;
            SetState(AnimalState.Destroy);
            GM.Toast("ui.toasts.notStop", ToastKind.Warn);
            BreakStreak();
            EventBus.RaiseStation("destroy");
            return Feedback.Ok;
        }

        /// <summary>Spawnt für den Tutorial-Notfallschritt eine zitternde, instabile Demo-Kuh direkt in Kammer B-12 (D215).</summary>
        public void SpawnTutorialUnstableCow()
        {
            stats.Reset(Cfg.animal.eggInterval);
            labelBuilt = false;
            stats.kind = AnimalKind.Cow;
            stats.dose = new Dose(3, 3, 0);
            stats.stability = 0f;
            stats.unstableTimer = 999f;
            model = cowModel;
            cowModel.gameObject.SetActive(true);
            henModel.gameObject.SetActive(false);
            model.ResetLook();
            x = CenterX;
            exitZ = 0f;
            spinVel = 0f;
            spinAngle = 0f;
            spinHold = 0f;
            model.transform.localRotation = Quaternion.identity;
            pop = 1f;
            drop = 0f;
            sink = 0f;
            SetState(AnimalState.Unstable);
            UpdateVisuals(0f);
        }

        public Feedback AntidoteToAnimal()
        {
            if (!HasLivingAnimal) return Feedback.Error("ui.errors.noAnimal");
            if (S.antidote <= 0) return Feedback.Error("ui.errors.noAntidote");
            S.antidote--;
            S.NotifyInventoryChanged();
            var kind = stats.kind;
            stats.Reset(Cfg.animal.eggInterval);
            labelBuilt = false;
            stats.kind = kind;
            SetState(AnimalState.Ok);
            GM.Toast("ui.toasts.antidoteAnimal", ToastKind.Good);
            return Feedback.Ok;
        }

        public Feedback Leash()
        {
            if (HasLivingAnimal && stats.floatHeight > Cfg.pult.leashMinFloat)
            {
                stats.floatHeight = Cfg.risks.leashTo;
                GM.Toast("ui.toasts.leashed", ToastKind.Good);
            }
            return Feedback.Ok;
        }

        public Feedback Clean()
        {
            if (S.contaminated && S.cleanTimer <= 0f)
            {
                S.cleanTimer = Cfg.pult.cleanSec;
                GM.Toast("ui.toasts.cleaning", ToastKind.Info);
            }
            return Feedback.Ok;
        }

        /// <summary>
        /// Explosion (GDD 5.4): Kammer verseucht, Laken zerfetzt, Parteikontrolle und Wut steigen.
        /// Effekte, Flecken, Kamerawackeln und die Infektion des Spielers hängen an EventBus.Explosion.
        /// </summary>
        public void Explode()
        {
            S.explosions++;
            S.contaminated = true;
            S.AddAuthority(Cfg.authority.explodeAdd, Cfg);
            S.AddAnger(Cfg.anger.explode, Cfg);
            if (S.chamberCovered)
            {
                S.chamberCovered = false;
                EventBus.RaiseClothChanged(false);
                GM.Toast("ui.toasts.clothTorn", ToastKind.Bad);
            }
            GM.Toast("ui.toasts.explosion", ToastKind.Bad);
            BreakStreak();
            S.newsFacts.Add("newsFacts.explosion");
            EventBus.RaiseRisk(RiskEvent.Explosion);
            EventBus.RaiseExplosion();
            Empty();
        }

        /// <summary>Tier schwebt davon (GDD 5.2), ausgelöst vom Risiko-System.</summary>
        public void FlyAway()
        {
            S.AddMoney(-Cfg.risks.escapeCost);
            S.newsFacts.Add("newsFacts.flyAway");
            GM.Toast("ui.toasts.flyAway", ToastKind.Bad, ("money", GM.Texts.Format("ui.common.money", ("n", Cfg.risks.escapeCost))));
            SetState(AnimalState.Flying);
        }

        /// <summary>Neues Spiel: Kammer sofort leeren.</summary>
        public void Clear() => Empty();

        void Empty()
        {
            SetState(AnimalState.Empty);
            stats.Reset(Cfg.animal.eggInterval);
            labelBuilt = false;
            cowModel.gameObject.SetActive(false);
            henModel.gameObject.SetActive(false);
            model = null;
            label.Show(false);
            glowLight.intensity = 0f;
            glowLight.enabled = false;
        }

        void SetState(AnimalState s)
        {
            if (State == s) return;
            State = s;
            EventBus.RaiseAnimalStateChanged(s);
        }

        // ---------- Statuslampen (Prototyp statusState) ----------

        public LampState GasLamp => S.blackoutTimer > 0f ? LampState.Bad : S.contaminated ? LampState.Warn : LampState.Ok;
        public LampState TempLamp => Heat > Cfg.risks.heatCrisis ? LampState.Bad : Heat > Cfg.pult.statusTempWarn ? LampState.Warn : LampState.Ok;
        public LampState BeltLamp => S.beltBroken ? LampState.Bad : LampState.Ok;
        public LampState VitalLamp =>
            !HasLivingAnimal ? LampState.Off
            : State == AnimalState.Unstable || Stability < Cfg.pult.statusVitBad ? LampState.Bad
            : Stability < Cfg.risks.activeBelowStab || InCrisis ? LampState.Warn
            : LampState.Ok;

        float CenterX => Cfg.layout.chamber.x;
        float CloneX => Cfg.layout.Station("clone").x;
        float ProcX => Cfg.layout.Station("processing").x;
    }
}
