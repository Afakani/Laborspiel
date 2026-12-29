# Klang der Stasi-Leute (D231): schwerer Stiefelschritt und tiefes Dröhnen mit Herzschlag als Schleife. Selbst erzeugt.
# Aufruf: python Tools/gen_stasi_audio.py Assets/_Project/Audio/Generated
import sys
import wave
import numpy as np

OUT = sys.argv[1].rstrip("/\\") + "/"
SR = 44100
rng = np.random.default_rng(231)


def band(n, center, width):
    f = np.fft.rfftfreq(n, 1 / SR)
    shape = np.exp(-0.5 * ((f - center) / width) ** 2)
    x = np.fft.irfft(shape * np.exp(2j * np.pi * rng.random(len(f))), n)
    return x / np.abs(x).max()


def save(x, name, peak):
    x = x / np.abs(x).max() * peak
    with wave.open(OUT + name + ".wav", "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((x * 32767).astype("<i2").tobytes())


# Stiefel: dumpfer Schlag, harter Absatz, langer Nachhall der Halle
n = int(SR * 1.1)
t = np.arange(n) / SR
x = np.sin(2 * np.pi * (52 * t + 1.6 * (1 - np.exp(-t * 30)))) * np.exp(-t * 13)
x += band(n, 1500, 700) * np.exp(-t * 55) * 0.55
x += band(n, 2300, 800) * np.exp(-np.abs(t - 0.07) * 90) * 0.22
x += band(n, 260, 150) * np.exp(-t * 4.5) * 0.16
save(x * np.minimum(1, t * 700) * np.minimum(1, (t[-1] - t) / 0.1), "stasi_boot", 0.85)

# Dröhnen: 12 s, alle Frequenzen passen ganzzahlig in die Schleife, Rauschen ist durch die FFT nahtlos
sec = 12
n = SR * sec
t = np.arange(n) / SR
x = np.sin(2 * np.pi * 41 * t) + 0.8 * np.sin(2 * np.pi * (43 + 1 / sec) * t) + 0.35 * np.sin(2 * np.pi * 61.5 * t) * (0.6 + 0.4 * np.sin(2 * np.pi * t / sec))
x += band(n, 130, 45) * 0.7 + band(n, 740, 12) * 0.12 * (0.5 - 0.5 * np.cos(2 * np.pi * t / sec))
beat = t % 1.0
for at, amp in ((0.05, 1.6), (0.33, 1.0)):
    d = beat - at
    x += np.where(d >= 0, np.sin(2 * np.pi * 58 * d) * np.exp(-np.clip(d, 0, 1) * 16), 0) * amp
save(x, "stasi_drone_loop", 0.6)
