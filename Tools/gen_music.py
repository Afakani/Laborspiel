"""Erzeugt die Musikrohlinge mit ACE-Step 1.5 (MIT-Lizenz, laeuft nur lokal; D262).
Aufruf im Ordner von ACE-Step: uv run --no-sync python <Projekt>/Tools/gen_music.py <ACE-Ordner> <Zielordner> [Name ...]
Danach Tools/press_music.py fuer Schleife, Schellack-Klang und Ablage im Spiel."""
import os, shutil, sys

ROOT, OUT, ONLY = sys.argv[1], sys.argv[2], sys.argv[3:]
sys.path.insert(0, ROOT)
CLEAN = ", modern high fidelity studio recording, full frequency range, crisp highs, wide stereo, detailed, professionally mixed, instrumental"
SOFT = ", high fidelity studio recording, warm, natural acoustic instruments, full frequency range, wide stereo, instrumental"
PIECES = {
    # Startbildschirm: langsame, duestere Polka, ruhig statt Action (drei Richtungen zur Auswahl)
    "polka_kneipe": ("slow gloomy polka in a minor key, solo accordion melody, soft tuba oom-pah, upright bass, tired and melancholic, sparse, quiet, "
                     "empty smoky eastern bloc tavern at night, dark humor, memorable simple melody" + SOFT, 76, 75, "D minor", "2"),
    "polka_leierkasten": ("slow creepy polka, old barrel organ and bassoon melody, tuba oom-pah, clarinet, limping rhythm, deadpan, gloomy, slightly comical, "
                          "restrained, minor key, memorable simple melody" + SOFT, 72, 75, "G minor", "2"),
    "polka_labor": ("very slow dark polka, low accordion chords, pizzicato double bass and muted tuba oom-pah, lonely clarinet melody, distant reverb, "
                    "cold empty laboratory, oppressive, calm, minimal, minor key" + SOFT, 66, 75, "C minor", "2"),
    # Platten fuers Grammophon: sauber aufgenommen, das Alte kommt erst in press_music.py dazu
    "marsch": ("pompous soviet military brass band march, snare drum, cymbals, trumpets, trombones, tuba, proud melody" + CLEAN, 112, 90, "B flat major", "4"),
    "walzer": ("melancholic russian waltz, solo accordion, expressive violin, balalaika tremolo, double bass, sad" + CLEAN, 110, 90, "A minor", "3"),
    "ernte": ("frantic cheerful russian folk dance, fast balalaika, accordion, wooden spoons, tambourine, tuba oom-pah, comical" + CLEAN, 150, 90, "G major", "2"),
    "tango": ("sleazy eastern european tango, muted trumpet, violins, piano, accordion, double bass, slightly drunk, darkly funny" + CLEAN, 120, 90, "E minor", "4"),
}

def main():
    # Aeltere Karten (RTX 20xx): float16 laeuft beim Qualitaetsmodell ueber (NaN), bfloat16 rechnet langsamer, aber richtig
    from acestep import gpu_config
    gpu_config.cuda_supports_bfloat16 = lambda *a, **k: True
    from acestep.handler import AceStepHandler
    from acestep.llm_inference import LLMHandler
    from acestep.inference import GenerationConfig, GenerationParams, generate_music
    dit, llm = AceStepHandler(), LLMHandler()
    print(dit.initialize_service(ROOT, "acestep-v15-sft", device="cuda", offload_to_cpu=True, offload_dit_to_cpu=False)[1])
    print(llm.initialize(os.path.join(ROOT, "checkpoints"), "acestep-5Hz-lm-1.7B", backend="pt", device="cuda", offload_to_cpu=True)[1])
    os.makedirs(OUT, exist_ok=True)
    for name, (caption, bpm, sec, key, meter) in PIECES.items():
        if ONLY and name not in ONLY: continue
        p = GenerationParams(caption=caption, lyrics="[Instrumental]", instrumental=True, bpm=bpm, duration=sec, keyscale=key,
                             timesignature=meter, inference_steps=50, guidance_scale=7.0)
        r = generate_music(dit, llm, p, GenerationConfig(batch_size=2, use_random_seed=False, seeds=[1953, 1961], audio_format="wav"), save_dir=OUT)
        print(name, r.success, r.error, flush=True)
        for i, a in enumerate(r.audios): shutil.move(a["path"], os.path.join(OUT, f"{name}_{i}.wav"))

if __name__ == "__main__":
    main()
