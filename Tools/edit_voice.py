"""Macht aus eigenen Aufnahmen die Stimme des Direktors (D260).

Aufruf: python Tools/edit_voice.py <Ordner mit Aufnahmen> [Zielordner]
Die Dateien heissen wie in Docs/Kommissar_Sprechliste.md. Jede wird zugeschnitten, tiefer und
koerperlicher gemacht (Tonhoehe und Klangfarbe getrennt verschoben, damit man den Sprecher nicht
erkennt), bei lauten Saetzen angeraut und auf gleiche Lautstaerke gebracht. Braucht numpy und av.
"""
import glob, os, sys, wave
import av
import numpy as np

SR = 44100
PITCH = 0.72      # Tonhoehe (1 = wie gesprochen)
FORMANT = 0.93    # Klangfarbe: kleiner = groesserer Koerper (unter 0.9 leidet die Verstaendlichkeit)
SPEED = 0.97      # etwas behaebiger
INTONATION = 1.15 # Satzmelodie staerker als gesprochen
LOUD_DB = -17.0   # Ziellautstaerke der Sprache
PEAK = 0.89

def load(path):
    c = av.open(path)
    r = av.AudioResampler(format='fltp', layout='mono', rate=SR)
    a = [g.to_ndarray()[0] for f in c.decode(c.streams.audio[0]) for g in r.resample(f)]
    a += [g.to_ndarray()[0] for g in r.resample(None)]
    return np.concatenate(a).astype(float)

def levels(x, hop=441):
    n = len(x) // hop
    return 20 * np.log10(np.sqrt((x[:n * hop].reshape(n, hop) ** 2).mean(1)) + 1e-9)

def trim(x):
    e = levels(x)
    on = np.where(e > max(e.max() - 38, -52))[0]
    a, b = max(0, on[0] * 441 - int(.05 * SR)), min(len(x), (on[-1] + 1) * 441 + int(.12 * SR))
    y = x[a:b].copy()
    k = int(.012 * SR)
    y[:k] *= np.linspace(0, 1, k)
    y[-4 * k:] *= np.linspace(1, 0, 4 * k)
    return y

def track(x, hop=220):
    """Grundton je 5 ms, 0 = stimmlos. Oktavfehler glaettet ein Median."""
    n = 2048
    p = np.pad(x, n // 2)
    f = np.zeros(len(x) // hop + 1)
    lo, hi = SR // 420, SR // 70
    w = np.hanning(n)
    norm = np.fft.irfft(np.abs(np.fft.rfft(w, 2 * n)) ** 2)[:n]
    for i in range(len(f)):
        s = p[i * hop:i * hop + n]
        if len(s) < n or np.sqrt((s ** 2).mean()) < .006: continue
        ac = np.fft.irfft(np.abs(np.fft.rfft((s - s.mean()) * w, 2 * n)) ** 2)[:n] / np.maximum(norm / norm[0], .05)
        seg = ac[lo:hi] / ac[0]
        best = seg.max()
        if best < .5: continue
        pk = [k for k in range(1, len(seg) - 1) if seg[k] >= seg[k - 1] and seg[k] >= seg[k + 1] and seg[k] > .88 * best]
        f[i] = SR / (lo + (pk[0] if pk else seg.argmax()))
    g = f.copy()
    for i in range(len(f)):
        v = f[max(0, i - 5):i + 6]; v = v[v > 0]
        if f[i] > 0 and len(v) > 2:
            m = np.median(v)
            g[i] = f[i] if .75 < f[i] / m < 1.33 else m
    return g, hop

def psola(x, ratio, stretch):
    """Tonhoehe * ratio und Laenge * stretch, die Klangfarbe bleibt."""
    f, hop = track(x)
    voiced = f[f > 0]
    mid = np.exp(np.log(voiced).mean()) if len(voiced) else 120.
    at = lambda t: f[min(len(f) - 1, int(t / hop))]
    marks, t = [], 0
    while t < len(x):
        v = at(t); T = int(SR / v) if v > 0 else 220
        if v > 0:
            a = max(0, t - T // 3); b = min(len(x), t + T // 3 + 1)
            t = a + int(x[a:b].argmax())
            if marks and t <= marks[-1] + T // 3: t = marks[-1] + T
        marks.append(t); t += T
    marks = np.array([m for m in marks if m < len(x)])
    out = np.zeros(int(len(x) * stretch) + 4000); win = np.zeros(len(out)) + 1e-9
    to = 0.
    while to < len(x) * stretch:
        src = to / stretch
        m = marks[np.abs(marks - src).argmin()]; v = at(m)
        T = int(SR / v) if v > 0 else 220
        h = np.hanning(2 * T + 1)
        a, b = m - T, m + T + 1
        seg = np.pad(x[max(0, a):min(len(x), b)], (max(0, -a), max(0, b - len(x)))) * h
        o = int(to) - T; s0 = max(0, -o); e0 = min(len(seg), len(out) - o)
        out[o + s0:o + e0] += seg[s0:e0]; win[o + s0:o + e0] += h[s0:e0]
        to += T / (ratio * (v / mid) ** (INTONATION - 1)) if v > 0 else T
    return (out / np.maximum(win, .5))[:int(len(x) * stretch)]

def resample(x, ratio):
    """Langsamer abspielen: Tonhoehe und Klangfarbe * ratio."""
    n = int(len(x) / ratio)
    X = np.fft.rfft(x); Y = np.zeros(n // 2 + 1, complex); k = min(len(X), len(Y)); Y[:k] = X[:k]
    return np.fft.irfft(Y, n) * n / len(x)

def eq(x, curve):
    f = np.fft.rfftfreq(len(x), 1 / SR)
    return np.fft.irfft(np.fft.rfft(x) * 10 ** (np.interp(np.log10(f + 1), [np.log10(a + 1) for a, _ in curve], [b for _, b in curve]) / 20), len(x))

def speech_rms(x):
    e = levels(x)
    return 10 * np.log10(np.mean(10 ** (e[e > e.max() - 25] / 10)))

def edit(x, angry):
    y = trim(x)
    y = resample(y, FORMANT)
    y = psola(y, PITCH / FORMANT, FORMANT / SPEED)
    y = eq(y, [(0, -40), (55, -12), (90, 2), (220, 2.5), (600, -1), (1800, 0), (3200, 2.5), (7000, 0), (11000, -6), (22050, -20)])
    y *= 10 ** ((LOUD_DB - speech_rms(y)) / 20)
    # Saettigung: laute Saetze klingen heiser gebruellt
    d = 1.2 + 0.8 * angry
    wet = np.tanh(y * d * 2 + .12 * angry) - np.tanh(.12 * angry)
    wet *= np.sqrt((y ** 2).mean() / (wet ** 2).mean())
    y = y * (1 - .35 * angry) + wet * .35 * angry
    y = eq(y, [(0, -60), (50, -12), (90, 0), (22050, 0)])
    y *= 10 ** ((LOUD_DB + 2 * angry - speech_rms(y)) / 20)
    # nur Spitzen ueber 0.6 weich begrenzen
    a = np.abs(y); y = np.where(a > .6, np.sign(y) * (.6 + (PEAK - .6) * np.tanh((a - .6) / (PEAK - .6))), y)
    k = int(.03 * SR); y[-k:] *= np.linspace(1, 0, k); y[:200] *= np.linspace(0, 1, 200)
    return y

def save(path, x):
    with wave.open(path, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((np.clip(x, -1, 1) * 32767).astype('<i2').tobytes())

if __name__ == '__main__':
    src = sys.argv[1]
    dst = sys.argv[2] if len(sys.argv) > 2 else os.path.join(os.path.dirname(os.path.abspath(__file__)), '../Assets/_Project/Resources/Kommissar/Eigene')
    os.makedirs(dst, exist_ok=True)
    for p in sorted(q for e in ('m4a', 'wav', 'mp3', 'ogg') for q in glob.glob(os.path.join(src, 'director-*.' + e))):
        name = os.path.splitext(os.path.basename(p))[0]
        tier = name.split('-')[2]
        angry = {'1': .35, '2': 1.}.get(tier, 0.) if name.split('-')[1] != 'met' else 0.
        x = load(p); y = edit(x, angry)
        save(os.path.join(dst, name + '.wav'), y)
        fa, fb = track(trim(x))[0], track(y)[0]
        print(f"{name:22} {len(trim(x)) / SR:.2f}s -> {len(y) / SR:.2f}s  Grundton {np.median(fa[fa > 0]):.0f} -> {np.median(fb[fb > 0]):.0f} Hz  laut {speech_rms(y):.1f} dB  Spitze {abs(y).max():.2f}")
