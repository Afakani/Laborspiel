using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Grünes X-Ray-Highlight für die Einführung (D212): hebt das exakte Ziel des aktuellen Schritts
    /// (auch einzelne Hebel, Knöpfe, Tanks und Stationen in anderen Räumen) leuchtend grün durch Wände
    /// hindurch hervor, zusammen mit einem schwebenden Markierungs-Kristall direkt darüber.
    /// </summary>
    [RequireComponent(typeof(TutorialUI))]
    public class TutorialHighlight : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EdgeColorId = Shader.PropertyToID("_EdgeColor");

        [SerializeField] Material xrayMaterial;
        [SerializeField] Color baseColor = new Color(0.18f, 1f, 0.36f, 0.28f);
        [SerializeField] Color edgeColor = new Color(0.45f, 1f, 0.55f, 0.92f);

        TutorialUI ui;
        Transform root;
        Renderer boxRenderer;
        Renderer beaconRenderer;
        MaterialPropertyBlock mpb;

        void Awake()
        {
            ui = GetComponent<TutorialUI>();
            mpb = new MaterialPropertyBlock();

            var mat = xrayMaterial;
            if (mat == null)
            {
                var sh = Shader.Find("Custom/TutorialXRay");
                if (sh != null) mat = new Material(sh);
            }
            if (mat == null) return;

            root = new GameObject("TutorialXRayHighlight").transform;

            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(box.GetComponent<Collider>());
            box.name = "HighlightBox";
            box.transform.SetParent(root, false);
            boxRenderer = box.GetComponent<Renderer>();
            boxRenderer.sharedMaterial = mat;
            boxRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            boxRenderer.receiveShadows = false;

            var beacon = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(beacon.GetComponent<Collider>());
            beacon.name = "HighlightBeacon";
            beacon.transform.SetParent(root, false);
            beaconRenderer = beacon.GetComponent<Renderer>();
            beaconRenderer.sharedMaterial = mat;
            beaconRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            beaconRenderer.receiveShadows = false;

            root.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (root != null) Destroy(root.gameObject);
        }

        void LateUpdate()
        {
            if (root == null) return;
            var gm = GameManager.Instance;
            var dc = DayCycle.Instance;
            if (gm == null || dc == null || dc.Mode != DayMode.Play || !TutorialLogic.Active(gm.State, gm.Config) || gm.PanelOpen || gm.Clock.Paused)
            {
                if (root.gameObject.activeSelf) root.gameObject.SetActive(false);
                return;
            }

            if (!TryResolveHighlight(gm.State, gm.Config, ui.Target, out var worldPos, out var worldRot, out var boxSize))
            {
                if (root.gameObject.activeSelf) root.gameObject.SetActive(false);
                return;
            }

            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);

            float t = Time.unscaledTime;
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 5.2f);
            float scalePulse = 1f + 0.045f * pulse;

            boxRenderer.transform.SetPositionAndRotation(worldPos, worldRot);
            boxRenderer.transform.localScale = boxSize * scalePulse;

            var bc = baseColor;
            bc.a = baseColor.a * (0.72f + 0.55f * pulse);
            var ec = edgeColor;
            ec.a = Mathf.Clamp01(edgeColor.a * (0.82f + 0.25f * pulse));

            boxRenderer.GetPropertyBlock(mpb);
            mpb.SetColor(BaseColorId, bc);
            mpb.SetColor(EdgeColorId, ec);
            boxRenderer.SetPropertyBlock(mpb);

            float beaconY = boxSize.y * 0.5f + 0.55f + 0.14f * Mathf.Sin(t * 4.2f);
            beaconRenderer.transform.SetPositionAndRotation(
                worldPos + Vector3.up * beaconY,
                Quaternion.Euler(45f, t * 95f, 45f));
            beaconRenderer.transform.localScale = Vector3.one * 0.26f;

            var bbc = edgeColor;
            bbc.a = 0.72f + 0.25f * pulse;
            beaconRenderer.GetPropertyBlock(mpb);
            mpb.SetColor(BaseColorId, bbc);
            mpb.SetColor(EdgeColorId, Color.white);
            beaconRenderer.SetPropertyBlock(mpb);
        }

        static bool TryResolveHighlight(GameState s, GameConfig cfg, Transform target, out Vector3 pos, out Quaternion rot, out Vector3 size)
        {
            pos = Vector3.zero;
            rot = Quaternion.identity;
            size = Vector3.one;
            if (target == null) return false;

            var step = cfg.tutorial.steps[s.tutorialStep];
            rot = target.rotation;

            switch (step.id)
            {
                case "mix":
                {
                    if (s.mixOutput != null)
                    {
                        pos = target.TransformPoint(new Vector3(MixingControls.OutputX, 1.50f, -0.35f));
                        size = new Vector3(0.62f, 1.22f, 0.62f);
                        return true;
                    }
                    if (MixingLogic.IsMixing(s))
                    {
                        pos = target.TransformPoint(new Vector3(0.2f, 1.25f, 0.1f));
                        size = new Vector3(1.1f, 0.9f, 0.9f);
                        return true;
                    }
                    var reqOpt = TutorialLogic.RequiredMix(s, cfg);
                    if (!reqOpt.HasValue) return false;
                    var req = reqOpt.Value;
                    if (s.mix.A > req.A || s.mix.B > req.B || s.mix.C > req.C)
                    {
                        pos = target.TransformPoint(new Vector3(MixingControls.ResetX, 1.05f, -0.35f));
                        size = new Vector3(0.45f, 0.55f, 0.45f);
                        return true;
                    }
                    if (s.mix.A < req.A)
                    {
                        pos = target.TransformPoint(new Vector3(MixingControls.LeverX[0], 1.12f, -0.35f));
                        size = new Vector3(0.48f, 0.78f, 0.55f);
                        return true;
                    }
                    if (s.mix.B < req.B)
                    {
                        pos = target.TransformPoint(new Vector3(MixingControls.LeverX[1], 1.12f, -0.35f));
                        size = new Vector3(0.48f, 0.78f, 0.55f);
                        return true;
                    }
                    if (s.mix.C < req.C)
                    {
                        pos = target.TransformPoint(new Vector3(MixingControls.LeverX[2], 1.12f, -0.35f));
                        size = new Vector3(0.48f, 0.78f, 0.55f);
                        return true;
                    }
                    pos = target.TransformPoint(new Vector3(MixingControls.StartX, 1.05f, -0.35f));
                    size = new Vector3(0.5f, 0.58f, 0.5f);
                    return true;
                }

                case "clone":
                    pos = target.TransformPoint(new Vector3(CloneButton.CowLocalX, 1.05f, -0.72f));
                    size = new Vector3(0.62f, 0.65f, 0.62f);
                    return true;

                case "pultTank":
                    pos = target.TransformPoint(new Vector3(PultTankSlot.SlotLocalX, 1.28f, 0.08f));
                    size = new Vector3(0.58f, 0.85f, 0.58f);
                    return true;

                case "spray":
                    pos = target.TransformPoint(new Vector3(PultControl.GasLocalX, 1.26f, 0.04f));
                    size = new Vector3(0.62f, 0.75f, 0.62f);
                    return true;

                case "process":
                    pos = target.TransformPoint(new Vector3(PultControl.AdvanceLocalX, 1.22f, 0.02f));
                    size = new Vector3(0.48f, 0.68f, 0.48f);
                    return true;

                case "destroy":
                    pos = target.TransformPoint(new Vector3(PultControl.StopLocalX, 1.22f, 0.02f));
                    size = new Vector3(0.54f, 0.62f, 0.54f);
                    return true;

                case "beltRepair":
                    pos = target.TransformPoint(new Vector3(0f, 1.0f, 0f));
                    size = new Vector3(1.55f, 1.55f, 1.25f);
                    return true;

                case "centrifuge":
                    pos = target.TransformPoint(new Vector3(0f, 1.05f, 0f));
                    size = new Vector3(1.55f, 1.65f, 1.25f);
                    return true;

                case "cryo":
                    pos = target.TransformPoint(new Vector3(0f, 1.1f, 0f));
                    size = new Vector3(1.25f, 1.85f, 1.1f);
                    return true;

                case "taste":
                    pos = target.TransformPoint(new Vector3(0f, 1.05f, 0f));
                    size = new Vector3(1.1f, 1.65f, 0.95f);
                    return true;

                case "order":
                    pos = target.TransformPoint(new Vector3(0f, 1.15f, 0f));
                    size = new Vector3(1.35f, 1.75f, 1.05f);
                    return true;

                case "sleep":
                    pos = target.TransformPoint(new Vector3(0f, 1.05f, 0f));
                    size = new Vector3(2.2f, 1.8f, 1.2f);
                    return true;

                default:
                    return false;
            }
        }
    }
}
