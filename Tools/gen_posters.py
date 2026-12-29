"""Vier eigenständige Propaganda-Plakate für die Laborhalle (D227) im sowjetisch-konstruktivistischen Stil.
Erzeugt Assets/_Project/Art/Textures/LookDev/Poster_0.png .. Poster_3.png."""
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

W, H = 900, 1240
FONT_B = "Assets/_Project/Art/UI/Fonts/Archivo/Archivo-Bold.ttf"
FONT_R = "Assets/_Project/Art/UI/Fonts/Archivo/Archivo-Regular.ttf"
OUT_DIR = "Assets/_Project/Art/Textures/LookDev"

RED = (186, 26, 22)
DARK_RED = (122, 16, 14)
CREAM = (238, 226, 198)
PAPER = (224, 210, 178)
INK = (26, 23, 20)
CHARCOAL = (36, 33, 30)
GOLD = (242, 186, 52)
BLUE = (24, 54, 118)
BLUE_LIGHT = (56, 98, 170)
WHITE = (245, 240, 228)


def ft(size, bold=True):
    return ImageFont.truetype(FONT_B if bold else FONT_R, size)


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


def draw_star(d, cx, cy, r_out, r_in, fill):
    pts = []
    for i in range(10):
        ang = math.radians(-90 + i * 36)
        r = r_out if i % 2 == 0 else r_in
        pts.append((cx + math.cos(ang) * r, cy + math.sin(ang) * r))
    d.polygon(pts, fill=fill)


# 0: MEHR MILCH – Agrar-Sonnenstrahlen + große weiße Milchkanne
def make_poster_0():
    img = Image.new("RGB", (W, H), (205, 86, 32))
    d = ImageDraw.Draw(img)
    cx, cy = W // 2, 470
    # Sonnenstrahlen
    for i in range(16):
        a0 = math.radians(i * 22.5)
        a1 = math.radians(i * 22.5 + 11.25)
        pts = [(cx, cy), (cx + math.cos(a0) * 1400, cy + math.sin(a0) * 1400),
               (cx + math.cos(a1) * 1400, cy + math.sin(a1) * 1400)]
        d.polygon(pts, fill=GOLD if i % 2 == 0 else RED)
    d.ellipse((cx - 210, cy - 210, cx + 210, cy + 210), fill=CREAM)
    # Große stilisierte Milchkanne
    d.rounded_rectangle((cx - 125, cy - 55, cx + 125, cy + 250), 28, fill=WHITE, outline=INK, width=10)
    d.polygon([(cx - 125, cy - 35), (cx - 72, cy - 135), (cx + 72, cy - 135), (cx + 125, cy - 35)], fill=WHITE, outline=INK)
    d.line([(cx - 125, cy - 35), (cx - 72, cy - 135), (cx + 72, cy - 135), (cx + 125, cy - 35)], fill=INK, width=10)
    d.rounded_rectangle((cx - 88, cy - 185, cx + 88, cy - 130), 14, fill=GOLD, outline=INK, width=8)
    # Henkel
    d.arc((cx - 175, cy - 110, cx - 95, cy + 10), 90, 270, fill=INK, width=14)
    d.arc((cx + 95, cy - 110, cx + 175, cy + 10), 270, 90, fill=INK, width=14)
    # Roter Stern auf Kanne
    draw_star(d, cx, cy + 90, 62, 25, RED)
    # Fettes unteres Banner
    d.rectangle((0, 790, W, H), fill=DARK_RED)
    d.rectangle((0, 790, W, 814), fill=GOLD)
    d.text((W // 2, 915), "MEHR", font=ft(150), fill=CREAM, anchor="mm")
    d.text((W // 2, 1055), "MILCH", font=ft(150), fill=GOLD, anchor="mm")
    d.text((W // 2, 1170), "FÜR DIE REPUBLIK", font=ft(44), fill=CREAM, anchor="mm")
    d.rectangle((22, 22, W - 23, H - 23), outline=CREAM, width=10)
    return age_poster(img, seed=10)


# 1: STILLE IST STÄRKE – Düsteres Sowjet-Noir-Überwachungsplakat mit Auge
def make_poster_1():
    img = Image.new("RGB", (W, H), INK)
    d = ImageDraw.Draw(img)
    # Subtile Diagonal-Schraffur
    for x in range(-H, W + H, 48):
        d.line([(x, 0), (x + H, H)], fill=(34, 30, 27), width=12)
    # Gelber Warnbalken oben & unten
    d.rectangle((40, 46, W - 40, 126), fill=GOLD)
    d.text((W // 2, 86), "VERTRAULICH · SEKTOR B-12", font=ft(38), fill=INK, anchor="mm")
    # Großes stilisiertes Auge
    cx, cy = W // 2, 415
    d.polygon([(110, cy), (cx, cy - 175), (W - 110, cy), (cx, cy + 175)], fill=CREAM, outline=GOLD, width=10)
    d.ellipse((cx - 125, cy - 125, cx + 125, cy + 125), fill=RED, outline=INK, width=10)
    d.ellipse((cx - 52, cy - 52, cx + 52, cy + 52), fill=INK)
    d.ellipse((cx - 24, cy - 42, cx - 2, cy - 20), fill=CREAM)
    # Fette Typografie
    d.text((W // 2, 705), "STILLE", font=ft(142), fill=GOLD, anchor="mm")
    d.text((W // 2, 835), "IST", font=ft(96), fill=CREAM, anchor="mm")
    d.text((W // 2, 965), "STÄRKE", font=ft(136), fill=RED, anchor="mm")
    d.rectangle((80, 1068, W - 80, 1148), fill=CHARCOAL, outline=GOLD, width=4)
    d.text((W // 2, 1108), "KEIN WORT ZUM KOMMISSAR", font=ft(36), fill=CREAM, anchor="mm")
    # Schräger GEHEIM-Stempel
    st = Image.new("RGBA", (320, 96), (0, 0, 0, 0))
    sd = ImageDraw.Draw(st)
    sd.rounded_rectangle((4, 4, 315, 91), 10, outline=RED + (220,), width=7)
    sd.text((160, 48), "GEHEIM", font=ft(48), fill=RED + (220,), anchor="mm")
    st = st.rotate(-16, expand=True, resample=Image.BICUBIC)
    img.paste(st, (520, 175), st)
    d.rectangle((22, 22, W - 23, H - 23), outline=GOLD, width=8)
    return age_poster(img, seed=20)


# 2: ZUSAMMEN FÜR DEN PLAN – Konstruktivistischer Diagonal-Keil + Fabrik-Schlote
def make_poster_2():
    img = Image.new("RGB", (W, H), PAPER)
    d = ImageDraw.Draw(img)
    # Scharfer roter Diagonal-Keil (El Lissitzky / Rodtschenko Stil)
    d.polygon([(0, 0), (W, 0), (W, 640), (0, 340)], fill=RED)
    d.polygon([(0, 340), (W, 640), (W, 695), (0, 395)], fill=INK)
    # Großer Aufwärtspfeil rechts
    d.polygon([(580, 620), (760, 180), (855, 220), (675, 660)], fill=GOLD)
    d.polygon([(645, 225), (840, 85), (865, 315)], fill=GOLD)
    draw_star(d, 155, 165, 84, 34, GOLD)
    # Typo im roten Keil
    d.text((90, 290), "ZUSAMMEN", font=ft(94), fill=CREAM, anchor="lm")
    d.text((90, 495), "FÜR DEN", font=ft(106), fill=INK, anchor="lm")
    d.text((90, 645), "PLAN!", font=ft(178), fill=RED, anchor="lm")
    # Fabrik-Silhouetten mit Schloten ganz unten
    d.rectangle((0, 965, W, H), fill=INK)
    # Sägezahndach
    for i in range(5):
        x0 = 40 + i * 165
        d.polygon([(x0, 965), (x0, 855), (x0 + 165, 965)], fill=INK)
    # 3 Schlote + Rauch
    for sx in (140, 410, 710):
        d.polygon([(sx - 28, 965), (sx - 18, 760), (sx + 18, 760), (sx + 28, 965)], fill=INK)
        d.ellipse((sx - 15, 705, sx + 55, 755), fill=(110, 102, 92))
        d.ellipse((sx + 25, 675, sx + 115, 730), fill=(140, 132, 118))
    d.text((W // 2, 1110), "VEB PLAN-GENETIK · FÜNFJAHRPLAN", font=ft(36), fill=GOLD, anchor="mm")
    d.rectangle((22, 22, W - 23, H - 23), outline=INK, width=10)
    return age_poster(img, seed=30)


# 3: LABOR-FORTSCHRITT – Tiefes Sowjet-Blau + Glaskolben & Blitz
def make_poster_3():
    img = Image.new("RGB", (W, H), BLUE)
    d = ImageDraw.Draw(img)
    # Rasterlinien
    for y in range(60, H - 60, 70):
        d.line([(40, y), (W - 40, y)], fill=(34, 70, 142), width=2)
    # Großer weißer Kreis + Erlenmeyer-Kolben
    cx, cy = W // 2, 430
    d.ellipse((cx - 245, cy - 245, cx + 245, cy + 245), fill=BLUE_LIGHT, outline=CREAM, width=10)
    d.polygon([(cx - 42, cy - 175), (cx + 42, cy - 175), (cx + 42, cy - 60),
               (cx + 165, cy + 165), (cx - 165, cy + 165), (cx - 42, cy - 60)], fill=CREAM, outline=INK)
    # Grüne leuchtende Flüssigkeit im Kolben
    d.polygon([(cx - 105, cy + 55), (cx + 105, cy + 55), (cx + 152, cy + 152), (cx - 152, cy + 152)], fill=(96, 214, 92))
    # Blasen
    for bx, by, br in [(cx - 30, cy + 10, 18), (cx + 26, cy - 25, 14), (cx - 8, cy - 65, 11)]:
        d.ellipse((bx - br, by - br, bx + br, by + br), fill=GOLD)
    # Typografie
    d.rectangle((0, 745, W, 765), fill=GOLD)
    d.text((W // 2, 855), "MEHR NAHRUNG", font=ft(82), fill=GOLD, anchor="mm")
    d.text((W // 2, 955), "STÄRKERE MENSCHEN", font=ft(66), fill=CREAM, anchor="mm")
    d.text((W // 2, 1050), "HELLERE ZUKUNFT", font=ft(72), fill=WHITE, anchor="mm")
    d.rectangle((40, 1125, W - 40, 1190), fill=RED)
    d.text((W // 2, 1158), "WISSENSCHAFT DIENT DEM VOLK", font=ft(34), fill=CREAM, anchor="mm")
    d.rectangle((22, 22, W - 23, H - 23), outline=CREAM, width=10)
    return age_poster(img, seed=40)


for idx, fn in enumerate((make_poster_0, make_poster_1, make_poster_2, make_poster_3)):
    out = f"{OUT_DIR}/Poster_{idx}.png"
    fn().save(out)
    print("saved", out)
