# Geräusche für die Nummern der mutierten Tiere (D238): Pups, Boing, Propeller und eine eigene kleine Polka. Selbst erzeugt.
# Aufruf: python Tools/gen_act_audio.py Assets/_Project/Audio/Generated
import sys
import wave
import numpy as np

OUT = sys.argv[1].rstrip("/\\") + "/"
SR = 44100
rng = np.random.default_rng(238)


def save(x, name, peak):
    x = x / np.abs(x).max() * peak
    with wave.open(OUT + name + ".wav", "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((x * 32767).astype("<i2").tobytes())


def smooth(x, n):
    return np.convolve(x, np.ones(n) / n, "same")


def fade(x, a=0.005, b=0.03):
    t = np.arange(len(x)) / SR
    return x * np.minimum(1, t / a) * np.minimum(1, (t[-1] - t) / b)


# Pupse: flatternder Sägezahn mit wackelnder Tonhöhe, kurz, lang und mit fragendem Ende
for i, (sec, f0, f1) in enumerate([(0.45, 105, 70), (0.95, 85, 62), (0.7, 80, 170)]):
    t = np.arange(int(SR * sec)) / SR
    jitter = np.interp(t, np.linspace(0, sec, int(sec * 28) + 2), rng.uniform(0.82, 1.2, int(sec * 28) + 2))
    ph = np.cumsum(np.linspace(f0, f1, len(t)) * jitter) / SR
    x = np.maximum(0, 1 - 3.2 * (ph % 1.0)) - 0.2 + 0.18 * smooth(rng.standard_normal(len(t)), 9)
    save(fade(smooth(x - smooth(x, 1200), 14), 0.008, 0.06), "act_fart_%d" % i, 0.75)

# Boing: Feder, Ton springt hoch und eiert nach
t = np.arange(int(SR * 0.75)) / SR
f = 130 + 260 * (1 - np.exp(-t * 9)) + 60 * np.exp(-t * 3) * np.sin(2 * np.pi * 17 * t)
x = (np.sin(2 * np.pi * np.cumsum(f) / SR) + 0.35 * np.sin(4 * np.pi * np.cumsum(f) / SR)) * np.exp(-t * 5.5)
save(fade(x), "act_boing", 0.6)

# Propeller: zerhacktes Rauschen mit tuckerndem kleinen Motor
t = np.arange(int(SR * 1.7)) / SR
chop = (0.5 + 0.5 * np.sin(2 * np.pi * 15 * t)) ** 3
x = smooth(rng.standard_normal(len(t)), 22) * 2.2 * chop + 0.3 * smooth(np.sign(np.sin(2 * np.pi * (92 * t + 0.4 * np.sin(2 * np.pi * 5 * t)))), 20)
save(fade(x, 0.12, 0.2), "act_propeller", 0.5)

# Polka in Moll, 150 Schläge pro min, 16 Schläge: Tuba auf eins, Akkordeon auf und, Melodie wird am Ende hektisch
beat = 60 / 150
x = np.zeros(int(SR * (16 * beat + 0.3)))


def note(at, midi, sec, vol, kind):
    t = np.arange(int(SR * sec)) / SR
    f = 440 * 2 ** ((midi - 69) / 12)
    if kind == "tuba":
        y = np.sin(2 * np.pi * f * t) + 0.5 * np.sin(4 * np.pi * f * t) + 0.2 * np.sin(6 * np.pi * f * t)
        y *= np.exp(-t * 7)
    else:
        y = sum(smooth(np.sign(np.sin(2 * np.pi * f * d * t)), 7) for d in (1, 1.007)) * 0.5
        y *= 0.75 + 0.25 * np.exp(-t * 14)
    i = int(at * beat * SR)
    y = fade(y, 0.006, 0.03)[: len(x) - i]
    x[i : i + len(y)] += y * vol


chords = [(45, (57, 60, 64)), (45, (57, 60, 64)), (40, (56, 59, 64)), (45, (57, 60, 64))]
for bar in range(4):
    root, chord = chords[bar]
    for b in range(4):
        note(bar * 4 + b, root - (5 if b % 2 else 0), 0.3, 0.55, "tuba")
        for c in chord:
            note(bar * 4 + b + 0.5, c, 0.11, 0.07, "acc")
melody = [(0, 69, 1), (1, 72, .5), (1.5, 71, .5), (2, 69, .5), (2.5, 76, 1.5), (4, 77, .5), (4.5, 76, .5), (5, 74, .5), (5.5, 72, .5), (6, 76, 1), (7, 72, 1),
          (8, 71, .5), (8.5, 74, .5), (9, 71, .5), (9.5, 68, .5), (10, 71, .5), (10.5, 74, .5), (11, 76, 1),
          (12, 81, .25), (12.25, 80, .25), (12.5, 81, .25), (12.75, 76, .25), (13, 77, .25), (13.25, 76, .25), (13.5, 74, .25), (13.75, 71, .25), (14, 69, .5), (14.5, 64, .5), (15, 69, .8)]
for at, midi, dur in melody:
    note(at, midi, dur * beat * 0.92, 0.2, "acc")
save(fade(x, 0.005, 0.1), "act_dance", 0.6)
