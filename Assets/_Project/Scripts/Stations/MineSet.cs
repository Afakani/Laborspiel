using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>Bewegliche Teile der Minen-Kulisse (D263): Wald mit Wachen, Metalltür und Lampe, Arbeiter in der Kaverne.</summary>
    public class MineSet : MonoBehaviour
    {
        [SerializeField] GameObject forest, inside;
        [SerializeField] ParticleSystem snow;
        [SerializeField] NightEyes eyes;
        [SerializeField] Transform[] guards = new Transform[0];
        [SerializeField] Transform door, gateLamp, hands;
        [SerializeField] ParticleSystem chips;
        [SerializeField] Light workLight;
        [SerializeField] Vector3 workEye, workLook;
        [SerializeField] Light caveLight;
        [SerializeField] Transform[] workers = new Transform[0];
        [SerializeField] float startZ, gateZ, doorZ;

        // Kamerafahrt in der Kaverne (lokal zum Stollen)
        public readonly Vector3 CaveFrom = new Vector3(0f, 1.8f, 33.2f), CaveTo = new Vector3(0f, 1.65f, 36.6f), CaveLook = new Vector3(0f, 1.25f, 42f);
        // Schwenk über den Wald (lokal): von oben links nach rechts zum Schacht
        public readonly Vector3 OverFrom = new Vector3(-15f, 20f, -36f), OverTo = new Vector3(-5f, 15.5f, -30f), OverLookFrom = new Vector3(-17f, 6f, -2f), OverLookTo = new Vector3(1.2f, 2.5f, -4f);
        // Weiter auf ginge die Tür durch die Wache daneben
        const float DoorOpenDeg = 87f;

        float gatePower, cavePower;
        Transform[] arms;

        public float StartZ => startZ;
        public float GateZ => gateZ;
        public NightEyes Eyes => eyes;
        public Transform Inside => inside.transform;

        public void SetupForest(GameObject root, ParticleSystem flakes, NightEyes nightEyes, Transform[] stasi, Transform metalDoor, Transform lamp, float from, float gate, float doorAt)
        {
            forest = root;
            snow = flakes;
            eyes = nightEyes;
            guards = stasi;
            door = metalDoor;
            doorZ = doorAt;
            gateLamp = lamp;
            startZ = from;
            gateZ = gate;
        }

        public void SetupInside(GameObject root, Light cave, Transform[] figures)
        {
            inside = root;
            caveLight = cave;
            workers = figures;
        }

        public void SetupWork(Transform playerHands, ParticleSystem coalChips, Light lamp, Vector3 eye, Vector3 look)
        {
            hands = playerHands;
            chips = coalChips;
            workLight = lamp;
            workEye = eye;
            workLook = look;
        }

        public Vector3 WorkEye => workEye;
        public Vector3 WorkLook => workLook;
        /// <summary>So weit kommt man, solange die Tür zu ist.</summary>
        public float DoorStopZ => doorZ - 1.9f;
        public float DoorZ => doorZ;

        void Awake()
        {
            gatePower = gateLamp.GetComponentInChildren<Light>(true).intensity;
            cavePower = caveLight.intensity;
            arms = new Transform[workers.Length];
            for (int i = 0; i < arms.Length; i++) arms[i] = workers[i].Find("Arms");
        }

        public void Restart()
        {
            forest.SetActive(true);
            inside.SetActive(false);
            eyes.Restart();
            OpenDoor(0f);
            ShowWork(false);
            // Es schneit schon, wenn die Blende aufgeht
            snow.Simulate(6f, true, true);
            snow.Play();
        }

        public void Show(bool outside)
        {
            forest.SetActive(outside);
            inside.SetActive(!outside);
        }

        public void Hide()
        {
            forest.SetActive(false);
            inside.SetActive(false);
        }

        // ---------- Wald ----------

        /// <summary>Tür auf (k 0..1); die rechte Wache zieht sie auf, danach hängt der Arm wieder.</summary>
        public void OpenDoor(float k)
        {
            float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((k - 0.25f) / 0.75f));
            door.localRotation = Quaternion.Euler(0f, -DoorOpenDeg * s, 0f);
            float reach = Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI);
            var arm = guards[0].Find("ArmR");
            if (arm != null) arm.localEulerAngles = new Vector3(-68f * reach, 0f, 0f);
            guards[0].localRotation = Quaternion.Euler(0f, 180f + 55f * reach, 0f);
        }

        /// <summary>Beide Wachen folgen dem Spieler nur mit dem Kopf.</summary>
        public void Watch(Vector3 eye, float dt)
        {
            foreach (var g in guards)
            {
                var head = g.Find("Head");
                var to = g.InverseTransformPoint(eye) - head.localPosition;
                float yaw = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -85f, 85f);
                head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(8f, yaw, 0f), 1f - Mathf.Exp(-4f * dt));
            }
        }

        /// <summary>Die Lampe am Schacht pendelt im Wind und setzt immer wieder aus.</summary>
        public void TickLamp(float t)
        {
            gateLamp.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.7f) * 9f, 0f, Mathf.Sin(t * 1.3f) * 7f);
            gateLamp.GetComponentInChildren<Light>(true).intensity = gatePower * Flicker(t, 0.3f);
        }

        static float Flicker(float t, float seed)
        {
            float n = Mathf.PerlinNoise(t * 7f, seed * 17f);
            return n < 0.3f ? 0.08f : 0.7f + n * 0.4f;
        }

        // ---------- Kaverne ----------

        public void CaveLamp(float k, float t)
        {
            caveLight.enabled = k > 0f;
            caveLight.intensity = cavePower * k * Mathf.Lerp(0.85f, 1f, Mathf.PerlinNoise(t * 5f, 2f));
        }

        // ---------- Selbst hacken ----------

        public void ShowWork(bool on)
        {
            hands.gameObject.SetActive(on);
            workLight.enabled = on;
        }

        /// <summary>Eigene Spitzhacke vor der Kamera; phase 0..1 = ein Schlag.</summary>
        public void PlaceHands(Transform cam, float phase, float lower)
        {
            hands.position = cam.TransformPoint(new Vector3(0.05f, -0.34f - lower, 0.3f));
            hands.rotation = cam.rotation * Quaternion.Euler(Mathf.Lerp(-80f, -138f, Lift(phase)), 0f, 0f) * Quaternion.Euler(0f, 0f, 5f);
        }

        public void Chips() => chips.Emit(16);

        static float Lift(float u) => u < 0.68f ? Mathf.SmoothStep(0f, 1f, u / 0.6f) : 1f - Mathf.Pow(Mathf.Clamp01((u - 0.68f) / 0.12f), 2f);

        /// <summary>Langsam ausholen, schnell zuschlagen, alle im selben Takt.</summary>
        public void Swing(float phase)
        {
            float k = Lift(phase);
            foreach (var a in arms) a.localEulerAngles = new Vector3(Mathf.Lerp(-52f, -165f, k), 0f, 0f);
        }
    }
}
