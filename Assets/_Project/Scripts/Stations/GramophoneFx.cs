using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>Grammophon sichtbar (Prototyp gramDisc/gramCrank): Platte und Kurbel drehen sich, Noten steigen aus dem Horn.</summary>
    public class GramophoneFx : MonoBehaviour
    {
        [SerializeField] Transform record;
        [SerializeField] Transform crank;
        [SerializeField] ParticleSystem notes;

        Transform horn;
        Vector3 hornBaseScale = Vector3.one;

        public void Setup(Transform recordT, Transform crankT, ParticleSystem notesFx)
        {
            record = recordT;
            crank = crankT;
            notes = notesFx;
        }

        void Start()
        {
            horn = transform.Find("Horn");
            if (horn != null) hornBaseScale = horn.localScale;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            var fx = gm.Config.machineFx;
            float dt = gm.Clock.DeltaTime;
            bool music = StationLogic.MusicPlaying(gm.State);
            if (music)
            {
                float windDown = gm.State.musicLeft < 2.5f ? Mathf.Lerp(0.4f, 1f, gm.State.musicLeft / 2.5f) : 1f;
                record.Rotate(0f, dt * fx.recordRadPerSec * Mathf.Rad2Deg * windDown, 0f, Space.Self);
                crank.Rotate(dt * fx.crankRadPerSec * Mathf.Rad2Deg * windDown, 0f, 0f, Space.Self);
                if (horn != null)
                {
                    float pulse = 1f + 0.035f * Mathf.Sin(gm.Clock.Time * 15f) * windDown;
                    horn.localScale = hornBaseScale * pulse;
                }
            }
            else if (horn != null)
            {
                horn.localScale = hornBaseScale;
            }
            var em = notes.emission;
            em.rateOverTime = music && dt > 0f ? fx.notesPerSec : 0f;
        }
    }
}
