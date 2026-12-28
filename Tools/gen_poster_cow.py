"""Wandplakat „Planwirtschaft“ (D226): Wortwolke als Kuh mit fünf Beinen. Texte aus Texte_de.json (posterCow).
Nach Textänderungen neu ausführen: python Tools/gen_poster_cow.py"""
import json, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
R=random.Random(11); W,H=1600,1200
F="Assets/_Project/Art/UI/Fonts/Archivo/Archivo-Bold.ttf"
T=json.load(open("Assets/_Project/Data/Json/Texte_de.json",encoding="utf-8"))["posterCow"]
OUT="Assets/_Project/Art/Textures/LookDev/PosterCow.png"
INK=(38,33,29); RED=(182,26,23); GOLD=(240,178,58); CREAM=(240,228,200); PAPER=(226,212,178); PINK=(214,140,128)
rng=np.random.default_rng(3)
n=Image.fromarray(rng.integers(0,255,(H//8,W//8),dtype=np.uint8)).resize((W,H),Image.BICUBIC).filter(ImageFilter.GaussianBlur(10))
a=np.array(n,float)/255-.5
img=Image.fromarray(np.clip(np.array(PAPER,float)[None,None,:]*(1+a[...,None]*.12),0,255).astype(np.uint8)); d=ImageDraw.Draw(img)
d.rectangle((34,34,W-35,H-35),outline=INK,width=7); d.rectangle((50,50,W-51,H-51),outline=RED,width=3)
def ft(s): return ImageFont.truetype(F,s)
# Kuh
body=Image.new('L',(W,H)); b=ImageDraw.Draw(body)
b.rounded_rectangle((210,215,1210,690),110,fill=255)
legs=[(235,345),(400,510),(690,800),(855,965),(1075,1185)]
for i,(x0,x1) in enumerate(legs): b.rectangle((x0,600,x1,915),fill=255)
b.polygon([(1080,240),(1290,170),(1300,400),(1130,520)],fill=255)
b.rounded_rectangle((1185,130,1480,400),70,fill=255)
b.polygon([(1205,190),(1120,130),(1130,215),(1200,245)],fill=255)
b.polygon([(1470,190),(1545,140),(1538,222),(1475,245)],fill=255)
d.line([(222,300),(150,360),(140,560)],fill=INK,width=20,joint="curve"); d.ellipse((112,540,168,640),fill=INK)
d.polygon([(1255,140),(1235,80),(1262,82),(1300,140)],fill=GOLD); d.polygon([(1385,140),(1425,80),(1398,82),(1345,140)],fill=GOLD)
d.pieslice((525,610,675,775),0,180,fill=PINK)
for x in (560,600,640): d.rounded_rectangle((x-9,755,x+9,795),8,fill=PINK)
img.paste(INK,(0,0),body)
x0,x1=legs[4]; d.rectangle((x0,665,x1,915),fill=RED)
for x0,x1 in legs: d.rectangle((x0-4,893,x1+4,922),fill=(20,17,15))
# Kopf: Augen schielen, Schnauze
for cx,px in ((1290,1302),(1390,1378)):
    d.ellipse((cx-34,195,cx+34,263),fill=CREAM); d.ellipse((px-12,220,px+12,244),fill=INK)
d.rounded_rectangle((1225,300,1500,420),55,fill=PINK)
for x in (1310,1415): d.ellipse((x-12,335,x+12,362),fill=INK)
d.arc((1300,350,1425,402),20,160,fill=INK,width=6)
# Wörter in der Kuh
free=np.array(body)>0
free[640:]=0; free[:,1190:]=0; free[:235]=0
free=np.array(Image.fromarray((free*255).astype(np.uint8)).filter(ImageFilter.MinFilter(15)))>0
occ=~free
def put(txt,size,col,center=None,pad=8,tries=9000):
    f=ft(size); q=f.getbbox(txt); w,h=q[2]-q[0],q[3]-q[1]
    m=Image.new('L',(w+2*pad,h+2*pad)); ImageDraw.Draw(m).text((pad-q[0],pad-q[1]),txt,font=f,fill=255)
    k=np.array(m.filter(ImageFilter.MaxFilter(2*pad-1)))>40; mh,mw=k.shape
    c=[(center[0]-mw//2,center[1]-mh//2)] if center else sorted([(R.randint(210,max(211,1200-mw)),R.randint(215,690-mh)) for _ in range(tries)],key=lambda p:abs(p[1]+mh/2-430)*2+abs(p[0]+mw/2-690)*.4)
    for x,y in c:
        if not (occ[y:y+mh,x:x+mw]&k).any():
            occ[y:y+mh,x:x+mw]|=k; img.paste(Image.new('RGB',m.size,col),(x,y),m); return True
    return False
assert put(T["title"],88,GOLD,center=(690,430))
SIZES=[50,50,46,38,42,46,42,40,34]  # wichtigste Wörter zuerst, danach kleiner werdend
miss=[]
for i,w in enumerate(T["words"]):
    size=SIZES[i] if i<len(SIZES) else max(20,33-(i-len(SIZES)))
    if not put(w,size,GOLD if i%5 in (1,3) else CREAM): miss.append(w)
print("ohne Platz:",miss)
for (x0,x1),t,c in zip(legs,T["legs"],[CREAM,GOLD,CREAM,GOLD,CREAM]):
    f=ft(39); q=f.getbbox(t); m=Image.new('L',(q[2]-q[0]+4,q[3]-q[1]+4)); ImageDraw.Draw(m).text((2-q[0],2-q[1]),t,font=f,fill=255); m=m.rotate(90,expand=True)
    img.paste(Image.new('RGB',m.size,c),((x0+x1)//2-m.size[0]//2,783-m.size[1]//2),m)
# Planvermerk
d.text((1380,520),T["report"],font=ft(28),fill=INK,anchor="mm"); d.line((1250,545,1510,545),fill=INK,width=4)
d.text((1250,585),T["target"],font=ft(34),fill=INK,anchor="lm"); d.text((1250,633),T["actual"],font=ft(34),fill=RED,anchor="lm")
d.line([(1285,730),(1238,752),(1205,758)],fill=RED,width=7); d.polygon([(1188,760),(1216,742),(1218,774)],fill=RED); d.line([(1330,655),(1318,705),(1285,730)],fill=RED,width=7,joint="curve")
# Stempel
s=Image.new('L',(430,120)); e=ImageDraw.Draw(s); e.rounded_rectangle((5,5,424,114),14,outline=255,width=8)
e.text((215,42),T["stamp"],font=ft(30),fill=255,anchor="mm"); e.text((215,84),T["stampSub"],font=ft(24),fill=255,anchor="mm")
sp=Image.fromarray((np.array(s)*np.clip(.8+a[300:420,300:730]*1.2,.45,1)).astype(np.uint8)).rotate(13,expand=True,resample=Image.BICUBIC).resize((330,157))
img.paste(Image.new('RGB',sp.size,RED),(1205,765),sp)
# Banner
d.rectangle((78,975,W-79,1110),fill=RED); f=ft(66); d.text((W//2,1042),T["banner"],font=f,fill=CREAM,anchor="mm")
# Alter: dunkle Ränder und Knicke
g=np.array(img,float); yy,xx=np.mgrid[0:H,0:W]
g*=np.clip(1.06-0.34*(((xx-W/2)/(W/2))**4+((yy-H/2)/(H/2))**4)/1.4,.6,1.05)[...,None]; g[:,W//2-1:W//2+1]*=.9; g[H//2-1:H//2+1]*=.92
Image.fromarray(np.clip(g,0,255).astype(np.uint8)).save(OUT)
