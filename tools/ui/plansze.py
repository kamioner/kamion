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
land=[]
ways=[]
graph=nx.Graph()
classes='residential unclassified tertiary secondary primary trunk motorway'.split()
class Roads(osmium.SimpleHandler):
    def way(self,w):
        k=w.tags.get('highway','').split('_')[0]
        natural=w.tags.get('natural',w.tags.get('landuse',w.tags.get('waterway')))
        if natural in ('water','river','wood','forest','residential') and w.nodes and w.nodes[0].location.valid():
            if 22.61<w.nodes[0].lon<23.33 and 52.96<w.nodes[0].lat<53.38:
                land.append((natural,[(n.lon,n.lat) for n in w.nodes if n.location.valid()]))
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
    scale=w*(27 if small else 3.00)
    center=route[19] if small else (22.965,53.158)
    def xy(a,b):
        return round(w+(a-center[0])*scale),round(h-(b-center[1])*scale/.6)
    for nature,p in land:
        points=[xy(*a) for a in p]
        if len(points)<3:continue
        color=('#93bccc' if light else '#32607a') if nature in ('river','water') else (('#cccfc6' if light else '#304048') if nature=='residential' else ('#bdd2b6' if light else '#223d39'))
        if nature=='river':g.line(points,color,5)
        elif p[0]==p[-1]:g.polygon(points,color)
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
    box(x+3,y+h-26,185,24,paper if light else ink)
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
        n=(i*i+3*i+1+i//3)%7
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
        sheet(56,74,540,214,'Karta wyjazdu')
        field(102,176,462,'01    Białystok    /    Wtorek, 06:52','Zmiana poranna                      8 240,00 zł')
        text(102,262,'F4    Ewidencja          F5    Ustawienia          Esc    Wyjście',15,ink,True)
        box(56,870,1808,156,paper)
        for i,(src,t,s) in enumerate([(cab,'F2    Ciągnik   04','Trakt   4×2'),(side,'F3    Naczepa   12','Kurtyna   3 osie')]):
            x=80+i*480
            photo(src,x,890,206,116)
            field(x+226,925,208,t,s)
        line(1038,888,1038,1008,'#abb4ad')
        field(1070,925,356,'02    Dyspozycja    /    6 ofert','Najbliższy załadunek    07:15')
        action(1462,921,370,'Otwórz mapę ofert',blue)
        for X,Y,z,t in [(880,470,721,'12    Kurtyna    /    Pusta'),(1530,501,1380,'04    Trakt    /    342 l')]:
            line(X,Y,X,263,W,2)
            d.ellipse((X-6,Y-6,X+6,Y+6),fill=W)
            box(z,217,265,48,ink)
            text(z+18,241,t,16,W,True)
    save(('list' if b else 'dysp')+'-baza')

def market(b):
    start(lab)
    if not b:
        header('Dyspozytornia   /   Giełda zleceń')
        panel(48,154,730,631,'Odjazdy z Białegostoku','Wtorek    /    6 ofert')
        cols=[72,182,373,633,750]
        for j,t in enumerate(['Załadunek','Rozładunek','Towar','Masa (t)','Fracht (zł)']):
            text(cols[j],242,t,14,mut,True,j>2)
        for i,row in enumerate(offers):
            y=300+i*71
            if not i:box(48,y-35,730,70,amber)
            for j,t in enumerate(row):text(cols[j],y,t,17,ink if not i else W,j<2 or j==4,j>2)
            line(70,y+35,755,y+35)
        text(72,740,'F    Tylko kurtyna                 Tab    Sortuj po stawce                 Esc    Plac',15,mut)
        panel(48,812,730,174,'Przydział','Stanowisko  B 04')
        photo(side,68,872,180,102)
        text(269,901,'Kurtyna   /   3 osie',16,W,True)
        text(269,944,'22 palety    •    12,4 t',15,mut)
        action(478,897,278,'Przyjmij kurs')
        panel(1090,478,780,508,'Białystok   –   Tykocin','S8   /   671')
        atlas(1090,529,780,363)
        text(1112,924,'07:15    Rampa 04      –      08:10    Magazyn 02',17,W,True)
        text(1112,959,'Trasa poglądowa         36 km         Kurtyna         Rozładunek boczny',15,mut)
    else:
        sheet(65,118,1120,830,'Mapa załadunków     /     Białystok')
        atlas(89,190,1096,623,True)
        for i,(a,b1,t,u,v) in enumerate([(22.773,53.206,'Tykocin',-70,-82),(22.887,53.119,'Choroszcz',-80,22),(22.755,53.158,'Jeżewo',-64,35),(23.08,53.074,'Klepacze',-34,18),(23.036,53.207,'Dobrzyniewo',-60,-80),(22.881,53.255,'Krypno',22,18)]):
            x=round(637+(a-22.965)*1644)
            y=round(501-(b1-53.158)*2740)
            c=blue if not i else ink
            line(x,y,x+u+40,y+v+19,c,2)
            box(x-4,y-4,9,9,c)
            box(x+u,y+v,144,38,c)
            text(x+u+10,y+v+19,offers[i][0]+'    '+offers[i][-1]+' zł',15,W,True)
        text(114,853,'Wybierz stawkę na mapie',17,ink,True)
        text(114,900,'Tab    Następna oferta                F    Rodzaj naczepy                Esc    Karta wyjazdu',15,blue,True)
        sheet(1292,368,570,580,'Zlecenie  041')
        for i,(a,t) in enumerate([('01    Nadanie    /    07:15','Białystok    •    Rampa 04'),('02    Odbiór    /    08:10','Tykocin    •    Magazyn 02'),('03    Ładunek    /    Kurtyna','Opakowania    •    22 palety    •    12,4 t'),('04    Trasa poglądowa    /    36 km','S8    /    671                     480,00 zł')]):
            field(1340,476+93*i,490,a,t)
        action(1340,852,490,'Podpisz zlecenie',blue)
    save(('list' if b else 'dysp')+'-oferty')
def arrow(x,y):
    d.line([(x,y+41),(x,y+20),(x+18,y+3)],W,6)
    d.polygon([(x+3,y),(x+23,y-3),(x+21,y+17)],W)
def hud(b,weather):
    start(frames[weather])
    dist,street=[('670 m','gen. Władysława Andersa'),('370 m','gen. Stanisława Maczka')][weather]
    if not b:
        box(18,704,354,362,'#101c22fc')
        arrow(49,730)
        text(104,738,dist,23,amber,True)
        text(104,765,'Prawym pasem',16,W,True)
        atlas(26,795,338,210,False,True)
        dx=(route[20][0]-route[19][0])*.6
        dy=route[19][1]-route[20][1]
        length=math.hypot(dx,dy)
        d.polygon([(195+(i*dx-j*dy)/length,900+(i*dy+j*dx)/length) for i,j in [(22,0),(-16,14),(-10,0),(-16,-14)]],W,outline=ink,width=2)
        text(36,1035,street,15,W,True)
        box(1244,972,644,79,'#101c22ee')
        object_icon(1262,999,1,amber)
        text(1305,997,'Tykocin      08:04',18,W,True)
        text(1305,1027,'Do celu   31 km',15,mut)
        line(1500,986,1500,1038)
        text(1528,997,'Czas jazdy     00:14',16,amber,True)
        text(1528,1027,'Rozładunek   08:10',15,mut)
        tag(1770,1011,'I   HUD')
    else:
        box(18,708,340,358,ink)
        box(24,714,328,94,blue)
        arrow(48,739)
        text(100,742,dist,24,W,True)
        text(100,779,'Prawym pasem',16)
        box(24,808,328,252,paper)
        text(42,836,'041     /     Tykocin',18,blue,True)
        line(42,859,330,859,ink)
        for i,t in enumerate(['Białystok    •    Rampa 04',street,'S8   /   Jeżewo','671   /   Magazyn 02']):
            y=886+i*39
            if i<3:line(53,y,53,y+39,blue,2)
            d.ellipse((47,y-6,59,y+6),fill=rust if i==1 else blue)
            text(76,y,t,15,rust if i==1 else ink,i==1)
        box(1394,958,482,90,paper)
        object_icon(1414,976,3,blue)
        text(1454,987,'Odbiór   08:10      /      Do celu   31 km',16,ink,True)
        text(1454,1020,'Przyjazd   08:04             M    Mapa',16,blue,True)
    box(550,1006,150,55,ink)
    text(567,1034,'K    Klakson',15,W,True)
    d.ellipse((276,729,340,793),fill=W,outline='#bd2119',width=6)
    text(293,762,'70',24,ink,True)
    save(('list' if b else 'dysp')+'-hud'+('-overcast' if weather else ''))
def receipt(b):
    start(rear/('overcast' if b else 'clear')/'trailer-34.png')
    if not b:
        box(0,0,1920,64,'#101d24ef')
        text(50,32,'Kamion      /      Ewidencja przewozów      /      041',17,W,True)
        text(1865,32,'Tykocin    •    Magazyn 02        Wtorek    08:06',16,amber,True,True)
        panel(48,130,570,696,'Potwierdzono odbiór','041   /   Tykocin')
        for i,(t,s,k) in enumerate([('07:15','Białystok    /    Załadunek',0),('07:28','Wyjazd z bazy',1),('08:04','Wjazd do magazynu',1),('08:06','Odbiór bez zastrzeżeń',3)]):
            y=230+61*i
            object_icon(78,y-11,k,amber)
            text(128,y,t,17,W,True)
            text(229,y,s,16)
        rows(78,479,511,[('Opakowania','22 palety    /    12,4 t'),('Uszkodzenia','Brak'),('Fracht','480,00 zł'),('Paliwo    /    11 l','− 66,00 zł'),('Opłaty','− 12,00 zł')],48)
        text(78,754,'Wynik kursu',18,W,True)
        text(589,754,'+ 402,00 zł',22,amber,True,True)
        action(48,853,570,'Wyszukaj ładunek powrotny')
        box(48,917,570,60,ink)
        text(71,947,'Esc    Plac                                  Saldo     8 642,00 zł',16)
    else:
        sheet(58,89,768,892,'List przewozowy     /     041')
        field(111,208,321,'01    Nadawca','Białystok    •    Rampa 04')
        field(463,208,329,'02    Odbiorca','Tykocin    •    Magazyn 02')
        field(111,304,681,'03    Przedmiot przewozu','Opakowania      /      22 palety      /      12 400 kg')
        field(111,401,321,'04    Załadunek','Wtorek     07:15')
        field(463,401,329,'05    Odbiór','Wtorek     08:06')
        for i,(a,t) in enumerate([('06    Fracht','480,00 zł'),('07    Paliwo    /    11 l','− 66,00 zł'),('08    Opłaty','− 12,00 zł'),('09    Do księgi','+ 402,00 zł')]):
            y=506+i*50
            text(111,y,a,16,ink,True)
            text(788,y,t,18,blue,True,True)
            line(111,y+24,788,y+24,'#abb4ad')
        d.rectangle((111,733,423,810),outline=rust,width=3)
        text(128,758,'Przyjęto bez zastrzeżeń',18,rust,True)
        text(128,787,'Magazyn 02    /    Tykocin    08:06',14,rust,True)
        field(461,751,327,'10    Saldo po kursie','8 642,00 zł')
        action(111,860,678,'Zaksięguj i zamknij',blue)
        text(111,946,'F4    Historia przewozów                         Esc    Wróć do pojazdu',15,ink)
    save(('list' if b else 'dysp')+'-odbior')
for b in (0,1):
    base(b)
    market(b)
    receipt(b)
    for weather in (0,1):hud(b,weather)

def board(name,groups,width):
    global im,d
    h=width*9//16
    im=Image.new('RGB',(4*(width+12)+12,len(groups)*(h+68)+12),ink)
    d=ImageDraw.Draw(im)
    for i,(label,paths) in enumerate(groups):
        y=i*(h+68)
        text(14,y+30,label,20,amber if i else W,True)
        for j,path in enumerate(paths):photo(path,12+j*(width+12),y+56,width,h)
    save(name)
screens=['baza','oferty','hud','odbior']
groups=[('Przed    /    Puls, Kwit, Dolina, Zmiana',[A/'codex-ui-projekt-s25'/p/(s+'.png') for p,s in zip(['puls','kwit','dolina','zmiana'],['baza','oferty','hud','kwit'])])]
for key,title in [('dysp','Dyspozytornia'),('list','List przewozowy')]:
    groups.append((title+'     /     Plac, giełda, jazda, odbiór',[O/(key+'-'+s+'.png') for s in screens]))
board('porownanie',groups,800)
for i,f in enumerate(frames):
    suffix='-overcast' if i else ''
    weather='overcast' if i else 'clear'
    start(f)
    save(weather+'-przed')
    board(weather+'-kontrola',[('High    /    '+weather+'    /    Player #12, Dyspozytornia, List przewozowy, VQA naczepy',[f,O/('dysp-hud'+suffix+'.png'),O/('list-hud'+suffix+'.png'),rear/weather/'trailer-34.png'])],640)
for f in list(O.glob('*.png')):
    im=Image.open(f)
    im.thumbnail((960,960))
    im.save(O/(f.stem+'.jpg'),quality=92)
