"""Macht aus den ACE-Step-Rohlingen Spielmusik (D262): nahtlose Schleife und gleiche Lautstaerke. Startmusik bleibt
Stereo und unbeschnitten, Platten (gram_track_*) werden mono und bekommen einen dezenten Schellack-Klang. Aufruf:
python Tools/press_music.py <Rohlinge> <Zielordner> name=datei.wav [name=datei.wav ...]"""
import os, subprocess, sys
import numpy as np, imageio_ffmpeg

SR = 48000
FF = imageio_ffmpeg.get_ffmpeg_exe()
RMS_DB = -17          # so laut wie die alten Platten

def load(path, ch=1):
    """Ergebnis: Proben x Kanaele."""
    raw = subprocess.run([FF, "-v", "error", "-i", path, "-f", "f32le", "-ac", str(ch), "-ar", str(SR), "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, "<f4").astype(float).reshape(-1, ch)

def band(x, lo, hi):
    f = np.fft.rfftfreq(len(x), 1 / SR) + 1e-9
    g = 1 / (1 + (lo / f) ** 4) / (1 + (f / hi) ** 6)
    return np.fft.irfft(np.fft.rfft(x, axis=0) * g[:, None], len(x), axis=0)

def tame_bass(x):
    """Dröhnenden Bass um rund 5 dB senken, sonst verschwindet die Melodie auf kleinen Boxen."""
    f = np.fft.rfftfreq(len(x), 1 / SR) + 1e-9
    g = (1 - .45 / (1 + (f / 140) ** 2)) / (1 + (32 / f) ** 4)
    return np.fft.irfft(np.fft.rfft(x, axis=0) * g[:, None], len(x), axis=0)

def trim(x):
    w = SR // 5; n = len(x) // w; e = np.sqrt((x[:n * w].reshape(n, -1) ** 2).mean(1)); on = np.where(e > e.max() * .08)[0]
    return x[on[0] * w:(on[-1] + 1) * w]

def loop(x, sec):
    """Ende weich in den Anfang blenden."""
    n = int(SR * sec); k = np.linspace(0, 1, n)[:, None]; y = x[:-n].copy()
    y[:n] = x[:n] * np.sqrt(k) + x[-n:] * np.sqrt(1 - k)
    return y

def shellac(x, rng):
    t = np.arange(len(x)) / SR; T = 60 / 78
    warp = t + .0007 * np.sin(2 * np.pi * t / T) / (2 * np.pi / T) * 2
    x = np.interp(warp, t, x[:, 0]); x = band(x[:, None], 110, 7500)[:, 0]; x = x / np.sqrt((x ** 2).mean())
    crackle = np.zeros(len(x))
    for a in rng.integers(0, len(x) - 200, int(len(x) / SR * 6)):
        m = rng.integers(6, 40); crackle[a:a + m] += rng.normal(0, 1, m) * np.exp(-np.arange(m) / (m / 4)) * rng.exponential(.12)
    noise = band((crackle + rng.normal(0, .012, len(x)))[:, None], 500, 9000)[:, 0]
    return (x + noise)[:, None]

def main():
    src, out = sys.argv[1:3]
    for i, a in enumerate(sys.argv[3:]):
        name, file = a.split("="); record = name.startswith("gram_track")
        x = loop(trim(load(os.path.join(src, file), 1 if record else 2)), 1.5 if record else 4)
        x = shellac(x, np.random.default_rng(78 + i)) if record else tame_bass(x)
        x = x / np.sqrt((x ** 2).mean()) * 10 ** (RMS_DB / 20)
        over = np.abs(x) > .7          # nur einzelne Spitzen weich abfangen
        x[over] = np.sign(x[over]) * (.7 + .28 * np.tanh((np.abs(x[over]) - .7) / .28))
        subprocess.run([FF, "-y", "-v", "error", "-f", "f32le", "-ar", str(SR), "-ac", str(x.shape[1]), "-i", "-", "-c:a", "libvorbis", "-q:a", "8",
                        os.path.join(out, name + ".ogg")], input=x.astype("<f4").tobytes(), check=True)
        print(name, round(len(x) / SR, 1), "s, Spitzen abgefangen", f"{over.mean():.3%}")

if __name__ == "__main__":
    main()
