using System.Collections.Generic;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Schneiderpuppe in der Umkleide (D230): öffnet die Farbauswahl für die Uniform des Direktors (WardrobeUI). Solange sie
    /// offen ist, zeigt eine eigene Kamera die Puppe, die sich langsam hin und her dreht.
    /// </summary>
    public class WardrobeStation : Interactable
    {
        const float TurnDeg = 32f, TurnSpeed = 0.7f;

        [SerializeField] Camera previewCam;
        [SerializeField] Transform figure;
        [SerializeField] Light previewLight;

        Camera playerCam;
        int playerMask;
        readonly List<Renderer> hiddenHands = new List<Renderer>();
        float t;
        Quaternion rest;

        public static WardrobeStation Instance { get; private set; }

        public void Setup(Camera cam, Transform figureTf, Light lamp)
        {
            previewCam = cam;
            figure = figureTf;
            previewLight = lamp;
        }

        void Awake()
        {
            Instance = this;
            rest = figure.localRotation;
        }

        public override void GetPrompt(out string text, out bool canUse, out float holdTime)
        {
            canUse = true;
            text = Texts.Get("ui.prompts.wardrobe");
            holdTime = Cfg.interaction.hold.wardrobe;
        }

        public override void Execute() => EventBus.RaisePanelRequested("wardrobe");

        /// <summary>Kamera auf die Puppe schalten; die Spielerkamera zeichnet solange nichts.</summary>
        public void ShowPreview(bool on)
        {
            if (previewCam == null || previewCam.enabled == on) return;
            previewCam.enabled = previewLight.enabled = on;
            t = 0f;
            if (on)
            {
                playerCam = Camera.main;
                if (playerCam == null) return;
                playerMask = playerCam.cullingMask;
                playerCam.cullingMask = 0;
                // Die eigenen Hände hängen an der Spielerkamera und stünden sonst vor der Puppe
                foreach (var r in playerCam.GetComponentsInChildren<Renderer>())
                {
                    if (!r.enabled) continue;
                    r.enabled = false;
                    hiddenHands.Add(r);
                }
            }
            else
            {
                if (playerCam != null) playerCam.cullingMask = playerMask;
                playerCam = null;
                foreach (var r in hiddenHands)
                    if (r != null) r.enabled = true;
                hiddenHands.Clear();
                figure.localRotation = rest;
            }
        }

        void Update()
        {
            if (!previewCam.enabled) return;
            t += Time.unscaledDeltaTime;
            figure.localRotation = rest * Quaternion.Euler(0f, Mathf.Sin(t * TurnSpeed) * TurnDeg, 0f);
        }

        protected override void OnDisable()
        {
            ShowPreview(false);
            base.OnDisable();
        }
    }
}
