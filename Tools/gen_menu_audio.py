# Klang des Startbildschirms (D221): tiefes Brummen, Surren der Lampe und ferne Maschinen als nahtlose Schleife,
# dazu das kurze Knistern, wenn die Lampe absackt. Selbst erzeugt, keine Fremdquellen.
# Aufruf: python Tools/gen_menu_audio.py Assets/_Project/Audio/Generated
import sys
import wave
import numpy as np

OUT = sys.argv[1].rstrip("/\\") + "/"
SR = 44100
SEC = 16
rng = np.random.default_rng(12)
n = SR * SEC
t = np.arange(n) / SR


def sine(hz, phase=0.0):
    """Ganze Zahl von Perioden in der Schleife, damit sie nahtlos bleibt."""
    return np.sin(2 * np.pi * (round(hz * SEC) / SEC) * t + phase)


def noise(center, width):
    """Rauschen um eine Frequenz; über die FFT erzeugt und dadurch von selbst nahtlos."""
    f = np.fft.rfftfreq(n, 1 / SR)
    shape = np.exp(-0.5 * ((f - center) / width) ** 2)
    x = np.fft.irfft(shape * np.exp(2j * np.pi * rng.random(len(f))), n)
    return x / np.abs(x).max()


def place(buf, at, hit):
    """Einzelklang mit Umlauf über das Schleifenende."""
    np.add.at(buf, (int(at * SR) + np.arange(len(hit))) % n, hit)


def save(x, name, peak):
    x = x / np.abs(x).max() * peak
    with wave.open(OUT + name + ".wav", "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((x * 32767).astype("<i2").tobytes())


swell = 0.7 + 0.3 * sine(1 / 8)
drone = (0.5 * sine(41) + 0.45 * sine(55) + 0.4 * sine(55.5) + 0.22 * sine(82.5) + 0.12 * sine(110.25)) * swell
rumble = 0.35 * noise(120, 60) * (0.75 + 0.25 * sine(3 / 16, 1.0))
buzz = sum(sine(100 * k, k) / k for k in (1, 2, 3, 5, 7, 9, 13)) * 0.05 * (0.8 + 0.2 * noise(4, 2))

far = np.zeros(n)
tt = np.arange(int(SR * 1.4)) / SR
thud = np.sin(2 * np.pi * (62 * tt + 10 * (1 - np.exp(-tt * 18)))) * np.exp(-tt * 5) * np.minimum(1, tt * 120)
for i in range(8):
    place(far, i * 2.0, thud * (0.55 if i % 2 else 0.8))
tc = np.arange(int(SR * 3)) / SR
clank = sum(np.sin(2 * np.pi * f * tc) * np.exp(-tc * d) for f, d in ((311, 2.2), (467, 2.8), (733, 4.0))) * np.minimum(1, tc * 60)
for at, v in ((5.3, 0.10), (12.6, 0.07)):
    for echo in range(4):
        place(far, at + echo * 0.31, clank * v * 0.55 ** echo)

save(drone + rumble + buzz + far, "menu_loop", 0.6)

tl = np.arange(int(SR * 0.45)) / SR
gate = np.repeat(rng.random(30) > 0.45, len(tl) // 30 + 1)[: len(tl)]
zap = np.sign(np.sin(2 * np.pi * 100 * tl)) * 0.5 + rng.normal(0, 0.35, len(tl))
zap = np.convolve(zap * gate * np.sin(np.pi * tl / tl[-1]), np.ones(5) / 5, "same")
save(zap, "lamp_dip", 0.3)
