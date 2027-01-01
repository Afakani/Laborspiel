"""Zeichnet das Logbuch (D261): aufgeschlagenes altes Heft, Tuscheskizzen von Kuh, Huhn und Euter,
Unterstreichung, Klebestreifen und Tintenklecks. Masse in Oberflaechen-Einheiten (1720 x 960).
Die Zeilen liegen fest: erste Linie RULE0, Abstand RULE. LogbookPanel schreibt genau darauf."""
import math, os
import numpy as np
from PIL import Image, ImageDraw, ImageFont

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../Assets/_Project/Art/Textures/LookDev')
K = 1.2
W, H = int(1720 * K), int(960 * K)
RULE0, RULE = 126, 36
rng = np.random.default_rng(1953)

def noise(w, h, cell, seed):
    r = np.random.default_rng(seed)
    g = Image.fromarray((r.random((h // cell + 3, w // cell + 3)) * 255).astype('uint8'))
    return np.asarray(g.resize((w, h), Image.BICUBIC)).astype(float) / 255 - .5

def spread():
    px = lambda v: int(round(v * K))
    # Einband: braunes Kunstleder, abgestossene Kanten
    base = np.zeros((H, W, 3)) + np.array([74, 44, 30])
    base += (noise(W, H, 3, 1) * 26 + noise(W, H, 60, 2) * 30)[..., None]
    yy, xx = np.mgrid[0:H, 0:W]
    edge = np.minimum.reduce([xx, yy, W - 1 - xx, H - 1 - yy])
    base += (np.clip(1 - edge / 9, 0, 1) * (40 + 60 * noise(W, H, 14, 3)))[..., None]
    img = Image.fromarray(np.clip(base, 0, 255).astype('uint8'))
    # Seitenstapel: leicht versetzte Blaetter, unregelmaessige Raender
    d = ImageDraw.Draw(img)
    for i in range(6, -1, -1):
        c = 176 + 8 * (6 - i) + int(rng.integers(-5, 5))
        for side in (0, 1):
            a, b = (20 + 3 * (6 - i) - 2, 858) if side == 0 else (862, 1700 - 3 * (6 - i) + 2)
            top, bot = 20 + rng.integers(0, 3), 942 - rng.integers(0, 3)
            pts = [(px(a), px(top)), (px(b), px(top + 1)), (px(b), px(bot)), (px(a), px(bot + rng.integers(-2, 2)))]
            d.polygon(pts, fill=(c, c - 14, c - 48), outline=(120, 100, 70))
    a = np.asarray(img).astype(float)
    # Papier: vergilbt, fleckig, Fasern
    L, R, T, B = px(38), px(1682), px(22), px(940)
    page = np.zeros((H, W, 3)) + np.array([224, 208, 168])
    page += noise(W, H, 220, 4)[..., None] * np.array([26, 30, 42]) + noise(W, H, 46, 5)[..., None] * np.array([12, 14, 20])
    page += (noise(W, H, 2, 6) * 11)[..., None]
    ex = np.minimum(np.minimum(xx - L, R - xx), np.minimum(yy - T, B - yy))
    page -= (np.exp(-np.clip(ex, 0, None) / px(34)) * (0.8 + noise(W, H, 50, 7)))[..., None] * np.array([44, 58, 76])
    mid = W / 2
    fold = np.abs(xx - mid)
    page *= (1 - .55 * np.exp(-fold / px(9)) - .22 * np.exp(-fold / px(48)))[..., None]
    page += (10 * np.exp(-((fold - px(110)) / px(60)) ** 2))[..., None]
    wob = noise(W, H, 30, 8) * 5
    mask = (ex + wob > 0)
    # Umgeknickte Ecke unten rechts
    corner = (R - xx) + (B - yy)
    mask &= corner > px(42)
    a[mask] = page[mask]
    img = Image.fromarray(np.clip(a, 0, 255).astype('uint8'))
    ink = Image.new('RGBA', (W, H)); d = ImageDraw.Draw(ink)
    d.polygon([(R, B - px(42)), (R - px(42), B), (R - px(36), B - px(36))], fill=(196, 178, 134, 255), outline=(120, 100, 66, 255))
    # Linien: verblasster Druck
    for n in range(23):
        y = RULE0 + n * RULE
        if y > 928: break
        for x0, x1 in ((40, 856), (864, 1680)):
            for x in range(px(x0), px(x1), 6):
                al = int(70 + 46 * math.sin(x * .013 + n * 1.7) * math.sin(x * .0041 + n))
                d.line([(x, px(y)), (x + 6, px(y))], fill=(84, 112, 150, al), width=1)
    for x in (112, 952):
        d.line([(px(x), T), (px(x) + 2, B)], fill=(178, 62, 52, 120), width=2)
    # Fadenheftung im Falz
    for y in range(90, 900, 150):
        d.line([(mid, px(y)), (mid + 1, px(y + 46))], fill=(232, 222, 190, 190), width=3)
    img.paste(ink, (0, 0), ink)
    a = np.asarray(img).astype(float)
    # Teeglas-Ring und Fettfinger
    def ring(cx, cy, r, w, s, seed):
        q = np.hypot((xx - cx * K), (yy - cy * K) * 1.02) / K
        v = np.exp(-((q - r) / w) ** 2) * (.65 + 1.3 * noise(W, H, 40, seed)).clip(0.05, 1) + .16 * (q < r)
        a[...] = a * (1 - (v * s)[..., None] * np.array([.30, .46, .70]))
    ring(1560, 812, 74, 4.5, .55, 9); ring(1572, 820, 73, 2.5, .22, 10)
    for cx, cy, s in ((70, 760, .16), (92, 806, .12), (1652, 560, .13)):
        q = np.hypot((xx - cx * K) / 15, (yy - cy * K) / 21) / K
        t = (q < 1) * (.5 + .5 * np.sin(np.hypot(xx - cx * K, yy - (cy + 30) * K) * 1.25))
        a[...] = a * (1 - (t * s)[..., None] * np.array([.6, .75, 1.]))
    img = Image.fromarray(np.clip(a, 0, 255).astype('uint8'))
    # Gedruckter Formularkopf und verblasster Stempel
    lay = Image.new('RGBA', (W, H)); d = ImageDraw.Draw(lay)
    font = lambda s: ImageFont.truetype(os.path.join(OUT, '../../UI/Fonts/Oswald/Oswald-Bold.ttf'), px(s))
    brown = (92, 66, 44, 190)
    d.text((px(126), px(25)), 'ЖУРНАЛ  ОПЫТОВ  № 7', font=font(13), fill=brown)
    d.text((px(1666), px(25)), 'ФОРМА  12-Б', font=font(13), fill=brown, anchor='ra')
    st = Image.new('RGBA', (px(270), px(84))); e = ImageDraw.Draw(st); v = (92, 52, 120, 150)
    e.rectangle([5, 5, st.width - 6, st.height - 6], outline=v, width=5)
    e.text((st.width / 2, st.height / 2 - px(4)), 'СЕКРЕТНО', font=font(40), fill=v, anchor='mm')
    t = np.asarray(st).astype(float); t[..., 3] *= np.clip(.72 + noise(st.width, st.height, 9, 41) * 1.5 + noise(st.width, st.height, 2, 42) * .7, 0, 1)
    st = Image.fromarray(t.astype('uint8')).rotate(7, expand=True, resample=Image.BICUBIC)
    lay.alpha_composite(st, (px(560), px(846)))
    img.paste(lay, (0, 0), lay)
    img.save(f'{OUT}/LogbookSpread.png', optimize=True)

# ---------- Tusche ----------
S = 1024
def spline(pts, n=26, closed=False):
    p = [np.array(q, float) for q in pts]
    p = [p[-1]] + p + [p[0], p[1]] if closed else [p[0]] + p + [p[-1]]
    o = []
    for i in range(1, len(p) - 2):
        a, b, c, e = p[i - 1:i + 3]
        for k in range(n):
            t = k / n
            o.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - e) * t * t + (3 * b - a - 3 * c + e) * t ** 3))
    o.append(p[-2]); return o

def stroke(d, pts, w=8, col=(33, 36, 66), closed=False, twice=True, press=1.):
    """Federstrich: Breite und Lage schwanken, oft zweimal angesetzt."""
    for rep in range(2 if twice else 1):
        ph = rng.random(4) * 6.28; off = rng.normal(0, 3.2, 2) * rep
        q = spline(pts, closed=closed)
        for i, v in enumerate(q):
            s = i / max(1, len(q) - 1)
            x = v[0] + off[0] + 2.4 * math.sin(i * .11 + ph[0]) + rep * 3 * math.sin(i * .05 + ph[1])
            y = v[1] + off[1] + 2.4 * math.sin(i * .13 + ph[2]) + rep * 3 * math.sin(i * .043 + ph[3])
            taper = 1 if closed else min(1, 6 * s + .35, 6 * (1 - s) + .25)
            r = w * (.5 if rep else .62) * taper * press * (.82 + .3 * math.sin(i * .07 + ph[1]))
            steps = 1 if i == 0 else max(1, int(math.hypot(x - lx, y - ly) / max(1., r * .6)))
            for k in range(1, steps + 1):
                X, Y = (x, y) if i == 0 else (lx + (x - lx) * k / steps, ly + (y - ly) * k / steps)
                d.ellipse([X - r, Y - r, X + r, Y + r], fill=col + (255 if not rep else 190,))
            lx, ly = x, y

def hatch(d, img, poly, ang=.9, gap=15, w=4):
    m = Image.new('L', (S, S)); ImageDraw.Draw(m).polygon([tuple(p) for p in spline(poly, closed=True)], fill=255)
    lay = Image.new('RGBA', (S, S)); e = ImageDraw.Draw(lay); c, s = math.cos(ang), math.sin(ang)
    for k in range(-S, S, gap):
        j = rng.normal(0, 2.5)
        stroke(e, [(S / 2 + c * -700 - s * (k + j), S / 2 + s * -700 + c * (k + j)), (S / 2 - s * k, S / 2 + c * k), (S / 2 + c * 700 - s * (k - j), S / 2 + s * 700 + c * (k - j))], w, twice=False)
    lay.putalpha(Image.fromarray((np.asarray(lay.getchannel('A')).astype(float) * np.asarray(m) / 255 * .85).astype('uint8')))
    img.alpha_composite(lay)

def canvas():
    i = Image.new('RGBA', (S, S)); return i, ImageDraw.Draw(i)

def save(i, n, size):
    a = np.asarray(i).astype(float); g = noise(S, S, 7, 21) + noise(S, S, 2, 22)
    a[..., 3] *= np.clip(.93 + g * .35, .5, 1)
    b = Image.fromarray(a.clip(0, 255).astype('uint8')); c = b.copy()
    rgb = np.asarray(c).copy(); rgb[rgb[..., 3] == 0, :3] = rgb[rgb[..., 3] > 0, :3].mean(0).astype('uint8')
    Image.fromarray(rgb).resize((size, size), Image.LANCZOS).save(f'{OUT}/{n}.png')

def cow():
    i, d = canvas()
    hatch(d, i, [(330, 372), (430, 352), (478, 420), (420, 505), (335, 480)])
    hatch(d, i, [(545, 360), (640, 372), (632, 455), (560, 470)], ang=1.1)
    hatch(d, i, [(232, 450), (290, 440), (300, 530), (240, 560)], ang=.7)
    d = ImageDraw.Draw(i)
    stroke(d, [(214, 400), (300, 348), (440, 352), (570, 344), (662, 330), (708, 268)], 9)                      # Ruecken, Nacken
    stroke(d, [(214, 400), (192, 480), (206, 580), (232, 622)], 9)                                               # Hinterteil
    stroke(d, [(318, 628), (420, 655), (540, 640), (622, 606)], 9)                                               # Bauch
    stroke(d, [(700, 500), (676, 560), (640, 610)], 8)                                                           # Brust
    stroke(d, [(770, 470), (732, 500), (700, 500)], 7)
    stroke(d, [(708, 268), (760, 240), (806, 262), (842, 330), (890, 392), (892, 436), (842, 458), (790, 440), (770, 470)], 9)  # Kopf
    stroke(d, [(842, 400), (872, 394), (890, 404)], 5, twice=False)
    stroke(d, [(834, 432), (862, 440), (884, 428)], 5, twice=False)
    for x, y in ((866, 404), (792, 316)): d.ellipse([x - 8, y - 10, x + 8, y + 10], fill=(33, 36, 66, 255))
    stroke(d, [(774, 296), (794, 286), (812, 300)], 5, twice=False)
    stroke(d, [(716, 270), (668, 250), (640, 282), (690, 306), (724, 296)], 7)                                   # Ohr
    stroke(d, [(744, 242), (730, 196), (752, 166)], 7); stroke(d, [(786, 246), (806, 202), (796, 168)], 7)       # Hoerner
    for xs in (((232, 618), (226, 700), (238, 760), (230, 846)), ((300, 626), (288, 704), (292, 764), (286, 846)),
               ((610, 606), (618, 700), (610, 764), (616, 846)), ((664, 580), (672, 690), (664, 760), (672, 846))):
        stroke(d, xs, 8); x, y = xs[-1]; stroke(d, [(x - 12, y), (x + 14, y + 4), (x + 38, y)], 9, twice=False)
    for xs in (((262, 622), (262, 700), (268, 760), (262, 842)), ((640, 602), (646, 700), (640, 764), (646, 842))): stroke(d, xs, 5, twice=False)
    stroke(d, [(212, 404), (160, 440), (150, 540), (132, 640)], 7)
    for k in range(5): stroke(d, [(132, 636), (118 + k * 9, 670), (106 + k * 14, 712)], 4, twice=False)
    for k in range(16): x = 120 + k * 52 + rng.integers(-12, 12); stroke(d, [(x, 862), (x + 6, 838), (x + 14, 822)], 3, twice=False)
    save(i, 'SketchCow', 512)

def hen():
    i, d = canvas()
    hatch(d, i, [(380, 470), (520, 440), (610, 520), (520, 610), (400, 580)], ang=.5, gap=20)
    d = ImageDraw.Draw(i)
    stroke(d, [(300, 400), (270, 520), (330, 650), (470, 716), (610, 676), (690, 560), (700, 430), (694, 330)], 9)
    stroke(d, [(300, 400), (400, 452), (500, 430), (566, 350), (586, 262)], 9)
    stroke(d, [(586, 262), (606, 196), (662, 180), (704, 214), (706, 268), (694, 330)], 9)
    stroke(d, [(706, 226), (770, 250), (706, 272)], 8); stroke(d, [(712, 250), (752, 251)], 4, twice=False)
    stroke(d, [(604, 196), (590, 146), (622, 166), (636, 120), (656, 160), (688, 130), (690, 196)], 8)
    stroke(d, [(700, 276), (722, 314), (700, 334), (688, 306)], 6)
    d.ellipse([655, 218, 673, 238], fill=(33, 36, 66, 255)); stroke(d, [(644, 212), (664, 202), (684, 212)], 4, twice=False)
    for a, b in (((226, 250), (180, 300)), ((170, 300), (160, 380)), ((150, 372), (176, 450))):
        stroke(d, [(304, 420), ((a[0] + 304) / 2, a[1] + 40), a, b, (300, 470)], 7)
    stroke(d, [(380, 470), (470, 520), (560, 500), (612, 520)], 7); stroke(d, [(396, 560), (470, 606), (560, 574)], 6)
    for x in (430, 540):
        stroke(d, [(x, 708), (x + 6, 780), (x, 852)], 7)
        for e in ((-46, 24), (6, 34), (52, 20)): stroke(d, [(x, 850), (x + e[0] * .6, 858), (x + e[0], 850 + e[1])], 6, twice=False)
    for k in range(7): x = 250 + k * 78 + rng.integers(-20, 20); d.ellipse([x, 892, x + 9, 898], fill=(33, 36, 66, 200))
    save(i, 'SketchHen', 512)

def udder():
    i, d = canvas(); red = (160, 40, 34)
    stroke(d, [(200, 300), (210, 480), (330, 600), (520, 630), (700, 590), (810, 470), (824, 300)], 20, red)
    for x, y in ((330, 590), (450, 628), (580, 628), (700, 588)): stroke(d, [(x - 32, y), (x - 24, y + 130), (x, y + 158), (x + 26, y + 130), (x + 34, y)], 17, red)
    stroke(d, [(300, 400), (360, 470), (440, 500)], 10, red, twice=False)
    save(i, 'SketchUdder', 256)

def frame():
    i, d = canvas()
    for a, b in (((70, 90), (940, 70)), ((940, 70), (955, 930)), ((955, 930), (60, 950)), ((60, 950), (70, 90))):
        for k in range(11):
            s, e = k / 11, k / 11 + .055; f = lambda t: (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)
            stroke(d, [f(s), f((s + e) / 2), f(e)], 9, (60, 86, 140), twice=False)
    save(i, 'SketchFrame', 512)

def strip(name, w, h, draw):
    i = Image.new('RGBA', (w * 2, h * 2)); draw(ImageDraw.Draw(i), i); i.resize((w, h), Image.LANCZOS).save(f'{OUT}/{name}.png')

def extras():
    white = (255, 255, 255)
    strip('LogbookUnderline', 512, 32, lambda d, i: (stroke(d, [(14, 26), (300, 20), (700, 30), (1008, 18)], 7, white, twice=False), stroke(d, [(1000, 24), (600, 42), (160, 40)], 5, white, twice=False)))
    def tape(d, i):
        w, h = i.size; a = np.zeros((h, w, 4)); n = noise(w, h, 24, 31) + noise(w, h, 3, 32) * .5
        a[..., :3] = np.array([214, 190, 122]) + n[..., None] * 34; a[..., 3] = 165 + n * 50
        zig = (np.abs((np.arange(h) % 16) - 8)).astype(int)
        for y in range(h): a[y, :zig[y] + 2, 3] = 0; a[y, w - zig[h - 1 - y] - 2:, 3] = 0
        i.paste(Image.fromarray(a.clip(0, 255).astype('uint8')))
    strip('LogbookTape', 160, 48, tape)
    def blot(d, i):
        d.ellipse([150, 130, 340, 310], fill=(28, 30, 58, 250))
        for k in range(26):
            t, r = rng.random() * 6.28, 90 + rng.random() * 130; s = 4 + rng.random() * 18
            x, y = 245 + math.cos(t) * r, 220 + math.sin(t) * r
            d.ellipse([x - s, y - s, x + s, y + s], fill=(28, 30, 58, 245))
            if r < 150: d.line([(245, 220), (x, y)], fill=(28, 30, 58, 250), width=int(s * 1.5))
    strip('LogbookBlot', 256, 256, blot)

if __name__ == '__main__':
    spread(); cow(); hen(); udder(); frame(); extras()
