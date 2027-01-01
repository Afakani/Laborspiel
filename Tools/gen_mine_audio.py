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


# ---------- Nachtwald und Stollen (D263) ----------

def reverb(x, sec, seed, tone=1800):
    """Hall aus abklingendem, gedämpftem Rauschen."""
    m = int(SR * sec)
    r = np.random.default_rng(seed).normal(size=m) * np.exp(-np.arange(m) / SR * 5 / sec)
    f = np.fft.rfftfreq(m, 1 / SR)
    r = np.fft.irfft(np.fft.rfft(r) / (1 + (f / tone) ** 2), m)
    size = len(x) + m
    wet = np.fft.irfft(np.fft.rfft(x, size) * np.fft.rfft(r, size), size)
    dry = np.pad(x / np.abs(x).max(), (0, m))
    return dry * 0.45 + wet / np.abs(wet).max() * 0.8


def glide(points, n):
    """Tonhöhe aus Stützpunkten (Zeitanteil, Hz) als fortlaufende Phase."""
    f = np.interp(np.linspace(0, 1, n), [p[0] for p in points], [p[1] for p in points])
    return 2 * np.pi * np.cumsum(f) / SR


# Nachtwind als nahtlose Schleife: Rauschen ist periodisch, die Böen haben ganze Schwingungen
n = SR * 24
t = np.arange(n) / SR
gust = 0.5 + 0.5 * np.sin(2 * np.pi * 3 / 24 * t) * np.sin(2 * np.pi * 2 / 24 * t + 0.7)
x = band(n, 110, 70) * 0.9 + band(n, 430, 35) * 0.5 * gust ** 2 + band(n, 660, 25) * 0.3 * gust ** 4
x += np.sin(2 * np.pi * 36 * t) * 0.16 + np.sin(2 * np.pi * 37.5 * t) * 0.14
save(x * (0.55 + 0.45 * gust), "mine_night_loop", 0.5)

# Fernes Heulen, zwei Tiere leicht gegeneinander
def howl(points, sec):
    m = int(SR * sec)
    u = np.linspace(0, 1, m)
    p = glide(points, m) + 0.25 * np.sin(2 * np.pi * 5.2 * u * sec) * u
    return (np.sin(p) + 0.35 * np.sin(2 * p) + 0.12 * np.sin(3 * p)) * np.sin(np.pi * u) ** 0.7

a = howl([(0, 250), (0.18, 430), (0.6, 455), (1, 300)], 3.6)
b = howl([(0, 220), (0.25, 385), (0.7, 372), (1, 240)], 3.2)
x = np.zeros(int(SR * 5))
x[:len(a)] += a
x[int(SR * 1.5):int(SR * 1.5) + len(b)] += b * 0.6
save(reverb(x, 2.5, 1, 900), "mine_howl", 0.5)

# Knackender Ast
n = int(SR * 0.5)
t = np.arange(n) / SR
x = sum(band(n, c, c * 0.5) * np.where(t >= d, np.exp(-(t - d) * 90), 0) * v for c, d, v in ((1500, 0.0, 1), (900, 0.05, 0.6), (2300, 0.13, 0.5), (700, 0.2, 0.35)))
save(reverb(x, 0.7, 2, 2500), "mine_twig", 0.6)

# Ächzendes Holz: Ruckgleiten durch Resonanzen
n = int(SR * 2.4)
rate = np.interp(np.linspace(0, 1, n), [0, 0.3, 0.7, 1], [70, 38, 52, 20]) * (1 + 0.1 * band(n, 6, 4))
phase = np.cumsum(rate) / SR
x = np.zeros(n)
x[np.flatnonzero(np.diff(np.floor(phase)) > 0)] = 1
k = np.arange(int(SR * 0.08)) / SR
body = sum(np.sin(2 * np.pi * f * k) * np.exp(-k * d) for f, d in ((230, 60), (410, 70), (760, 90), (1180, 130)))
x = np.convolve(x, body)[:n] * np.sin(np.pi * np.linspace(0, 1, n)) ** 0.6
save(reverb(x, 1.6, 4, 1500), "mine_creak", 0.55)

# Tropfen
n = int(SR * 0.16)
t = np.arange(n) / SR
save(reverb(np.sin(glide([(0, 800), (1, 1900)], n)) * np.exp(-t * 32), 1.8, 5, 3000), "mine_drip", 0.4)
