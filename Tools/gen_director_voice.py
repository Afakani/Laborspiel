# Spricht alle Sätze des Direktors (Kommissars) aus Texte_de.json als WAV und schreibt die Sprechliste für eigene Aufnahmen (D234).
# Stimme: Piper-Modell „Thorsten emotional“ (Aufnahmen CC0) über das Python-Paket piper-tts (nur Werkzeug), danach tiefer, rauer und mit etwas Hall.
# Dateiname = Textpfad mit Bindestrichen, z. B. director.shouts[0][1] -> director-shouts-0-1.wav
# Eigene Aufnahmen liegen unter Resources/Kommissar/Eigene und werden hier nie angefasst.
# Aufruf: python Tools/gen_director_voice.py <Modellordner> [nur Dateinamen, die damit anfangen]
import io, json, os, re, sys, wave

import numpy as np
from piper_tts import PiperVoice
from piper_tts.config import SynthesisConfig

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
OUT = os.path.join(ROOT, 'Assets', '_Project', 'Resources', 'Kommissar')
LIST = os.path.join(ROOT, 'Docs', 'Kommissar_Sprechliste.md')
TEXTS = json.load(io.open(os.path.join(ROOT, 'Assets', '_Project', 'Data', 'Json', 'Texte_de.json'), encoding='utf-8'))
MODEL = sys.argv[1]
ONLY = sys.argv[2] if len(sys.argv) > 2 else ''

EMOTIONS = {'belustigt': 0, 'wütend': 1, 'angewidert': 2, 'betrunken': 3, 'normal': 4, 'müde': 5, 'überrascht': 6, 'flüsternd': 7, 'kommissar': 4}
# Stimmung nach Anfang des Dateinamens (der längste Treffer gilt); GROSS geschriebene Sätze sind immer wütend
MOODS = {
    '': 'normal', 'director-shouts-1': 'angewidert', 'director-idle-1': 'angewidert', 'director-start-1': 'angewidert',
    'director-start-2': 'wütend', 'director-fail-1': 'wütend', 'director-fail-2': 'wütend', 'director-boom-0': 'überrascht',
    'director-met-0': 'belustigt', 'director-met-2': 'angewidert', 'director-unstable': 'überrascht', 'director-inspect': 'überrascht',
    'director-ult': 'überrascht', 'director-stop': 'müde', 'director-passed': 'flüsternd', 'director-fun': 'überrascht',
    'director-caviar': 'betrunken', 'director-mutations': 'überrascht', 'director-mutations-arms': 'belustigt', 'director-mutations-breakdance': 'wütend', 'director-mutations-bounce': 'belustigt', 'director-mutations-kasatschok': 'betrunken', 'director-mutations-long': 'belustigt', 'director-deskThanks': 'betrunken', 'director-deskShout': 'wütend', 'director-record': 'belustigt',
    'director-gramophone': 'betrunken', 'director-collapse': 'angewidert', 'siberia-mine-director': 'belustigt', 'siberia-director': 'überrascht',
    'director-threat': 'wütend', 'director-throwing': 'wütend', 'director-idle-2': 'wütend', 'director-wish': 'belustigt', 'director-wishDone': 'betrunken', 'director-wishMissed': 'angewidert',
    'director-tourUnstable': 'überrascht', 'director-tourContaminated': 'angewidert', 'director-tourBelt': 'angewidert', 'director-tourAt': 'belustigt',
    'director-moscow': 'überrascht', 'director-napWoken': 'überrascht', 'director-spiceEat': 'betrunken', 'director-spiceCaught': 'wütend', 'director-spiceOver': 'müde',
    'director-quarrel': 'wütend', 'director-spiced': 'überrascht', 'director-spiced-muscles': 'belustigt',
    # Der Kommissar der Parteikontrolle (inspector-*) spricht höher, langsam und überhöflich
    'inspector': 'kommissar',
    'ui-wardrobe': 'belustigt', 'ui-intro-lines-3': 'angewidert',
}
# (Halbton-Faktor, Tempo, Verzerrung) je Stimmung
SOUND = {'wütend': (0.9, 1.08, 2.6), 'flüsternd': (0.94, 1.0, 1.0), 'betrunken': (0.85, 0.98, 1.4), 'kommissar': (1.12, 0.9, 1.05)}
DEFAULT_SOUND = (0.86, 1.06, 1.5)


def collect():
    """Alle Sätze, die der Direktor sagt: (Dateiname, Text)."""
    out = []

    def walk(o, key):
        if isinstance(o, dict):
            for k, v in o.items():
                if not k.startswith('_'):
                    walk(v, key + '-' + k)
        elif isinstance(o, list):
            for i, v in enumerate(o):
                walk(v, key + '-' + str(i))
        elif isinstance(o, str) and re.search('[A-Za-zÄÖÜäöü]', o):
            out.append((key, o))

    for k, v in TEXTS['director'].items():
        if k != 'tutorial' and not k.startswith('_'):
            walk(v, 'director-' + k)
    for k, v in TEXTS['inspector'].items():
        if k == 'questions':
            # Die Antworten gibt der Spieler, nur die Frage wird gesprochen
            for i, s in v.items():
                walk(s['ask'], 'inspector-questions-%s-ask' % i)
        else:
            walk(v, 'inspector-' + k)
    for i, s in enumerate(TEXTS['ui']['tutorial']['steps']):
        if s.get('say'):
            walk(s['say'], 'ui-tutorial-steps-%d-say' % i)
    walk(TEXTS['ui']['intro']['lines'], 'ui-intro-lines')
    walk(TEXTS['ui']['directorPunch']['lines'], 'ui-directorPunch-lines')
    for part, v in TEXTS['ui']['wardrobe']['parts'].items():
        walk(v['comments'], 'ui-wardrobe-parts-%s-comments' % part)
    for k in ('director', 'directorRage'):
        walk(TEXTS['siberia'][k], 'siberia-' + k)
    walk(TEXTS['siberia']['mine']['director'], 'siberia-mine-director')
    return out


def mood(key, text):
    letters = [c for c in text if c.isalpha()]
    if sum(c.isupper() for c in letters) > 0.7 * len(letters):
        return 'wütend'
    return MOODS[max((m for m in MOODS if key.startswith(m)), key=len)]


def spoken(key, text):
    """Gesprochene Fassung: eigene Fassung aus voice.spoken (z. B. ohne wechselnde Zahlen), GROSS wird normal geschrieben."""
    text = TEXTS['voice']['spoken'].get(key, text)
    text = re.sub(r'\b[A-ZÄÖÜ]{2,}\b', lambda m: m.group(0).capitalize(), text)
    text = re.sub(r'([!?])[!?]+', r'\1', text)
    return re.sub(r'\s*…\s*', ', ', text).strip(' ,').replace(' – ', ', ')


def shape(x, sr, m):
    pitch, _, drive = SOUND.get(m, DEFAULT_SOUND)
    # Stille am Rand weg, tiefer (Umtasten), rauer, kurzer Raumhall
    loud = np.where(np.abs(x) > 0.02 * np.max(np.abs(x)))[0]
    x = x[max(0, loud[0] - sr // 50):loud[-1] + sr // 12]
    n = int(len(x) / pitch)
    x = np.interp(np.arange(n) * pitch, np.arange(len(x)), x)
    x = x / np.max(np.abs(x))
    x = np.tanh(x * drive) / np.tanh(drive)
    y = np.concatenate([x, np.zeros(int(sr * 0.25))])
    for delay, gain in ((0.045, 0.14), (0.11, 0.07)):
        d = int(sr * delay)
        y[d:d + len(x)] += x * gain
    return y / np.max(np.abs(y)) * 0.89


def main():
    onnx = [f for f in os.listdir(MODEL) if f.endswith('.onnx')][0]
    voice = PiperVoice.load(os.path.join(MODEL, onnx))
    sr = voice.config.sample_rate
    lines = collect()
    os.makedirs(os.path.join(OUT, 'Eigene'), exist_ok=True)
    total = 0.0
    for key, text in lines:
        if not key.startswith(ONLY):
            continue
        m = mood(key, text)
        cfg = SynthesisConfig(speaker_id=EMOTIONS[m], length_scale=1.0 / SOUND.get(m, DEFAULT_SOUND)[1], noise_scale=0.5, noise_w_scale=0.333)
        gap = np.zeros(int(sr * 0.22))
        parts = [np.concatenate([c.audio_float_array.astype(np.float64), gap]) for c in voice.synthesize(spoken(key, text), cfg)]
        y = shape(np.concatenate(parts), sr, m)
        with wave.open(os.path.join(OUT, key + '.wav'), 'wb') as w:
            w.setnchannels(1)
            w.setsampwidth(2)
            w.setframerate(sr)
            w.writeframes((y * 32767).astype(np.int16).tobytes())
        sec = len(y) / sr
        total += sec
        if not 0.5 < sec < 16 or sec / len(text) > 0.16 or sec / len(text) < 0.035:
            print('auffällig:', key, round(sec, 1), 's', len(text), 'Zeichen')
    with io.open(LIST, 'w', encoding='utf-8', newline='\n') as f:
        f.write('# Sprechliste für den Kommissar\n\nErzeugt von `Tools/gen_director_voice.py`. So gibst du Direktor (director-…) und Kommissar (inspector-…) deine Stimme:\n\n'
                '1. Satz aufnehmen (WAV, MP3 oder OGG).\n2. Datei genau so nennen wie in der Spalte „Datei“ (Endung egal).\n'
                '3. In den Ordner `Assets/_Project/Resources/Kommissar/Eigene` legen.\n\nSoll deine Stimme unkenntlich werden: `python Tools/edit_voice.py <Ordner mit Aufnahmen>` schneidet, verfremdet und legt die Dateien selbst ab.\n\nMehr ist nicht nötig. Fehlt eine Aufnahme, brummt die Figur nur und der Untertitel erscheint.\n\n'
                '| Datei | Stimmung | Satz |\n|---|---|---|\n')
        for key, text in lines:
            f.write('| `%s` | %s | %s |\n' % (key, mood(key, text), TEXTS['voice']['spoken'].get(key, text)))
    print(len(lines), 'Sätze,', round(total), 's gesprochen')


main()
