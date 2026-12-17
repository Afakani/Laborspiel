using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Kryokammer sichtbar (GDD 6.4, Prototyp kryWin/kryLamp): Fenster leuchtet beim Einfrieren, Kältenebel quillt
    /// aus der Tür, Lampe blinkt blau im Entnahmefenster (rot = gesperrt), nach verpasstem Fenster ein Eisblock.
    /// </summary>
    public class CryoFx : MonoBehaviour
    {
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] Renderer window;
        [SerializeField] Renderer lamp;
        [SerializeField] ParticleSystem mist;
        [SerializeField] GameObject iceBlock;
        [SerializeField] Color lampColor = new Color(0.23f, 0.63f, 1f);
        [SerializeField] Color lockedColor = new Color(1f, 0.16f, 0.1f);
        [SerializeField] float mistRate = 14f;

        MaterialPropertyBlock mpb;
        Color windowEmission;
        float iceLeft;
        Transform doorTf;
        Vector3 doorBasePos;
        Quaternion doorBaseRot;
        bool wasReady;

        public void Setup(Renderer windowR, Renderer lampR, ParticleSystem mistFx, GameObject ice)
        {
            window = windowR;
            lamp = lampR;
            mist = mistFx;
            iceBlock = ice;
        }

        void Awake()
        {
            mpb = new MaterialPropertyBlock();
            windowEmission = window.sharedMaterial.GetColor(EmissionId);
            iceBlock.SetActive(false);
            doorTf = transform.Find("Door");
            if (doorTf != null)
            {
                doorBasePos = doorTf.localPosition;
                doorBaseRot = doorTf.localRotation;
            }
        }

        void OnEnable() => EventBus.Machine += OnMachine;
        void OnDisable() => EventBus.Machine -= OnMachine;

        void OnMachine(MachineEvent e)
        {
            if (e != MachineEvent.CryoIceBlock) return;
            iceLeft = GameManager.Instance.Config.machineFx.iceBlockShowSec;
            iceBlock.SetActive(true);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            var fx = gm.Config.machineFx;
            var job = gm.State.cryo;
            float t = gm.Clock.Time;
            bool unlocked = gm.State.planIdx >= gm.Config.machinesFixed.cryo.unlockPlanIdx || gm.State.creativeMode || TutorialLogic.Active(gm.State, gm.Config);
            bool freezing = job != null && !job.Ready;

            float w = freezing ? fx.cryoGlowFreezing + fx.cryoGlowPulse * Mathf.Sin(t * 3f) : job != null ? fx.cryoGlowFreezing : fx.cryoGlowIdle;
            window.GetPropertyBlock(mpb);
            mpb.SetColor(EmissionId, windowEmission * w);
            window.SetPropertyBlock(mpb);

            float l = job != null ? (job.Ready ? (Mathf.Sin(t * 14f) > 0f ? 2f : 0.2f) : 1.2f) : unlocked ? 0.4f : 0.25f;
            lamp.GetPropertyBlock(mpb);
            mpb.SetColor(EmissionId, (unlocked ? lampColor : lockedColor) * l);
            lamp.SetPropertyBlock(mpb);

            bool ready = job != null && job.Ready;
            if (ready && !wasReady) AudioService.Instance?.Play("ding", 1.25f, 0.9f);
            wasReady = ready;

            // Im Entnahmefenster springt die Kryo-Tür einen Spalt auf & dichter Kältenebel strömt heraus (D211)
            if (doorTf != null)
            {
                var targetPos = ready ? doorBasePos + new Vector3(-0.08f, 0f, -0.14f) : doorBasePos;
                var targetRot = ready ? doorBaseRot * Quaternion.Euler(0f, -26f, 0f) : doorBaseRot;
                doorTf.localPosition = Vector3.Lerp(doorTf.localPosition, targetPos, Mathf.Min(1f, Time.deltaTime * 8f));
                doorTf.localRotation = Quaternion.Slerp(doorTf.localRotation, targetRot, Mathf.Min(1f, Time.deltaTime * 8f));
            }

            var em = mist.emission;
            em.rateOverTime = gm.Clock.DeltaTime > 0f ? (ready ? mistRate * 2.4f : freezing ? mistRate : 0f) : 0f;

            if (iceLeft > 0f)
            {
                iceLeft -= gm.Clock.DeltaTime;
                if (iceLeft <= 0f) iceBlock.SetActive(false);
            }
        }
    }
}
