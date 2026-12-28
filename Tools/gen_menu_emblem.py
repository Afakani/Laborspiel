"""Zerlegt das goldene Emblem in Zahnrad und Ähre (weiß, zum Einfärben), damit sich im Hauptmenü nur das Rad dreht (D220)."""
from PIL import Image, ImageDraw, ImageChops

DIR = "Assets/_Project/Art/Textures/LookDev/"
SPLIT = 305  # Radius zwischen Ähre und Radkranz

src = Image.open(DIR + "EmblemGold.png")
a = src.getchannel("A")
disc = Image.new("L", a.size, 0)
c = a.size[0] // 2
ImageDraw.Draw(disc).ellipse((c - SPLIT, c - SPLIT, c + SPLIT, c + SPLIT), fill=255)
for name, mask in (("EmblemGear", ImageChops.invert(disc)), ("EmblemWheat", disc)):
    img = Image.new("RGBA", a.size, (255, 255, 255, 0))
    img.putalpha(ImageChops.multiply(a, mask))
    img.save(DIR + name + ".png")

# Schatten über dem Direktor: nur das Gesicht liegt im Lampenlicht, zum Rand hin fast schwarz
import math
import random

random.seed(12)
N = 512
shade = Image.new("L", (N, N))
px = shade.load()
for y in range(N):
    for x in range(N):
        d = math.hypot((x / N - 0.5) / 0.46, (y / N - 0.40) / 0.56)
        k = min(1.0, max(0.0, (d - 0.12) / 0.88))
        k = k * k * (3 - 2 * k)
        px[x, y] = int(min(255, max(0, 255 * (0.10 + 0.87 * k) + random.uniform(-1.5, 1.5))))
img = Image.new("RGBA", (N, N), (6, 4, 4, 0))
img.putalpha(shade)
img.save(DIR + "MenuShade.png")
