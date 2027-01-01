# Klang der Schlachtungskammer (D256): Axthieb mit nassem Klatschen und quietschender Scheibenwischer. Selbst erzeugt.
# Aufruf: python Tools/gen_butcher_audio.py Assets/_Project/Audio/Generated
import sys
import wave
import numpy as np

OUT = sys.argv[1].rstrip("/\\") + "/"
SR = 44100
rng = np.random.default_rng(256)


def band(n, center, width):
    f = np.fft.rfftfreq(n, 1 / SR)
    x = np.fft.irfft(np.exp(-0.5 * ((f - center) / width) ** 2) * np.exp(2j * np.pi * rng.random(len(f))), n)
    return x / np.abs(x).max()


def save(x, name, peak):
    x = x / np.abs(x).max() * peak
    with wave.open(OUT + name + ".wav", "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((x * 32767).astype("<i2").tobytes())


# Hieb: tiefer Schlag in Holz, metallisches Nachsingen, nasses Klatschen kurz danach
n = int(SR * 1.0)
t = np.arange(n) / SR
x = np.sin(2 * np.pi * (62 * t + 2.2 * (1 - np.exp(-t * 35)))) * np.exp(-t * 11)
x += band(n, 900, 500) * np.exp(-t * 60) * 0.8
for f, a in ((1870, 0.10), (2935, 0.07), (4410, 0.04)):
    x += np.sin(2 * np.pi * f * t) * np.exp(-t * 9) * a
late = np.clip(t - 0.045, 0, None)
x += band(n, 650, 380) * np.where(t > 0.045, np.exp(-late * 16), 0) * (0.55 + 0.45 * np.sin(2 * np.pi * 23 * t)) * 0.6
save(x * np.minimum(1, t * 900) * np.minimum(1, (t[-1] - t) / 0.1), "butcher_chop", 0.9)

# Wischer: Gummi quietscht über Glas, Tonhöhe rutscht hoch und wieder herunter
n = int(SR * 0.68)
t = np.arange(n) / SR
k = t / t[-1]
pitch = 620 + 420 * np.sin(np.pi * k) + 35 * np.sin(2 * np.pi * 31 * t)
ph = 2 * np.pi * np.cumsum(pitch) / SR
x = (np.sin(ph) + 0.45 * np.sin(2 * ph) + 0.25 * np.sin(3 * ph)) * (0.55 + 0.45 * np.sign(np.sin(2 * np.pi * 46 * t)) * 0.4)
x = x * 0.5 + band(n, 2600, 1100) * 0.25
save(x * np.sin(np.pi * k) ** 0.6, "wiper", 0.5)
