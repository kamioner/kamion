from plansze import *
notes="""Czerwone dachy z lukarnami, szeroki trawnik i przewody nad asfaltem|pierzeja domów
Jasny mur i szpaler iglastych po lewej, prostokątna jasna bryła po prawej|ogrodzenia
Ciemne auto przy krawędzi, chodnik i kwitnące krzewy przy bramie|detal posesji
Rozwidlenie gruntowych ścieżek, krzyż i kamień wśród drzew|zachować wolną polanę
Kocie łby wokół kamienia, krzyż z tabliczką i kwiaty|skala miejsca pamięci
Szare skarpy z trawiastą przełęczą za drogą|archiwalny profil terenu
Asfalt z liniami przerywanymi, oprawa na wysięgniku i siatka|oświetlenie historyczne
Biały kościół z czerwonym dachem, wieżyczką i zebrą przed murem|dominanta ulicy
Trawiasta skarpa, znak przejścia w jaskrawej ramie i znak ustąpienia|wlot leśny
Różowawa krawędź ciągu przy gęstym podszycie i wysokich pniach|skraj lasu
Czerwono-szara hala, pas okien, siatka i dwa bębny|magazyn
Żółto-grafitowa hala z wysokim pasem okien, bruk i ogrodzenie|podział elewacji
Szara niska hala dwuspadowa, ukośne stężenia bramy i pusty plac|brama
Jasna hala z grafitową attyką i pionowymi oknami, poziome pręty bramy|wjazd""".splitlines()
ort="""Domy i trawniki po południowej stronie ukośnej jezdni|Ciołkowskiego
Koniec zabudowy, przejście i ścieżka przy lesie|próg lasu
Jezdnia w głębokim cieniu koron|prześwit
Wlot skośny do osi leśnej, łuk na trawiastym klinie|STOP
Rondo z jasnym pierścieniem i trójkątnymi wyspami|separacja
Zielony autobus na placu i zjazd przy jasnej hali|pętla
Wloty boczne i niezabudowana działka|pobocza
Zmiana kierunku jezdni między domami|łuk
Ogrody i jasny wlot od wschodu|zjazd
Rozszerzenie przy bocznej ulicy, ukośny dojazd|szew południowy
Hala przy lesie i droga na zachód|Przemysłowa
Dwie hale, panele na dachu i rozdzielone wjazdy|bramy
Składowanie na zewnątrz i plac między budynkami|zaplecze
Ukośny szereg budynków przy placu o brunatnej nawierzchni|skład
Jasny plac i pojazdy po zachodniej stronie drogi|dostawy
Podłużna hala i pojazdy w cieniu|weryfikacja dojazdu
Rozdzielone wloty i skraj lasu przy rondzie|wlot północny
Ciemny pas jezdni w zwartym lesie|ciągłość koron
Czterowlotowe skrzyżowanie i utwardzony narożnik|przekrój lokalny
Regularne rzędy nagrobków i pas drzew|wykluczyć generację placów""".splitlines()
assert [str(v[0]) for v in photos]=="""1666576493542215 2568625773442985 566240754360474 b8b97887-e204-4c13-8764-ae49241ad5a7 68ed5b23-adc6-44de-a6f1-6ff4a060c5dc 5343774 15952281 15952271 148541792 148541793 148498778 148498776 148498772 148498767""".split()
photos[5][5]='2008-05-22'
with (p/'manifest.csv').open('w',encoding='utf8',newline='') as h:
 w=csv.writer(h)
 w.writerow('id plik_lub_url źródło autor licencja data E2180 N2180 azymut co_widać zastosowanie SHA256_lokalny'.split())
 for v,note in zip(photos,notes,strict=True):
  w.writerow(v+note.split('|')+[hashlib.sha256((raw/(str(v[0])+'.jpg')).read_bytes()).hexdigest()])
 for i,((x,y),note) in enumerate(zip(centers,ort,strict=True),1):
  u,v=round(x*10.24),round(y*10.24)
  f=p/('O%02d.jpg'%i)
  im.crop((u-260,v-260,u+260,v+260)).save(f,quality=95)
  w.writerow([f.stem,f.name,'Geoportal ORTO','GUGiK','art. 40a ust. 2 pkt 1 PGiK','2024-05-26',783115+u/4,595199-v/4,'nadir / N siatki u góry',*note.split('|'),hashlib.sha256(f.read_bytes()).hexdigest()])
