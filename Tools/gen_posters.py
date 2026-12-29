"""Propaganda-Plakate der Laborhalle (D227/D228): dunkel, wenig Farbe, mit Gag. Texte aus Texte_de.json (posterArt).
Nach Textänderungen neu ausführen: python Tools/gen_posters.py – erzeugt Poster_0.png .. Poster_6.png."""
import json
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

W, H = 900, 1240
FONT_B = "Assets/_Project/Art/UI/Fonts/Archivo/Archivo-Bold.ttf"
FONT_R = "Assets/_Project/Art/UI/Fonts/Archivo/Archivo-Regular.ttf"
OUT_DIR = "Assets/_Project/Art/Textures/LookDev"
TEXTS = json.load(open("Assets/_Project/Data/Json/Texte_de.json", encoding="utf-8"))["posterArt"]

RED = (142, 26, 21)
DARK_RED = (74, 16, 14)
CREAM = (206, 190, 156)
INK = (24, 21, 19)
CHARCOAL = (36, 33, 30)
GREY = (78, 71, 63)
GOLD = (178, 130, 46)


def ft(size, bold=True):
    return ImageFont.truetype(FONT_B if bold else FONT_R, size)


def fit(text, size, width):
    """Größte Schrift bis size, die in width passt."""
    while ft(size).getlength(text) > width:
        size -= 2
    return ft(size)


def age_poster(img, seed=1):
    rng = np.random.default_rng(seed)
    n = Image.fromarray(rng.integers(0, 255, (H // 8, W // 8), dtype=np.uint8)) \
        .resize((W, H), Image.BICUBIC).filter(ImageFilter.GaussianBlur(8))
    a = np.array(n, float) / 255.0 - 0.5
    arr = np.array(img, float) * (1.0 + a[..., None] * 0.14)
    yy, xx = np.mgrid[0:H, 0:W]
    vig = np.clip(1.06 - 0.36 * (((xx - W / 2) / (W / 2)) ** 4 + ((yy - H / 2) / (H / 2)) ** 4) / 1.35, 0.58, 1.05)
    arr *= vig[..., None]
    # Leichte Knickfalte mittig
    arr[H // 2 - 2:H // 2 + 2, :] *= 0.90
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8))


def base(t, bg=INK, frame=CREAM):
    """Grundfläche, Schlagzeile und Unterzeile; das Motiv liegt zwischen y = 60 und 800."""
    img = Image.new("RGB", (W, H), bg)
    d = ImageDraw.Draw(img)
    d.rectangle((0, 830, W, H), fill=DARK_RED)
    d.rectangle((0, 830, W, 842), fill=GOLD)
    d.text((W // 2, 922), t["head"][0], font=fit(t["head"][0], 104, W - 130), fill=CREAM, anchor="mm")
    d.text((W // 2, 1040), t["head"][1], font=fit(t["head"][1], 116, W - 130), fill=GOLD, anchor="mm")
    d.text((W // 2, 1150), t["sub"], font=fit(t["sub"], 40, W - 130), fill=CREAM, anchor="mm")
    d.rectangle((22, 22, W - 23, H - 23), outline=frame, width=8)
    return img, d


def cap_head(d, x, y, s, skin=CREAM):
    """Direktor: Kopf mit Schirmmütze und Schnauzbart, Mitte des Gesichts bei (x, y)."""
    d.ellipse((x - 34 * s, y - 36 * s, x + 34 * s, y + 40 * s), fill=skin)
    d.polygon([(x - 52 * s, y - 50 * s), (x + 52 * s, y - 50 * s), (x + 36 * s, y - 16 * s), (x - 36 * s, y - 16 * s)], fill=RED)
    d.rectangle((x - 40 * s, y - 22 * s, x + 40 * s, y - 10 * s), fill=INK)
    d.rectangle((x - 24 * s, y + 10 * s, x + 24 * s, y + 21 * s), fill=INK)
    for k in (-1, 1):
        d.ellipse((x + k * 13 * s - 4 * s, y - 4 * s, x + k * 13 * s + 4 * s, y + 4 * s), fill=INK)


def worker(d, x, y, s, col=GREY):
    """Gebückter Arbeiter von der Seite, Füße bei y, Last liegt auf dem Rücken."""
    w = int(24 * s)
    d.line([(x - 22 * s, y), (x - 12 * s, y - 46 * s), (x - 24 * s, y - 92 * s)], fill=col, width=w, joint="curve")
    d.line([(x + 22 * s, y), (x + 14 * s, y - 48 * s), (x - 24 * s, y - 92 * s)], fill=col, width=w, joint="curve")
    d.line([(x - 24 * s, y - 92 * s), (x + 48 * s, y - 122 * s)], fill=col, width=int(38 * s))
    d.line([(x + 40 * s, y - 116 * s), (x + 48 * s, y - 62 * s)], fill=col, width=int(16 * s))
    d.ellipse((x + 50 * s, y - 128 * s, x + 90 * s, y - 86 * s), fill=CREAM)
    d.line([(x + 80 * s, y - 84 * s), (x + 84 * s, y - 68 * s)], fill=CREAM, width=max(2, int(5 * s)))


# 0: Staatslimousine auf den Rücken der Belegschaft, der Direktor winkt
def car(t):
    img, d = base(t)
    d.ellipse((190, 90, 710, 610), fill=DARK_RED)
    y = 545
    d.polygon([(280, y - 130), (345, y - 235), (600, y - 235), (672, y - 130)], fill=CREAM)
    d.polygon([(305, y - 134), (358, y - 220), (468, y - 220), (468, y - 134)], fill=INK)
    d.polygon([(484, y - 134), (484, y - 220), (590, y - 220), (644, y - 134)], fill=INK)
    cap_head(d, 412, y - 172, 0.82)
    d.rounded_rectangle((95, y - 134, 805, y - 28), 26, fill=CREAM)
    d.rectangle((95, y - 82, 805, y - 72), fill=RED)
    d.rectangle((70, y - 52, 130, y - 32), fill=GREY)
    d.rectangle((770, y - 52, 830, y - 32), fill=GREY)
    d.ellipse((768, y - 122, 804, y - 86), fill=GOLD)
    for x in (235, 665):
        d.ellipse((x - 58, y - 86, x + 58, y + 30), fill=INK, outline=GREY, width=9)
        d.ellipse((x - 22, y - 50, x + 22, y - 6), fill=CREAM)
    d.line([(712, y - 134), (712, y - 200)], fill=GREY, width=6)
    d.polygon([(712, y - 200), (772, y - 184), (712, y - 164)], fill=RED)
    for x in (165, 300, 435, 570, 705):
        worker(d, x, 790, 1.55)
    d.rectangle((60, 790, W - 60, 800), fill=GREY)
    return img


# 1: STILLE IST STÄRKE – Düsteres Sowjet-Noir-Überwachungsplakat mit Auge
def silence(t):
    img = Image.new("RGB", (W, H), INK)
    d = ImageDraw.Draw(img)
    # Subtile Diagonal-Schraffur
    for x in range(-H, W + H, 48):
        d.line([(x, 0), (x + H, H)], fill=(34, 30, 27), width=12)
    # Gelber Warnbalken oben & unten
    d.rectangle((40, 46, W - 40, 126), fill=GOLD)
    d.text((W // 2, 86), t["top"], font=ft(38), fill=INK, anchor="mm")
    # Großes stilisiertes Auge
    cx, cy = W // 2, 415
    d.polygon([(110, cy), (cx, cy - 175), (W - 110, cy), (cx, cy + 175)], fill=CREAM, outline=GOLD, width=10)
    d.ellipse((cx - 125, cy - 125, cx + 125, cy + 125), fill=RED, outline=INK, width=10)
    d.ellipse((cx - 52, cy - 52, cx + 52, cy + 52), fill=INK)
    d.ellipse((cx - 24, cy - 42, cx - 2, cy - 20), fill=CREAM)
    # Fette Typografie
    d.text((W // 2, 705), t["head"][0], font=ft(142), fill=GOLD, anchor="mm")
    d.text((W // 2, 835), t["head"][1], font=ft(96), fill=CREAM, anchor="mm")
    d.text((W // 2, 965), t["head"][2], font=ft(136), fill=RED, anchor="mm")
    d.rectangle((80, 1068, W - 80, 1148), fill=CHARCOAL, outline=GOLD, width=4)
    d.text((W // 2, 1108), t["sub"], font=ft(36), fill=CREAM, anchor="mm")
    # Schräger GEHEIM-Stempel
    st = Image.new("RGBA", (320, 96), (0, 0, 0, 0))
    sd = ImageDraw.Draw(st)
    sd.rounded_rectangle((4, 4, 315, 91), 10, outline=RED + (220,), width=7)
    sd.text((160, 48), t["stamp"], font=ft(48), fill=RED + (220,), anchor="mm")
    st = st.rotate(-16, expand=True, resample=Image.BICUBIC)
    img.paste(st, (520, 175), st)
    d.rectangle((22, 22, W - 23, H - 23), outline=GOLD, width=8)
    return age_poster(img, seed=20)



# 2: Riesiges übermüdetes Auge, von Streichhölzern offen gehalten
def sleep(t):
    img, d = base(t)
    cx, cy = W // 2, 440
    pts = [(95 + i * 7.1, cy - 200 * math.sin(math.pi * i / 100)) for i in range(101)]
    pts += [(805 - i * 7.1, cy + 200 * math.sin(math.pi * i / 100)) for i in range(101)]
    d.polygon(pts, fill=CREAM)
    for x0, y0, sx in [(150, 425, 1), (175, 480, 1), (210, 385, 1), (750, 425, -1), (725, 480, -1), (690, 385, -1)]:
        d.line([(x0, y0), (x0 + sx * 45, y0 + 12), (x0 + sx * 75, y0 - 8), (x0 + sx * 125, y0 + 8)], fill=RED, width=6, joint="curve")
    d.ellipse((cx - 135, cy - 135, cx + 135, cy + 135), fill=RED, outline=INK, width=10)
    d.ellipse((cx - 60, cy - 60, cx + 60, cy + 60), fill=INK)
    d.ellipse((cx - 32, cy - 48, cx - 6, cy - 22), fill=CREAM)
    for x in (270, 630):
        d.line([(x, cy - 178), (x, cy + 178)], fill=GOLD, width=18)
        d.ellipse((x - 17, cy - 200, x + 17, cy - 156), fill=DARK_RED)
    d.arc((130, 480, 770, 745), 25, 155, fill=GREY, width=16)
    d.arc((190, 500, 710, 790), 35, 145, fill=GREY, width=12)
    d.arc((110, 125, 790, 700), 205, 335, fill=GREY, width=18)
    return img


# 3: Kuchen: fast alles für die Partei, ein Krümel für dich
def cake(t):
    img, d = base(t)
    cx, cy, r = 430, 420, 285
    d.ellipse((cx - r - 35, cy - r - 35, cx + r + 35, cy + r + 35), fill=GREY)
    d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=CREAM)
    d.pieslice((cx - r + 22, cy - r + 22, cx + r - 22, cy + r - 22), 0, 360, fill=RED)
    d.pieslice((cx - r - 2, cy - r - 2, cx + r + 2, cy + r + 2), 26, 36, fill=GREY)
    for i in range(12):
        a = math.radians(i * 30 + 60)
        x, y = cx + math.cos(a) * 225, cy + math.sin(a) * 225
        d.ellipse((x - 17, y - 17, x + 17, y + 17), fill=CREAM)
    d.text((cx, cy - 10), t["labels"][0], font=ft(84), fill=CREAM, anchor="mm")
    x, y = 770, 700
    d.polygon([(x - 34, y - 6), (x + 36, y - 26), (x + 40, y + 2)], fill=RED)
    d.line([(x - 34, y - 2), (x + 40, y + 6)], fill=CREAM, width=9)
    d.text((x, y + 58), t["labels"][1], font=ft(50), fill=GOLD, anchor="mm")
    return img


# 4: Grabstein mit Orden
def grave(t):
    img, d = base(t)
    d.ellipse((610, 80, 770, 240), fill=CREAM)
    d.ellipse((575, 62, 735, 222), fill=INK)
    d.polygon([(22, 740), (W - 22, 690), (W - 22, 830), (22, 830)], fill=CHARCOAL)
    d.ellipse((250, 210, 650, 610), fill=GREY)
    d.rectangle((250, 410, 650, 760), fill=GREY)
    d.rectangle((205, 735, 695, 790), fill=(58, 52, 46))
    d.polygon([(415, 262), (485, 262), (470, 345), (430, 345)], fill=RED)
    star(d, 450, 385, 56, 23, GOLD)
    d.text((450, 500), t["labels"][0], font=ft(52), fill=INK, anchor="mm")
    d.text((450, 565), t["labels"][1], font=ft(64), fill=INK, anchor="mm")
    d.text((450, 655), t["labels"][2], font=ft(40), fill=CREAM, anchor="mm")
    d.line([(735, 775), (775, 480)], fill=(98, 66, 38), width=18)
    d.polygon([(700, 742), (770, 752), (758, 818), (728, 822), (700, 800)], fill=CREAM)
    d.rectangle((0, 830, W, 842), fill=GOLD)
    d.rectangle((22, 22, W - 23, H - 23), outline=CREAM, width=8)
    return img


def star(d, cx, cy, r_out, r_in, fill):
    pts = []
    for i in range(10):
        a = math.radians(-90 + i * 36)
        r = r_out if i % 2 == 0 else r_in
        pts.append((cx + math.cos(a) * r, cy + math.sin(a) * r))
    d.polygon(pts, fill=fill)


# 5: Uhr mit 13 Zahlen, die 13 ist nachträglich dazugeklemmt
def clock(t):
    img, d = base(t)
    cx, cy, r = W // 2, 425, 305
    d.ellipse((cx - r - 28, cy - r - 28, cx + r + 28, cy + r + 28), fill=GREY)
    d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=CREAM)
    for i in range(1, 13):
        a = math.radians(i * 27.7 - 90)
        d.text((cx + math.cos(a) * 240, cy + math.sin(a) * 240), str(i), font=ft(56), fill=INK, anchor="mm")
    tag = Image.new("RGBA", (120, 92), RED + (255,))
    ImageDraw.Draw(tag).text((60, 46), "13", font=ft(62), fill=CREAM, anchor="mm")
    tag = tag.rotate(9, expand=True, resample=Image.BICUBIC)
    img.paste(tag, (cx - tag.width // 2, cy - 292), tag)
    d.line([(cx, cy), (cx - 92, cy - 118)], fill=INK, width=22)
    d.line([(cx, cy), (cx + 172, cy + 62)], fill=INK, width=14)
    d.ellipse((cx - 22, cy - 22, cx + 22, cy + 22), fill=RED)
    return img


# 6: Ein Arbeiter trägt die Datsche samt Direktor im Liegestuhl
def dacha(t):
    img, d = base(t)
    d.ellipse((560, 80, 800, 320), fill=DARK_RED)
    y = 480
    d.rectangle((230, y - 190, 620, y), fill=(98, 66, 38))
    for k in range(1, 5):
        d.line([(230, y - 38 * k), (620, y - 38 * k)], fill=INK, width=4)
    d.polygon([(190, y - 190), (425, y - 355), (660, y - 190)], fill=RED)
    d.rectangle((520, y - 330, 565, y - 235), fill=GREY)
    for r, x, yy in [(20, 552, y - 352), (28, 588, y - 384), (36, 636, y - 418)]:
        d.ellipse((x - r, yy - r, x + r, yy + r), fill=GREY)
    d.rectangle((285, y - 140, 385, y - 55), fill=GOLD, outline=CREAM, width=8)
    d.rectangle((480, y - 145, 565, y), fill=INK, outline=CREAM, width=6)
    d.rectangle((150, y, 770, y + 24), fill=CREAM)
    d.line([(650, y - 8), (735, y - 85)], fill=GOLD, width=12)
    cap_head(d, 722, y - 112, 0.72)
    d.line([(660, y - 34), (712, y - 70)], fill=RED, width=38)
    worker(d, 420, 795, 2.35)
    d.rectangle((60, 795, W - 60, 805), fill=GREY)
    return img


if __name__ == "__main__":
    for i, make in enumerate((car, silence, sleep, cake, grave, clock, dacha)):
        out = make(TEXTS[i])
        if make is not silence:
            out = age_poster(out, seed=10 * (i + 1))
        out.save(f"{OUT_DIR}/Poster_{i}.png")
