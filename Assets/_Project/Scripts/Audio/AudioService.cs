using System.Collections.Generic;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Ton des Spiels (GDD 14, Prototyp SFX/updateAudio): Effektquellen im Ring, Kanäle Musik/Effekte mit Gesamtpegel,
    /// Ton aus mit M. Klänge zu Meldungen kommen aus audio.toastSounds, dazu Mischen, Sprühen, Hebel, Direktor-Grummeln,
    /// Tierlaute, Sirene bei INSTABIL, Zentrifugensurren (Tonhöhe nach Drehzahl) und Marschmusik vom Grammophon.
    /// Klänge selbst erzeugt (Tools/gen_audio.py), Dateiname = Klang-Id, Varianten als name_0, name_1 …
    /// </summary>
    public class AudioService : MonoBehaviour
    {
        public static AudioService Instance { get; private set; }

        [SerializeField] AudioClip[] clips = new AudioClip[0];

        readonly Dictionary<string, List<AudioClip>> bank = new Dictionary<string, List<AudioClip>>();
        AudioSource[] voices;
        int nextVoice;
        AudioSource siren, whir, announce, gramophoneSrc, ambience, menu, menuMusic, dread, night, speech;
        DirectorVoice directorVoice;

        /// <summary>Lautstärke des Dröhnens bei der Festnahme (0 = aus, D231).</summary>
        public float Dread { get; set; }
        /// <summary>Nachtwind im Wald vor der Mine 0..1 (D263).</summary>
        public float Night { get; set; }
        AudioLowPassFilter lowPass;
        Chamber chamber;
        Transform centrifugeT, mixingT, gramophoneT, directorT;
        float mooTimer, beatTimer, distressTimer;
        int beat;
        int gramTrack;
        float gramSpinUp;

        GameManager GM => GameManager.Instance;
        AudioConfig C => GM.Config.audio;

        public void Setup(AudioClip[] all) => clips = all;

        void Awake()
        {
            Instance = this;
            foreach (var c in clips)
            {
                if (c == null) continue;
                string id = c.name;
                int us = id.LastIndexOf('_');
                if (us > 0 && int.TryParse(id.Substring(us + 1), out _)) id = id.Substring(0, us);
                if (!bank.TryGetValue(id, out var list)) bank[id] = list = new List<AudioClip>();
                list.Add(c);
            }
        }

        void Start()
        {
            voices = new AudioSource[Mathf.Max(1, C.voices)];
            for (int i = 0; i < voices.Length; i++) voices[i] = NewSource("Voice" + i, null, false);
            siren = NewSource("Siren", Clip("siren_loop"), true);
            whir = NewSource("Whir", Clip("whir_loop"), true);
            announce = NewSource("Announce", null, false);
            speech = NewSource("DirectorVoice", null, false);
            inspectorSpeech = NewSource("InspectorVoice", null, false);
            gramophoneSrc = NewSource("GramophoneMusic", TrackClip(0), true);
            ambience = NewSource("HallAmbience", Clip("ambience_loop"), true);
            menu = NewSource("MenuAmbience", Clip("menu_loop"), true);
            menuMusic = NewSource("MenuMusic", Clip("menu_music"), true);
            dread = NewSource("StasiDrone", Clip("stasi_drone_loop"), true);
            night = NewSource("MineNight", Clip("mine_night_loop"), true);
            chamber = FindAnyObjectByType<Chamber>();
            var cent = FindAnyObjectByType<Centrifuge>();
            if (cent != null) centrifugeT = cent.transform;
            var mix = FindAnyObjectByType<MixingStation>();
            if (mix != null) mixingT = mix.transform;
            var gram = FindAnyObjectByType<Gramophone>();
            if (gram != null) gramophoneT = gram.transform;
            var dir = FindAnyObjectByType<UpperDirectorController>();
            if (dir != null) directorT = dir.transform;

            // Lowpass-Filter an der Hauptkamera für dumpfen Ton bei Infektion / Serum-Rausch (D204)
            if (Camera.main != null)
            {
                lowPass = Camera.main.GetComponent<AudioLowPassFilter>();
                if (lowPass == null) lowPass = Camera.main.gameObject.AddComponent<AudioLowPassFilter>();
                lowPass.cutoffFrequency = 22000f;
            }

            // 3D Spatial Audio für die ortsfesten Dauerquellen (D200/D204)
            if (chamber != null) Configure3D(siren, chamber.transform.position + Vector3.up * 2.5f, 0.8f, 4f, 26f);
            if (centrifugeT != null) Configure3D(whir, centrifugeT.position + Vector3.up * 1.1f, 0.9f, 2f, 18f);
            if (gramophoneT != null) Configure3D(gramophoneSrc, gramophoneT.position + Vector3.up * 1.25f, 0.82f, 3.2f, 24f);
            mooTimer = C.mooEveryMin;
        }

        void OnEnable()
        {
            EventBus.ToastKey += OnToastKey;
            EventBus.SerumMixed += OnMixed;
            EventBus.SerumSprayed += OnSprayed;
            EventBus.LeverPulled += OnLever;
            EventBus.UltimateSprayed += OnUltimate;
            EventBus.DirectorSpeak += Grumble;
            EventBus.Station += OnStation;
            EventBus.PauseChanged += OnPause;
        }

        void OnDisable()
        {
            EventBus.ToastKey -= OnToastKey;
            EventBus.SerumMixed -= OnMixed;
            EventBus.SerumSprayed -= OnSprayed;
            EventBus.LeverPulled -= OnLever;
            EventBus.UltimateSprayed -= OnUltimate;
            EventBus.DirectorSpeak -= Grumble;
            EventBus.Station -= OnStation;
            EventBus.PauseChanged -= OnPause;
            AudioListener.pause = false;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        AudioSource NewSource(string name, AudioClip clip, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.dopplerLevel = 0f;
            s.rolloffMode = AudioRolloffMode.Logarithmic;
            s.loop = loop;
            s.clip = clip;
            return s;
        }

        static void Configure3D(AudioSource s, Vector3 pos, float blend, float minDist, float maxDist)
        {
            if (s == null) return;
            s.transform.position = pos;
            s.spatialBlend = blend;
            s.minDistance = minDist;
            s.maxDistance = maxDist;
            s.dopplerLevel = 0f;
            s.rolloffMode = AudioRolloffMode.Logarithmic;
        }

        AudioClip Clip(string id) =>
            bank.TryGetValue(id, out var list) && list.Count > 0 ? list[Random.Range(0, list.Count)] : null;

        AudioClip TrackClip(int index)
        {
            if (!bank.TryGetValue("gram_track", out var list) || list.Count == 0) return null;
            return list[Mathf.Abs(index) % list.Count];
        }

        /// <summary>Wählt eine der Schellack-Platten für das Grammophon und startet den Anlauf-Effekt.</summary>
        public void SetGramophoneTrack(int index, bool spinUp = true)
        {
            gramTrack = index;
            if (spinUp) gramSpinUp = 0.7f;
            if (gramophoneSrc == null) return;
            var c = TrackClip(index);
            if (c != null && gramophoneSrc.clip != c)
            {
                gramophoneSrc.Stop();
                gramophoneSrc.clip = c;
            }
        }

        float Level(bool music) =>
            AudioLogic.Channel(music, C, GameSettings.Master, GameSettings.Music, GameSettings.Sfx, GameSettings.Muted);

        /// <summary>Klang 2D abspielen (UI, Durchsagen, allgemeine Effekte).</summary>
        public void Play(string id, float pitch = 1f, float volume = 1f, float delay = 0f, bool music = false)
        {
            PlayInternal(id, false, Vector3.zero, 0f, 3f, 20f, pitch, volume, delay, music);
        }

        /// <summary>Klang räumlich im 3D-Raum abspielen (Maschinen, Kammer, Grammophon, Direktor).</summary>
        public void PlayAt(string id, Vector3 worldPos, float pitch = 1f, float volume = 1f, float delay = 0f, bool music = false, float blend = 0.85f, float minDist = 2.5f, float maxDist = 22f)
        {
            PlayInternal(id, true, worldPos, blend, minDist, maxDist, pitch, volume, delay, music);
        }

        void PlayInternal(string id, bool spatial, Vector3 worldPos, float blend, float minDist, float maxDist, float pitch, float volume, float delay, bool music)
        {
            if (string.IsNullOrEmpty(id) || voices == null) return;
            if (id == AudioLogic.Voice)
            {
                AnimalVoice(delay);
                return;
            }
            var clip = Clip(id);
            float level = Level(music) * volume;
            if (clip == null || level <= 0f) return;
            var s = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            s.Stop();
            if (spatial) Configure3D(s, worldPos, blend, minDist, maxDist);
            else s.spatialBlend = 0f;
            // Subtile Pitch-Variation bei häufigen SFX gegen Roboter-Effekt (06_Audio.pdf, D204)
            if (Mathf.Approximately(pitch, 1f) && (id == "click" || id == "latch" || id == "bubble" || id == "hiss" || id == "step"))
                pitch = Random.Range(0.94f, 1.06f);
            s.clip = clip;
            s.pitch = pitch;
            s.volume = level;
            if (delay > 0f) s.PlayDelayed(delay);
            else s.Play();
        }

        /// <summary>Aktueller Effektpegel (für eigene Schleifen-Quellen, z. B. Brummen der Mischstation).</summary>
        public float SfxLevel => GM != null ? Level(false) : 0f;

        /// <summary>Ein Klang der Bank (zufällige Variante) oder null.</summary>
        public AudioClip GetClip(string id) => Clip(id);

        /// <summary>Durchsage auf eigener Quelle (wird nicht von Effekten verdrängt). Gibt die Länge in s zurück.</summary>
        public float PlayAnnounce(string id, float volume)
        {
            var clip = Clip(id);
            if (clip == null || announce == null) return 0f;
            announce.Stop();
            announce.clip = clip;
            announce.volume = Level(false) * volume;
            announce.Play();
            return clip.length;
        }

        DirectorVoice Lines => directorVoice ??= new DirectorVoice(GM.Texts);

        float grumbleUntil;
        /// <summary>Spricht oder grummelt der Direktor gerade hörbar (D234)?</summary>
        public bool DirectorTalking => speech != null && speech.isPlaying || Time.time < grumbleUntil;

        const int MouthWindow = 1024;
        readonly float[] mouthBuf = new float[MouthWindow];
        /// <summary>Wie weit der Mund des Direktors gerade offen ist (0..1, aus der Lautstärke der Aufnahme, D260); −1 = er spricht ohne Aufnahme.</summary>
        public float SpeechMouth()
        {
            if (speech == null || !speech.isPlaying || speech.clip == null) return -1f;
            int at = Mathf.Clamp(speech.timeSamples, 0, Mathf.Max(0, speech.clip.samples - MouthWindow));
            if (!speech.clip.GetData(mouthBuf, at)) return -1f;
            float sum = 0f;
            foreach (float v in mouthBuf) sum += v * v;
            return Mathf.Clamp01(Mathf.Sqrt(sum / MouthWindow) / C.mouthFullRms);
        }

        /// <summary>Länge der Aufnahme zu einem Satz des Direktors in s, 0 = keine vorhanden.</summary>
        public float SpeechLength(string line)
        {
            var clip = Lines.Clip(line);
            return clip != null ? clip.length : 0f;
        }

        /// <summary>
        /// Der Direktor spricht den Satz (ein neuer Satz unterbricht den alten). inHall = er steht oben auf dem Laufsteg,
        /// sonst ohne Raumklang (Szenen, Menüs). Gibt die Länge in s zurück, 0 = keine Aufnahme.
        /// </summary>
        public float SpeakDirector(string line, bool inHall)
        {
            if (speech == null) return 0f;
            speech.Stop();
            var clip = Lines.Clip(line);
            if (clip == null) return 0f;
            if (inHall && directorT != null)
                Configure3D(speech, directorT.position + Vector3.up * 1.6f, C.directorVoiceBlend, 6f, 40f);
            else speech.spatialBlend = 0f;
            speech.clip = clip;
            speech.volume = SpeechLevel;
            speech.Play();
            return clip.length;
        }

        AudioSource inspectorSpeech;
        /// <summary>Spricht der Kommissar gerade hörbar (D244)?</summary>
        public bool InspectorTalking => inspectorSpeech != null && inspectorSpeech.isPlaying;

        /// <summary>Der Kommissar spricht an seinem Platz in der Halle. pitch &gt; 1 = er ist geschrumpft.</summary>
        public void SpeakInspector(string line, Vector3 pos, float pitch)
        {
            var clip = Lines.Clip(line);
            if (inspectorSpeech == null) return;
            inspectorSpeech.Stop();
            if (clip == null)
            {
                // Ohne Aufnahme: leises, hohes Gemurmel
                int n = AudioLogic.GrumbleCount(line, C);
                for (int i = 0; i < n; i++)
                    PlayAt("grumble", pos, pitch * C.inspectorGrumblePitch * Random.Range(0.94f, 1.06f), C.inspectorGrumbleVolume, i * C.grumbleGapSec, false, 0.7f, 4.5f, 28f);
                return;
            }
            Configure3D(inspectorSpeech, pos, C.directorVoiceBlend, 6f, 40f);
            inspectorSpeech.clip = clip;
            inspectorSpeech.pitch = pitch;
            inspectorSpeech.volume = SpeechLevel;
            inspectorSpeech.Play();
        }

        public void StopInspector()
        {
            if (inspectorSpeech != null) inspectorSpeech.Stop();
        }

        public void StopDirector()
        {
            if (speech != null) speech.Stop();
        }

        /// <summary>Während einer Hallen-Durchsage spricht er leiser.</summary>
        float SpeechLevel => Mathf.Clamp01(Level(false) * C.directorVoiceVolume) * (announce.isPlaying ? C.directorVoiceDuck : 1f);

        /// <summary>Laut des Tiers in der Kammer: Muhen (tiefer mit A, wobbelig bei B ≥ 2 / Ultimativ) bzw. Gackern.</summary>
        void AnimalVoice(float delay) => AnimalVoice(delay, 1f, false);

        /// <summary>Laut des Tiers; pitchFactor &gt; 1 und scared = gequältes Muhen bzw. hektisches Gackern (vor der Krise).</summary>
        void AnimalVoice(float delay, float pitchFactor, bool scared)
        {
            if (chamber == null || !chamber.HasLivingAnimal && chamber.State != AnimalState.Enter) return;
            var s = chamber.Stats;
            Vector3 pos = chamber.transform.position + Vector3.up * 1.4f;
            // Mutationen: falsche Stimme (Huhn muht, Kuh gackert), Zusatzköpfe antworten
            var m = GM.Config.mutations;
            bool hen = s.kind == AnimalKind.Hen, wrong = s.mutations.Contains("wrongVoice");
            if (wrong)
            {
                hen = !hen;
                pitchFactor *= hen ? m.wrongCluckPitch : m.wrongMooPitch;
            }
            int heads = s.mutations.Contains("hydra") ? 2 : s.mutations.Contains("twoHeads") || s.mutations.Contains("buttHead") ? 1 : 0;
            for (int i = 1; i <= heads; i++)
                PlayAt(hen ? "cluck" : "moo", pos, pitchFactor * Mathf.Pow(m.echoPitch, i), 0.8f, delay + m.echoDelaySec * i, false, 0.8f, 3.5f, 24f);
            if (hen)
            {
                PlayAt("cluck", pos, pitchFactor, 1f, delay, false, 0.8f, 3.5f, 24f);
                if (scared) PlayAt("cluck", pos, pitchFactor * 1.1f, 1f, delay + 0.18f, false, 0.8f, 3.5f, 24f);
                return;
            }
            float p = AudioLogic.MooPitch(s.dose.A, C) * pitchFactor;
            PlayAt("moo", pos, p, 1f, delay, false, 0.8f, 3.5f, 24f);
            if (scared || AudioLogic.MooWobble(s.dose.B, s.IsUltimate, C)) PlayAt("moo_wobble", pos, p, 1f, delay, false, 0.8f, 3.5f, 24f);
        }

        void Grumble(string text)
        {
            if (SpeakDirector(text, true) > 0f) return;
            float anger = GM.State.anger;
            int n = AudioLogic.GrumbleCount(text, C);
            grumbleUntil = Time.time + n * C.grumbleGapSec;
            bool hasDir = directorT != null;
            Vector3 pos = hasDir ? directorT.position + Vector3.up * 1.6f : Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                float p = AudioLogic.GrumblePitch(anger, Random.value, C);
                float v = AudioLogic.GrumbleVolume(anger, C);
                if (hasDir) PlayAt("grumble", pos, p, v, i * C.grumbleGapSec, false, 0.7f, 4.5f, 28f);
                else Play("grumble", p, v, i * C.grumbleGapSec);
            }
        }

        /// <summary>Eine Silbe des Direktors ohne Raumklang (Eröffnungsszene, D221).</summary>
        public void GrumbleSyllable()
        {
            float anger = GM.State.anger;
            Play("grumble", AudioLogic.GrumblePitch(anger, Random.value, C), AudioLogic.GrumbleVolume(anger, C));
        }

        void OnToastKey(string key)
        {
            var id = AudioLogic.SoundForToast(key, C);
            if (id != null) Play(id, 1f, 1f, id == AudioLogic.Voice ? C.cloneVoiceDelay : 0f);
        }

        void OnMixed(Serum s)
        {
            if (mixingT != null) PlayAt("bubble", mixingT.position + Vector3.up * 1.1f, 1f, 1f, 0f, false, 0.85f, 2f, 16f);
            else Play("bubble");
        }

        void OnSprayed(Color c)
        {
            if (chamber != null) PlayAt("hiss", chamber.transform.position + Vector3.up * 2f, 1f, 1f, 0f, false, 0.8f, 3.5f, 24f);
            else Play("hiss");
        }
        void OnLever(int lever) => Play("click");
        void OnPause(bool paused) => AudioListener.pause = paused;

        void OnUltimate(UltimateSerum u, bool first)
        {
            if (first) Play("fanfare");
        }

        void OnStation(string id)
        {
            // Münzhuhn: Münzklang bei 30 % der Eier (Prototyp)
            if (id == "coinEgg" && Random.value < C.coinEggChance) Play("coin");
        }

        void Update()
        {
            var gm = GM;
            if (gm == null || voices == null) return;
            if (InputReader.MutePressed) GameSettings.Muted = !GameSettings.Muted;

            var dc = DayCycle.Instance;
            bool play = dc != null && dc.Mode == DayMode.Play && !gm.Clock.Paused;
            float dt = gm.Clock.DeltaTime;
            var s = gm.State;

            if (speech.isPlaying) speech.volume = SpeechLevel;

            // Sirene bei INSTABIL, Surren der Zentrifuge, subtile Hallen-Ambience
            Loop(siren, play && chamber != null && chamber.State == AnimalState.Unstable, 1f);
            bool spin = play && s.centrifuge != null && s.centrifuge.spinning;
            Loop(whir, spin, spin ? AudioLogic.WhirPitch(s.centrifuge.rpm, C) : 1f);
            Loop(ambience, play, 1f, 0.22f);
            // Startbildschirm und Eröffnungsszene: Brummen, Lampe, ferne Maschinen (D221)
            Loop(dread, Dread > 0f, 1f, Dread);
            Loop(night, Night > 0f, 1f, Night);
            Loop(menu, dc != null && dc.Mode == DayMode.Intro, 1f, C.menuVolume);
            Loop(menuMusic, dc != null && dc.Mode == DayMode.Intro, 1f, C.menuMusicVolume, true);

            // Lowpass-Filter nur aktivieren, wenn Infektion oder Serum-Rausch läuft (spart DSP beim Drehen, D207)
            if (lowPass != null)
            {
                bool muffled = play && (s.infected || (PlayerSerumEffects.Instance != null && PlayerSerumEffects.Instance.Active));
                float targetHz = muffled ? 1450f : 22000f;
                bool active = muffled || lowPass.cutoffFrequency < 21800f;
                if (lowPass.enabled != active) lowPass.enabled = active;
                if (active)
                    lowPass.cutoffFrequency = Mathf.Lerp(lowPass.cutoffFrequency, targetHz, Mathf.Min(1f, Time.unscaledDeltaTime * 5f));
            }

            if (!play)
            {
                if (gramophoneSrc != null && gramophoneSrc.isPlaying) gramophoneSrc.Pause();
                return;
            }

            // Echte Schellack-Platten räumlich vom Grammophon mit Anlauf- & Ausleier-Effekt (D204)
            if (s.musicLeft > 0f)
            {
                var track = TrackClip(gramTrack);
                if (track != null && gramophoneSrc != null)
                {
                    if (gramophoneSrc.clip != track) gramophoneSrc.clip = track;
                    if (gramSpinUp > 0f) gramSpinUp = Mathf.Max(0f, gramSpinUp - dt);
                    float upK = 1f - gramSpinUp / 0.7f;
                    float pitch = Mathf.Lerp(0.58f, 1f, upK);
                    float volMult = 0.85f;
                    if (s.musicLeft < 2.5f)
                    {
                        float downK = Mathf.Clamp01(s.musicLeft / 2.5f);
                        pitch *= Mathf.Lerp(0.46f, 1f, downK);
                        volMult *= Mathf.Lerp(0.15f, 1f, downK);
                    }
                    float lvl = Level(true) * volMult;
                    if (lvl > 0f)
                    {
                        gramophoneSrc.pitch = pitch;
                        gramophoneSrc.volume = lvl;
                        if (!gramophoneSrc.isPlaying) gramophoneSrc.Play();
                    }
                    else if (gramophoneSrc.isPlaying) gramophoneSrc.Stop();
                }
                else
                {
                    // Fallback auf alte Einzelnoten, falls keine Track-WAVs vorhanden sind
                    beatTimer -= dt;
                    if (beatTimer <= 0f)
                    {
                        beatTimer = C.marchBeatSec;
                        float mp = AudioLogic.MarchPitch(beat++, C);
                        if (gramophoneT != null) PlayAt("march_note", gramophoneT.position + Vector3.up * 1.2f, mp, 1f, 0f, true, 0.85f, 2.5f, 20f);
                        else Play("march_note", mp, 1f, 0f, true);
                    }
                }
            }
            else if (gramophoneSrc != null && gramophoneSrc.isPlaying)
            {
                gramophoneSrc.Pause(); // nächstes Kurbeln spielt dort weiter (D262)
            }

            // Angst vor der Krise: klagt in kurzen Abständen, höher und wackelig (akustische Warnung)
            var f = gm.Config.feel;
            if (chamber != null && chamber.HasLivingAnimal && !chamber.IsUltimate
                && AudioLogic.Distressed(chamber.State == AnimalState.Unstable, chamber.InCrisis, chamber.Stability, f))
            {
                distressTimer -= dt;
                if (distressTimer <= 0f)
                {
                    distressTimer = f.distressIntervalSec;
                    mooTimer = Mathf.Max(mooTimer, f.distressIntervalSec);
                    AnimalVoice(0f, f.distressPitch, true);
                }
            }
            else distressTimer = 0f;

            // Tierlaute alle 9–19 s; die Singende Kuh singt
            mooTimer -= dt;
            if (mooTimer <= 0f && chamber != null && chamber.HasLivingAnimal)
            {
                mooTimer = C.mooEveryMin + Random.value * C.mooEveryRand;
                var st = chamber.Stats;
                if (st.fun != null && st.fun.id == UltimateIds.SingingCow) Play("sing", 1f, 1f, 0f, true);
                else AnimalVoice(0f);
            }
        }

        void Loop(AudioSource src, bool on, float pitch, float volMult = 1f, bool music = false)
        {
            if (src == null || src.clip == null) return;
            float level = Level(music) * volMult;
            if (on && level > 0f)
            {
                src.pitch = pitch;
                src.volume = level;
                if (!src.isPlaying) src.Play();
            }
            else if (src.isPlaying) src.Stop();
        }
    }
}
