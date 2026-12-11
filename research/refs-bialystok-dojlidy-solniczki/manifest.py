from pathlib import Path
import csv
p=Path(__file__).parent
notes="""Rzędy aut na trawie na zachód od jezdni, pola i zadrzewienia|plac przy szwie
Zjazdy po obu stronach, cień drzew i szare dachy|rytm posesji
Zebry, czerwony przejazd, plac między żółtym i niebieskim dachem|węzeł Solniczki I
Żywopłoty, szereg małych drzew, luźne domy|ogrody
Pola po zachodniej stronie, pas drzew po wschodniej|krawędź lasu
Jasna droga z zachodu, domy po wschodniej stronie drogi głównej|Leśna
Jezdnia w głębokim cieniu koron, poprzeczna droga w lesie|porównanie M01
Otwarta polana z pojedynczymi drzewami i zjazd do czerwonego dachu|koniec lasu
Zebry, czerwony przejazd i poszerzenie przy ciemnym prostokącie|Solniczki II
Wąski odcinek wśród drzew, jasne pasy po bokach|most i dojścia
Skośny wlot, pasy poprzeczne i czerwony fragment ciągu bocznego|ustąpienie
Dwa przesunięte wloty, zebra i budynek przy drodze|węzeł południowy
Łuk pętli wokół trawiastej wyspy na wschód od osi|ruch autobusów
Prosty odcinek między polami, drzewa w odstępach|strefa 30 według PBF
Jasne zjazdy po obu stronach i fundament na wschodzie|szew południowy
Wąski plac z rzędami materiałów, dwa podłużne dachy i wjazd od północy|dostawa
Czerwone dachy, łuk podjazdu i drzewa przy drodze|Wiejska
Wąskie działki, długie budynki i dachy szare oraz czerwone|zagrody
Prosta ulica w dole kadru, ogródki i pasy upraw|granica parcel
Trójkątny układ dojazdów między domami|lokalny węzeł
Równoległe ulice, domy z ciemnymi dachami, pas pól|zachodnia zabudowa
Prostopadły wlot przy polu i szpaler wzdłuż drogi|Leśna
Samotny ciemny dach i jasna droga obok rzędów upraw|rozproszenie
Stawy i czerwone dachy przy zadrzewionym ogrodzie|punkt orientacyjny
Jasny trakt między zwartymi koronami|leśna droga
Skośna jasna droga, różne kolory dachów i ogrodzone działki|odnoga piaszczysta
Skrzyżowanie między długimi działkami i polami|dojazd na SW
Jezdnia z równoległym jasnym ciągiem i trawiastym odstępem|odcinek 10 t
Asfalt bez widocznej osi, indywidualne podjazdy|droga wschodnia
Droga na łuku i wąskie odgałęzienie prosto przez pola|rozwidlenie
Zacieniony łuk przy domach pośród drzew|widoczność na łuku
Wlot od północy, czerwone dachy i prostopadłe podjazdy|wylot wschodni"""
with (p/'manifest.csv').open('w',encoding='utf8',newline='') as f:
 w=csv.writer(f)
 w.writerow('id plik url źródło autor licencja data E2180 N2180 azymut opis zastosowanie'.split())
 for (k,x,y,s),n in zip(csv.reader((p/'centers.csv').open()),notes.splitlines(),strict=True):
  w.writerow([k,k+'.jpg','../../Data/SourceManifests/wave-offline-orto-bialystok-dojlidy-solniczki.json','ORTO '+s,'GUGiK','PGiK art. 40a ust. 2 pkt 1','2024-05-27',x,y,'nadir, góra N siatki',*n.split('|')])
 w.writerow(['M01','M01.jpg','https://www.mapillary.com/app/?pKey=1180776272371300','Mapillary','zsolt','CC BY-SA 4.0','2017-07-16',781927,586052,'15.79 compass_angle, odniesienie UNVERIFIED','Jezdnia bez widocznych linii, trawy, iglaste i liściaste drzewa, sterta gałęzi','skraj lasu'])
 for k,i,x,y,n in [('C01','10603375',781977.69,585811.04,'Żółty drewniany szczyt na cokole, okno poddasza, murowany budynek i przewody nad łąką'),('C02','10603379',782058.15,585439.2,'Siatka, duże drzewo, łaty asfaltu, drewniane zabudowania i czerwone dachy')]:
  w.writerow([k,i+'.jpg','https://commons.wikimedia.org/?curid='+i,'Wikimedia Commons','Krzysztof Kundzicz','CC BY-SA 3.0','2010-05-22',x,y,'UNVERIFIED',n,'historyczna typologia'])
