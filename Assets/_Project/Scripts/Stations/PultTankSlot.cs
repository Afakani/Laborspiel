using TMPro;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Physischer, animierter Serum-Tank-Steckplatz links auf dem Pult (D172/D186):
    /// Mit F setzt man den aktuell gewählten Tank aus der 6-Slot-Inventarleiste ein oder entnimmt ihn wieder.
    /// Animiert das Einfüllen/Ablassen der Flüssigkeit, die Pneumatik-Klemme oben, den LED-Ring am Sockel
    /// und das Live-CRT-Display des danebenstehenden Spray-PCs.
    /// </summary>
    public class PultTankSlot : Interactable
    {
        public const float SlotLocalX = -1.10f;

        [SerializeField] Renderer liquidRenderer;
        [SerializeField] Transform liquidPivot;
        [SerializeField] Transform tankCap;
        [SerializeField] Renderer statusRing;
        [SerializeField] TextMeshPro pcScreen;
        [SerializeField] Renderer pcLed;
        [SerializeField] Transform pcKeyboard;

        Serum lastVisual;
        Material liquidMat, ringMat, ledMat, ghostMat, pulseMat;
        Renderer ghostRenderer, pulseRenderer;
        Transform pulseTf;
        float pulseStartZ = 0.36f, pulseLen = 2.2f, pipePulseT = -1f;
        float fillLevel;
        float clampPos = 1f; // 0 = unten eingerastet, 1 = oben offen
        float sprayFlash;
        float kbPress;
        Color activeColor = new Color(0.88f, 0.61f, 0.13f);
        string lastScreenText;

        public override string Key => "pult.tankSlot";
        public override InteractAction Action => InteractAction.Use;
        public override Vector3 FocusWorldPos => transform.TransformPoint(new Vector3(SlotLocalX, 1.25f, 0.08f));

        public void SetupVisuals(Renderer liquid, Transform liqPivot, Transform cap, Renderer ring,
            TextMeshPro screen, Renderer led, Transform keyboard)
        {
            liquidRenderer = liquid;
            liquidPivot = liqPivot;
            tankCap = cap;
            statusRing = ring;
            pcScreen = screen;
            pcLed = led;
            pcKeyboard = keyboard;
        }

        void Start()
        {
            var gTf = transform.Find("Visual/Console/Tanks/TankSlot/GhostTank");
            if (gTf != null) ghostRenderer = gTf.GetComponent<Renderer>();
            pulseTf = transform.Find("Visual/Console/Tanks/PipePulse");
            if (pulseTf != null)
            {
                pulseRenderer = pulseTf.GetComponent<Renderer>();
                pulseStartZ = pulseTf.localPosition.z;
                var cond = transform.Find("Visual/Console/Tanks/FloorConduit");
                if (cond != null) pulseLen = Mathf.Max(0.8f, cond.localScale.z);
            }
            SyncVisual(true);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            EventBus.SerumRackChanged += OnChanged;
            EventBus.SerumSprayed += OnSprayed;
        }

        protected override void OnDisable()
        {
            EventBus.SerumRackChanged -= OnChanged;
            EventBus.SerumSprayed -= OnSprayed;
            base.OnDisable();
        }

        void OnChanged() => SyncVisual(false);

        void OnSprayed(Color c)
        {
            sprayFlash = 0.75f;
            kbPress = 0.25f;
            activeColor = c;
            pipePulseT = 0f;
        }

        void LateUpdate()
        {
            var gm = GM;
            if (gm == null || gm.State == null) return;
            if (!ReferenceEquals(gm.State.pultTank, lastVisual))
                SyncVisual(false);

            float dt = Time.deltaTime;
            bool loaded = gm.State.pultTank != null;
            if (sprayFlash > 0f) sprayFlash = Mathf.Max(0f, sprayFlash - dt);
            if (kbPress > 0f) kbPress = Mathf.Max(0f, kbPress - dt);

            // Ghost-Tank-Silhouette: pulsiert im leeren Steckplatz in Farbe des Tanks im Inventar (D210)
            if (ghostRenderer != null)
            {
                var invTank = !loaded ? (PultTankLogic.SelectedSerum(gm.State) ?? (gm.State.serums.Count > 0 ? gm.State.serums[0] : null)) : null;
                bool showGhost = invTank != null;
                if (ghostRenderer.enabled != showGhost) ghostRenderer.enabled = showGhost;
                if (showGhost)
                {
                    var gc = SerumTexts.Color(invTank, gm.Config);
                    float a = 0.16f + 0.14f * (0.5f + 0.5f * Mathf.Sin(Time.time * 4.5f));
                    if (ghostMat == null) { ghostMat = new Material(ghostRenderer.sharedMaterial); ghostRenderer.sharedMaterial = ghostMat; }
                    if (ghostMat.HasProperty("_BaseColor")) ghostMat.SetColor("_BaseColor", new Color(gc.r, gc.g, gc.b, a));
                    if (ghostMat.HasProperty("_EmissionColor")) ghostMat.SetColor("_EmissionColor", gc * (0.55f + 0.35f * Mathf.Sin(Time.time * 4.5f)));
                }
            }

            // Leuchtender Farbimpuls durch das Bodenrohr vom Pult direkt in Kammer B-12 (D210)
            if (pulseRenderer != null && pulseTf != null)
            {
                if (pipePulseT >= 0f)
                {
                    pipePulseT += dt / 0.65f;
                    if (pipePulseT >= 1f)
                    {
                        pipePulseT = -1f;
                        pulseRenderer.enabled = false;
                    }
                    else
                    {
                        if (!pulseRenderer.enabled) pulseRenderer.enabled = true;
                        var p = pulseTf.localPosition;
                        p.z = pulseStartZ + pulseLen * pipePulseT;
                        pulseTf.localPosition = p;
                        ApplyEmissive(pulseRenderer, ref pulseMat, activeColor, 2.8f);
                    }
                }
                else if (pulseRenderer.enabled) pulseRenderer.enabled = false;
            }

            // Flüssigkeit fährt beim Einsetzen weich hoch, pulsiert leicht, und läuft beim Sprühen schnell ab
            float targetFill = loaded ? 1f : 0f;
            float fillSpeed = loaded ? 4.8f : 7.5f;
            fillLevel = Mathf.MoveTowards(fillLevel, targetFill, dt * fillSpeed);
            if (liquidRenderer != null)
                liquidRenderer.enabled = fillLevel > 0.01f;
            if (liquidPivot != null)
            {
                float bob = loaded && fillLevel > 0.95f ? Mathf.Sin(Time.time * 4.5f) * 0.025f : 0f;
                liquidPivot.localScale = new Vector3(1f, Mathf.Max(0.001f, fillLevel + bob), 1f);
            }

            // Pneumatik-Klemme fährt beim Einsetzen runter (0f) und hebt beim Entnehmen/Sprühen wieder hoch (0.22f)
            float targetClamp = loaded ? 0f : 1f;
            clampPos = Mathf.MoveTowards(clampPos, targetClamp, dt * 4.2f);
            if (tankCap != null)
                tankCap.localPosition = new Vector3(0f, clampPos * 0.22f, 0f);

            // LED-Ring & PC-LED pulsieren in Serumfarbe (oder Bernstein wenn leer, helles Cyan beim Sprühen)
            Color idleCol = new Color(0.88f, 0.58f, 0.14f);
            Color c = sprayFlash > 0f
                ? Color.Lerp(activeColor, new Color(0.55f, 1f, 0.85f), sprayFlash / 0.75f)
                : (loaded ? activeColor : idleCol);
            float pulse = loaded ? (1.15f + Mathf.Sin(Time.time * 5f) * 0.25f) : 0.75f;
            if (sprayFlash > 0f) pulse = 2.4f;
            ApplyEmissive(statusRing, ref ringMat, c, pulse);
            ApplyEmissive(pcLed, ref ledMat, loaded ? new Color(0.2f, 1f, 0.35f) : idleCol, pulse);

            // Tastatur federt beim Klick kurz ein
            if (pcKeyboard != null)
            {
                float dip = kbPress > 0f ? Mathf.Sin((kbPress / 0.25f) * Mathf.PI) * 0.016f : 0f;
                pcKeyboard.localPosition = new Vector3(0f, 0.025f - dip, -0.42f);
            }

            UpdatePcScreen(gm);
        }

        void SyncVisual(bool force)
        {
            var gm = GM;
            if (gm == null || gm.State == null) return;
            var tank = gm.State.pultTank;
            if (!force && ReferenceEquals(tank, lastVisual)) return;
            lastVisual = tank;

            bool loaded = tank != null;
            if (force)
            {
                fillLevel = loaded ? 1f : 0f;
                clampPos = loaded ? 0f : 1f;
            }
            if (loaded && liquidRenderer != null)
            {
                if (liquidMat == null) liquidMat = new Material(liquidRenderer.sharedMaterial);
                activeColor = SerumTexts.Color(tank, gm.Config);
                if (liquidMat.HasProperty("_BaseColor")) liquidMat.SetColor("_BaseColor", activeColor);
                if (liquidMat.HasProperty("_EmissionColor")) liquidMat.SetColor("_EmissionColor", activeColor * 1.25f);
                liquidRenderer.sharedMaterial = liquidMat;
            }
            UpdatePcScreen(gm);
        }

        void UpdatePcScreen(GameManager gm)
        {
            if (pcScreen == null) return;
            string txt;
            if (sprayFlash > 0.1f)
            {
                txt = "INJEKTOR B-12\n>>> SPRÜHE... <<<\nDRUCK: OK";
            }
            else if (gm.State.pultTank != null)
            {
                var t = gm.State.pultTank;
                string name = SerumTexts.Name(t, gm.Config, gm.Texts, gm.State);
                txt = $"INJEKTOR B-12\nGELADEN:\n{name}\nA:{t.dose.A} B:{t.dose.B} C:{t.dose.C}\n> [LMB] SPRÜHEN";
            }
            else
            {
                txt = "INJEKTOR B-12\nSTATUS: LEER\n\n> [LMB] TANK\n  EINSETZEN";
            }
            if (txt == lastScreenText) return;
            lastScreenText = txt;
            pcScreen.text = txt;
            pcScreen.color = sprayFlash > 0.1f
                ? new Color(0.75f, 1f, 0.92f)
                : (gm.State.pultTank != null ? new Color(0.43f, 1f, 0.54f) : new Color(0.92f, 0.72f, 0.32f));
        }

        static void ApplyEmissive(Renderer r, ref Material mat, Color col, float boost)
        {
            if (r == null) return;
            if (mat == null)
            {
                mat = new Material(r.sharedMaterial);
                r.sharedMaterial = mat;
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", col * boost);
        }

        public override bool TryGetScore(Vector2 p, out float score)
        {
            score = float.MaxValue;
            if (GM == null || Layout == null) return false;
            if (!InAbsZone(p, Cfg.layout.pultZone)) return false;
            score = Mathf.Abs(p.x - (Layout.x + SlotLocalX));
            return true;
        }

        public override void GetPrompt(out string text, out bool canUse, out float holdTime)
        {
            var s = State;
            var cfg = Cfg;
            var hold = cfg.interaction.hold;

            if (s.pultTank != null)
            {
                canUse = PultTankLogic.CanRemove(s, cfg);
                string name = SerumTexts.Name(s.pultTank, cfg, Texts, s);
                text = Texts.Format(canUse ? "ui.prompts.pultTankRemove" : "ui.prompts.pultTankInvFull", ("name", name));
                holdTime = canUse ? hold.lever : DisabledHold;
                return;
            }

            var sel = PultTankLogic.SelectedSerum(s) ?? (s.serums.Count > 0 ? s.serums[0] : null);
            canUse = sel != null;
            text = canUse
                ? Texts.Format("ui.prompts.pultTankInsert", ("name", SerumTexts.Name(sel, cfg, Texts, s)))
                : Texts.Get("ui.prompts.pultTankEmpty");
            holdTime = canUse ? hold.lever : DisabledHold;
        }

        public override void Execute()
        {
            var s = State;
            if (s.pultTank != null)
            {
                if (PultTankLogic.TryRemoveToInventory(s, Cfg))
                {
                    AudioService.Instance?.Play("latch", 0.9f, 0.8f);
                    EventBus.RaiseSerumRackChanged();
                }
            }
            else
            {
                // Auto-Fallback: wenn gewählter Slot leer ist, ersten vorhandenen Tank im Inventar einsetzen (D208)
                if (PultTankLogic.SelectedSerum(s) == null && s.serums.Count > 0)
                    s.selectedSerum = 0;
                if (PultTankLogic.TryInsertSelected(s))
                {
                    AudioService.Instance?.Play("latch", 1.15f, 0.85f);
                    pipePulseT = 0f;
                    EventBus.RaiseSerumRackChanged();
                }
            }
        }
    }
}
