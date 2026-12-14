"""Static PC design proofs over unmodified Kamion captures. All fixture data WORKING_VALUE."""
from pathlib import Path
from functools import lru_cache
from PIL import Image, ImageDraw, ImageFont, ImageOps
import osmium, networkx as nx, math, os

A = Path(os.getenv('KAMION_CAPTURES',r'C:\Users\matma\Documents\Claude\kamion\artifacts'))
O = Path('artifacts/codex-ui-projekt2-s25')
O.mkdir(parents=True,exist_ok=True)
lab=A/'mirrors-trailer-s24/iter/b1/lab-combo-34.png'
rear=A/'codex-trailer-merge-s25/unity-after'
cab=A/'mirrors-trailer-s24/r2/after/truck-side.png'
side=rear/'clear/trailer-side.png'
road=A/'codex-petla-odbior-s25'
frames=[road/'s8-clear-run/drive_t0444.png',road/'tykocin-overcast-run/drive_t0361.png']
W='#fafaf4'
mut='#bbcacd'
ink='#122029'
amber='#ffbe49'
paper='#f2f1e5'
blue='#074f78'
rust='#a1321b'
@lru_cache(None)
def font(n,b):
    return ImageFont.truetype('game/Assets/_Project/UI/Resources/Fonts/Inter-'+('SemiBold' if b else 'Regular')+'.otf',n)
def text(x,y,s,n=16,c=W,b=False,r=False):
    d.text((x,y),s,c,font(n,b),anchor='rm' if r else 'lm')
def box(x,y,w,h,c=ink):
    d.rectangle((x,y,x+w-1,y+h-1),c)
def line(x,y,X,Y,c='#506169',w=1):
    d.line((x,y,X,Y),c,w)
def photo(src,x,y,w,h):
    im.paste(ImageOps.fit(Image.open(src).convert('RGB'),(w,h)),(x,y))
def start(src):
    global im,d
    im=Image.new('RGB',(1920,1080))
    d=ImageDraw.Draw(im,'RGBA')
    photo(src,0,0,1920,1080)
def save(name):
    im.save(O/(name+'.png'))
def tag(x,y,t,col=amber):
    w=round(font(14,True).getlength(t))+22
    box(x,y-14,w,28,col)
    text(x+11,y,t,14,ink,True)
def object_icon(x,y,k,c):
    # pallet, clock, fuel pump and document
    paths=[
    [[(0,20),(22,20)],[(2,16),(2,3),(20,3),(20,16),(2,16)],[(11,3),(11,10)]],
    [[(11,5),(11,12),(16,14)]],
    [[(0,21),(15,21)],[(2,21),(2,2),(13,2),(13,21)],[(2,10),(13,10)],[(13,13),(16,13),(16,18),(20,18),(20,6),(17,3)]],
    [[(3,1),(15,1),(20,6),(20,22),(3,22),(3,1)],[(7,10),(16,10)],[(7,15),(16,15)]]]
    if k==1:d.ellipse((x,y,x+22,y+22),outline=c,width=2)
    for p in paths[k]:d.line([(x+i,y+j) for i,j in p],c,2)
ways=[]
graph=nx.Graph()
classes='residential unclassified tertiary secondary primary trunk motorway'.split()
class Roads(osmium.SimpleHandler):
    def way(self,w):
        k=w.tags.get('highway','').split('_')[0]
        if k not in classes:return
        p=[(n.lon,n.lat) for n in w.nodes if n.location.valid()]
        if not p or not (22.61<p[0][0]<23.33 and 52.96<p[0][1]<53.38):return
        ways.append((classes.index(k),p))
        for a,b in zip(p,p[1:]):
            graph.add_edge(a,b,weight=math.hypot((a[0]-b[0])*0.6,a[1]-b[1])/(classes.index(k)+2))
Roads().apply_file(str(next(Path('Data/raw/osm').glob('podlaskie-*.osm.pbf'))),locations=True)
def near(x,y):
    return min(graph,key=lambda a:math.hypot((a[0]-x)*.6,a[1]-y))
route=nx.shortest_path(graph,near(23.155,53.151),near(22.773,53.206),'weight')
print(len(ways),len(route))
def atlas(x,y,w,h,light=False,small=False):
    m=Image.new('RGB',(2*w,2*h),'#e1e4d8' if light else '#1a2a31')
    g=ImageDraw.Draw(m)
    scale=w*(27 if small else 3.48)
    def xy(a,b):
        return round(w+(a-(23.128 if small else 22.965))*scale),round(h-(b-(53.15 if small else 53.158))*scale/.6)
    for k,p in sorted(ways,key=lambda t:t[0]):
        X,Y=xy(*p[0])
        if not -w<X<3*w or not -h<Y<3*h:continue
        g.line([xy(*a) for a in p],(['#bec6bb','#9ca89f','#85928a'] if light else ['#384950','#617177','#9eadae'])[min(k//2,2)],1+k+(2 if small else 0))
    r=[xy(*a) for a in route]
    for c,l in [(W if light else ink,20),(blue if light else amber,11)]:g.line(r,c,l,joint='curve')
    for X,Y in [r[0],r[-1]]:
        g.ellipse((X-17,Y-17,X+17,Y+17),fill=blue if light else amber,outline=W,width=5)
    im.paste(m.resize((w,h),Image.Resampling.LANCZOS),(x,y))
    if not small:
        for a,b,t in [(22.773,53.206,'Tykocin'),(23.155,53.151,'Białystok'),(22.887,53.119,'Choroszcz'),(23.036,53.207,'Dobrzyniewo'),(22.881,53.255,'Krypno'),(23.08,53.074,'Klepacze'),(22.755,53.158,'Jeżewo')]:
            X,Y=xy(a,b)
            if 25<Y/2<h-24:
                d.text((x+X//2,y+Y//2-20),t,ink if light else W,font(18 if t in ['Białystok','Tykocin'] else 14,True),anchor='mm',stroke_width=3,stroke_fill='#e1e4d8' if light else '#1a2a31')
    text(x+10,y+h-15,'© OpenStreetMap contributors',11,ink if light else W,True)
offers=[
('07:15','Tykocin','Opakowania','12,4','480'),
('07:35','Choroszcz','Płyty meblowe','18,0','320'),
('08:00','Jeżewo','Papier','16,2','410'),
('08:20','Klepacze','Skrzynie','7,8','290'),
('09:10','Dobrzyniewo','Ceramika','19,4','370'),
('09:40','Krypno','Palety','6,1','440')]
def header(title):
    box(0,0,1920,64,'#101d24f6')
    text(44,32,'Kamion',20,amber,True)
    text(174,32,title,17,W,True)
    text(1870,32,'Białystok    /    Baza transportowa          •          Wtorek     06:52          •          8 240,00 zł',16,W,True,True)
def panel(x,y,w,h,title,ref):
    box(x,y,w,h,'#101c22ed')
    box(x,y,w,51,'#263941')
    text(x+22,y+26,title,18,W,True)
    text(x+w-22,y+26,ref,14,amber,True,True)
def rows(x,y,w,pairs,step=42):
    for a,b in pairs:
        text(x,y,a,15,mut)
        text(x+w,y,b,16,W,True,True)
        line(x,y+step//2,x+w,y+step//2)
        y+=step
def action(x,y,w,s,col=amber):
    box(x,y,w,50,col)
    text(x+18,y+25,s,17,ink if col==amber else W,True)
    text(x+w-18,y+25,'Enter',14,ink if col==amber else W,True,True)
def barcode(x,y):
    for i in range(75):
        n=(i*i+3*i+1)%7
        if n<4:box(x+i*3,y,1+n%3,30,ink)
def sheet(x,y,w,h,title):
    box(x+6,y+7,w,h,'#15212b73')
    box(x,y,w,h,paper)
    for j in range(y+16,y+h-8,28):d.ellipse((x+7,j,x+14,j+7),fill='#71786f')
    line(x+23,y,x+23,y+h,'#b1b2a7')
    text(x+44,y+36,title,19,ink,True)
    barcode(x+w-246,y+18)
    line(x+24,y+70,x+w-1,y+70,ink,2)
def field(x,y,w,label,value):
    text(x,y,label,13,ink,True)
    text(x,y+27,value,18,blue,True)
    line(x,y+52,x+w,y+52,'#abb4ad')
def base(b):
    start(lab)
    if not b:
        header('Dyspozytornia   /   Plac')
        panel(48,132,516,420,'Plan pracy','Zmiana  01')
        for i,s in enumerate(['Giełda zleceń','Przewozy w toku','Karta pojazdu','Ewidencja kierowcy','Ustawienia','Zapis i wyjście']):
            y=222+i*57
            if not i:box(48,y-27,516,54,amber)
            text(72,y,'0'+str(i+1),14,ink if not i else mut,True)
            text(124,y,s,17,ink if not i else W,True)
            if i<2:text(540,y,['6 ofert','Brak'][i],15,ink if not i else mut,True,True)
        panel(48,576,516,342,'Obsada stanowiska','B 04')
        for i,(src,t,u) in enumerate([(cab,'Trakt   /   4×2','Ciągnik siodłowy'),(side,'Kurtyna   /   3 osie','Naczepa podpięta')]):
            y=646+i*102
            photo(src,70,y,154,88)
            text(245,y+25,t,17,W,True)
            text(245,y+57,u,15,mut)
        object_icon(72,866,2,amber)
        text(110,878,'Paliwo    342 l             Przebieg    48 216 km',16)
        action(48,938,516,'Przeglądaj oferty')
        box(1240,947,630,58,'#101c22ed')
        object_icon(1262,964,1,amber)
        text(1300,976,'Najbliższy załadunek     07:15       Tykocin      /      Rampa 04',16)
    else:
        sheet(65,118,548,810,'Karta wyjazdu')
        field(111,222,472,'01    Miejsce i czas','Białystok    /    Wtorek, 06:52')
        field(111,305,472,'02    Kierowca','Zmiana poranna    •    8 240,00 zł')
        for i,(src,t,s) in enumerate([(cab,'Ciągnik   04','Trakt   4×2'),(side,'Naczepa   12','Kurtyna   3 osie')]):
            y=381+119*i
            photo(src,111,y,180,102)
            text(315,y+28,t,15,ink,True)
            text(315,y+65,s,18,blue,True)
        field(111,646,472,'03    Dyspozycja','Wybierz ładunek na mapie')
        action(111,730,472,'Otwórz mapę ofert',blue)
        for i,t in enumerate(['Ewidencja przewozów','Ustawienia','Zakończ grę']):
            text(111,811+i*39,t,16,ink,True)
            text(580,811+i*39,['F4','F5','Esc'][i],14,blue,True,True)
        for X,Y,z,t in [(880,470,721,'12    Kurtyna    /    Pusta'),(1530,501,1380,'04    Trakt    /    342 l')]:
            line(X,Y,X,263,W,2)
            d.ellipse((X-6,Y-6,X+6,Y+6),fill=W)
            box(z,217,265,48,ink)
            text(z+18,241,t,16,W,True)
    save(('list' if b else 'dysp')+'-baza')
