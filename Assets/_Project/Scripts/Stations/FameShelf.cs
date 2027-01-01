using TMPro;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Ehrentafel (D251): Die schrägsten verarbeiteten Tiere stehen als kleine Figuren unter Glas, samt Mutationen und
    /// Nummer. Die Figuren sind nur in der Nähe zu sehen, weil die Tiermodelle viele Dreiecke haben.
    /// </summary>
    public class FameShelf : MonoBehaviour
    {
        [SerializeField] GameObject cowPrefab, henPrefab;
        [SerializeField] Transform[] slots = new Transform[0];
        [SerializeField] TMP_Text[] plates = new TMP_Text[0];

        readonly FameEntry[] shown = new FameEntry[8];
        readonly AnimalVisuals[] figures = new AnimalVisuals[8];
        readonly AnimalStats[] stats = new AnimalStats[8];
        bool ready;

        public void Setup(GameObject cow, GameObject hen, Transform[] slotList, TMP_Text[] plateList)
        {
            cowPrefab = cow;
            henPrefab = hen;
            slots = slotList;
            plates = plateList;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State == null || Camera.main == null) return;
            var cfg = gm.Config;
            bool near = (Camera.main.transform.position - transform.position).sqrMagnitude < cfg.fame.showDistance * cfg.fame.showDistance;
            for (int i = 0; i < slots.Length; i++)
            {
                var e = i < gm.State.fame.Count ? gm.State.fame[i] : null;
                if (!ready || e != shown[i]) Place(i, e, gm);
                var f = figures[i];
                if (f == null) continue;
                if (f.gameObject.activeSelf != near) f.gameObject.SetActive(near);
                if (!near) continue;
                f.AllowAct = true;
                f.Apply(stats[i], AnimalState.Ok, false, 1f, gm.Clock.DeltaTime, gm.Clock.Time + i * 3.7f, cfg);
                f.transform.localPosition = f.ActOffset;
            }
            ready = true;
        }

        void Place(int i, FameEntry e, GameManager gm)
        {
            shown[i] = e;
            if (figures[i] != null) Destroy(figures[i].gameObject);
            figures[i] = null;
            plates[i].text = e == null ? gm.Texts.Get("ui.fame.empty")
                : gm.Texts.Format("ui.fame.plate", ("name", e.name), ("n", e.mutations.Count), ("day", e.day));
            if (e == null) return;
            var cfg = gm.Config;
            stats[i] = FameLogic.Stats(e, cfg);
            // Gewachsene Tiere kleiner zeigen, damit jedes ins Glas passt
            float grown = 1f + cfg.animalVisuals.growPerA * Mathf.Min(stats[i].VisualA(cfg), cfg.animalVisuals.growCapA);
            slots[i].localScale = Vector3.one * ((e.kind == AnimalKind.Cow ? cfg.fame.scaleCow : cfg.fame.scaleHen) / grown);
            var go = Instantiate(e.kind == AnimalKind.Cow ? cowPrefab : henPrefab, slots[i]);
            go.transform.localPosition = Vector3.zero;
            go.SetActive(true);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            figures[i] = go.GetComponent<AnimalVisuals>();
            figures[i].ResetLook();
        }
    }
}
