using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Laken über der Kammer (GDD 6.8): seitlich an der Kammer auf den Zylinder zielen und halten zum
    /// Werfen/Abnehmen (Trefferfläche = ganze Kammer, D218). Jedes Überwerfen
    /// verbraucht ein Laken aus dem Lager, beim Abnehmen ist es zerfressen (ClothLogic).
    /// Abgedeckt: kein Sprühen, Parteikontrolle ×0,4, Kommissar-Verdacht stark reduziert. Darstellung: ClothVisual.
    /// </summary>
    public class Cloth : Interactable
    {
        Camera cam;

        public override string Key => "cloth";

        /// <summary>Punkt der Kammer, der dem Fadenkreuz am nächsten liegt.</summary>
        public override Vector3 FocusWorldPos
        {
            get
            {
                if (cam == null) cam = Camera.main;
                if (cam == null) return base.FocusWorldPos;
                var c = Cfg.layout.chamber;
                return AimPoint(cam.transform.position, cam.transform.forward,
                    LayoutConfig.ToUnity(c.x, c.baseY, c.z), c.radius, c.height);
            }
        }

        public override bool TryGetScore(Vector2 p, out float score)
        {
            score = Cfg.interaction.clothScore;
            if (!InAbsZone(p, Cfg.layout.clothZone)) return false;
            if (cam == null) cam = Camera.main;
            if (cam == null) return true;
            // Nur anbieten, wenn man die Kammer auch ansieht
            return Vector3.Angle(cam.transform.forward, FocusWorldPos - cam.transform.position) <= Cfg.interaction.clothAimDeg;
        }

        /// <summary>
        /// Stehender Zylinder (Fuß, Radius, Höhe): Trifft der Blick ihn, der Trefferpunkt, sonst der nächste Punkt seitlich
        /// am Mantel. Die Höhe ist auf den Zylinder begrenzt.
        /// </summary>
        public static Vector3 AimPoint(Vector3 eye, Vector3 dir, Vector3 foot, float radius, float height)
        {
            var o = new Vector2(eye.x - foot.x, eye.z - foot.z);
            var d = new Vector2(dir.x, dir.z);
            float flat = d.magnitude;
            Vector2 hit;
            float along;
            if (flat < 0.0001f)
            {
                hit = o.normalized * radius;
                along = 0f;
            }
            else
            {
                d /= flat;
                float mid = Mathf.Max(0f, -Vector2.Dot(o, d));
                var near = o + d * mid;
                float miss = near.magnitude;
                if (miss < radius)
                {
                    along = Mathf.Max(0f, mid - Mathf.Sqrt(radius * radius - miss * miss));
                    hit = o + d * along;
                }
                else
                {
                    along = mid;
                    hit = near / miss * radius;
                }
            }
            float y = flat < 0.0001f ? eye.y : eye.y + dir.y / flat * along;
            return new Vector3(foot.x + hit.x, Mathf.Clamp(y, foot.y, foot.y + height), foot.z + hit.y);
        }

        public override void GetPrompt(out string text, out bool canUse, out float holdTime)
        {
            var s = State;
            text = s.chamberCovered ? Texts.Get("ui.prompts.clothOff")
                : s.cloths > 0 ? Texts.Format("ui.prompts.clothOn", ("n", s.cloths)) : Texts.Get("ui.prompts.clothNone");
            canUse = s.chamberCovered || s.cloths > 0;
            holdTime = Cfg.interaction.hold.cloth;
        }

        public override void Execute()
        {
            var r = ClothLogic.Toggle(State);
            if (r == ClothLogic.Result.NoCloth)
            {
                GM.Toast("ui.errors.noCloth", ToastKind.Warn);
                return;
            }
            EventBus.RaiseClothChanged(State.chamberCovered);
            State.NotifyInventoryChanged();
            if (r == ClothLogic.Result.Covered) GM.Toast("ui.toasts.clothOn", ToastKind.Good, ("n", State.cloths));
            else GM.Toast("ui.toasts.clothGone", ToastKind.Info);
        }
    }
}
