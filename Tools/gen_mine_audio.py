# Klang der Mine in Sibirien (D229): Schneesturm und Spitzhacke auf Kohle. Selbst erzeugt, keine Fremdquellen.
# Aufruf: python Tools/gen_mine_audio.py Assets/_Project/Audio/Generated
import sys
import wave
import numpy as np

OUT = sys.argv[1].rstrip("/\\") + "/"
SR = 44100
rng = np.random.default_rng(48)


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


# Sturm: tiefes Rauschen plus zwei pfeifende Bänder, die in Böen an- und abschwellen
n = SR * 18
t = np.arange(n) / SR
gust = 0.55 + 0.45 * np.sin(2 * np.pi * 0.17 * t + 1.0) * np.sin(2 * np.pi * 0.071 * t)
x = band(n, 180, 140) * 0.8 + band(n, 620, 60) * 0.45 * gust ** 2 + band(n, 980, 45) * 0.25 * gust ** 3
x *= 0.5 + 0.5 * gust
x *= np.minimum(1, t / 1.0) * np.minimum(1, (t[-1] - t) / 2.0)
save(x, "blizzard", 0.6)

# Spitzhacke: metallischer Klang plus Bröckeln
n = int(SR * 0.7)
t = np.arange(n) / SR
x = sum(np.sin(2 * np.pi * f * t) * np.exp(-t * d) * a for f, d, a in ((1870, 14, 0.5), (2930, 20, 0.35), (4210, 28, 0.2)))
x += band(n, 900, 700) * np.exp(-t * 16) * 1.2
x += band(n, 2400, 900) * np.exp(-np.abs(t - 0.22) * 14) * 0.18
save(x * np.minimum(1, t * 900), "pickaxe", 0.7)
