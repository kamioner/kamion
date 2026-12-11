# Dojlidy-Kolonia • dossier dla generatora

**Priorytet** — prowadzić próbę od zachodu południową jezdnią Kuronia, na światłach w prawo na południowy wschód, dalej Suchowolca → Zabłudowska. Nie przedłużać nazwy Kuronia do Zabłudowskiej. UNVERIFIED dla zestawu ciężarowego, bez kontroli relacji zakazów i obwiedni ruchu. Alternatywa na północ ma ograniczenia.

## Materiał i dokładność

- SOURCED [O] © OpenStreetMap contributors, [ODbL 1.0](https://www.openstreetmap.org/copyright). Baza pochodna osm.csv na tej samej licencji. Lokalny podlaskie-261108.osm.pbf, wybrane tagi i pełne geometrie przecinające pole, n = node, w = way, bez relacji. Filtr pierwszego punktu z buforem 0,02° może pominąć długie obiekty. Kierunek forward zgodny z WKT. E,N w EPSG:2180. Rejestr regions.py [781067,589055,783115,591103].
- SOURCED [G0–8] Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl). RGB 0,25 m z 27.05.2024, cztery URL i daty w Data/SourceManifests/wave-offline-orto-bialystok-dojlidy-kolonia.json. G0 = o0.jpg itd., północ u góry. Wyłącznie pomiary, LEGAL_REVIEW_REQUIRED.
- SOURCED [M] Urząd Miejski w Białymstoku, [Drogi_osie](https://services6.arcgis.com/jN5LJsqeW33UjdlH/arcgis/rest/services/Drogi_osie/FeatureServer/0), zapytanie 12.12.2026 po obwiedni WGS84, 102 rekordy przed przycięciem, aktualność geometrii UNVERIFIED. Lokalna kopia drogi_osie.geojson nie obejmuje pola. Licencja nieokreślona, tylko porównanie. Odległości od najbliższej osi miejskiej mierzone w metrach.
- SOURCED [F] numery manifest.csv, Mapillary [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/), autorzy i daty w rekordach. Pliki, mozaika, wycinki i arkusze s0/9/18/27.jpg w Data/raw/refs/refs-bialystok-dojlidy-kolonia/ poza Git. Arkusze czytać wierszami od F1/10/19/28. Bez użycia obrazów i marek w grze. Okolica oznacza bliskość osi do 19 m, nie identyfikację jezdni. F20 pokazuje dwie jezdnie i najpewniej Kuronia mimo pozycji przy Eliasza. Azymut API compass_angle w stopniach, odniesienie magnetyczne/geograficzne UNVERIFIED. F1 ma kierunek niespójny z osią, nie kopiować automatycznie.
- Odtwarzanie z katalogu repo przez wskazany wgpy.cmd -B kolejno dla extract.py (PBF i mozaika), photos.py (UM i kontrola pobranych plików), check.py (arkusze, pomiary). Wymagany istniejący katalog raw pakietu. Brakujące kadry można pobrać z URL manifestu, wyniki API mogą się zmienić.

## Przekroje i rozbieżności

SOURCED [O,G,F]. Liczby przejść poniżej to węzły highway=crossing do 2 m od osi, rozdzielone jezdnie i azyle mogą dawać kilka węzłów. Współrzędne w pomiary.txt. Brak liczby pasów w O pozostawić jako UNVERIFIED, proponowane przekroje ESTIMATED.

|Oś|Wnioski i kontrola|
|---|---|
|Kuronia • 10|Asfalt 50, lit=yes, 2×2. Na W w236885860 do środka, w275244659 na zachód. Kalicińskiego i Eliasza w275238286/655/657/666 (pełne ID w CSV z prefiksem 275244 dla trzech ostatnich) trzy pasy L / prosto / prosto+P. Do świateł w253839996 L / prosto / P. G2,8 potwierdzają zebry na obu jezdniach. F4,23.|
|Suchowolca • 8|G0 sygnalizacja przy Plażowej, cztery n12620351934–37 i przejścia sterowane. w279864415 i 418 po trzy pasy L / prosto / P. SE w1363058823 pięć łącznie, potem w279864420 2+1, krótkie skręty w279864414 i 412. F10 pokazuje dwa przeciwne pasy względem kamery, podczas gdy w279864420 wskazuje dwa ku SE. Pozycja F10 blisko końca odcinka. G7 w cieniu koron, kierunek podziału UNVERIFIED, sprawdzić przed przypisaniem.|
|Zabłudowska • 2|w210488456 od 782466/590296, 50, brak lanes. G6 i F11–15 wskazują ESTIMATED 1+1 z klinami i azylami, nie modelować zakreskowania jako pasa.|
|Stoczni Gdańskiej • 6|G4 potwierdza czterowlotowe rondo, ESTIMATED jeden pas obwiedni. Z zachodu w625543653 wjazd, 649 wyjazd, ze wschodu 651 wjazd, 655 wyjazd (prefiks 625543). Dalej ESTIMATED 1+1, lokalnie 50.|
|Dojlidy Górne • 4|G5 wąska pojedyncza jezdnia, ESTIMATED po jednym kierunku bez wydzielonego skrętu przy Grabowej. O miejscami 40.|
|Grabowa • 3|w171563407 asfalt 30 bez chodnika i światła, od 781302/589109 w977514042 50. F16–19 i G5 różne otoczenie. Zebra na zachodnim ramieniu T.|
|Eliasza • 1|G8 wlot przesunięty względem drogi zakładowej, G3 asfalt przy halach, ESTIMATED 1+1. Nie rozszerzać oneway z prywatnej pętli na ulicę.|

**Różnice przy automatyzacji.** [G0] rozdzielenie jezdni i kliny w obrębie skrzyżowania, w279864419 bez lanes. [G4] fizyczne wyspy na dojazdach, same linie dróg nie dają ich kształtu. [G6] malowane wydzielenia niewyrażone przez lanes. [G7,F27] szerokie pobocze przystankowe przy cmentarzu, [F5] historyczna zatoka przy Kuronia, brak bus_bay w wyciągu. Nie dodawać zatoki przy każdym bus_stop. To luki szczegółowości, nie stwierdzono pewnego przesunięcia całej osi względem orto.

**Ograniczenia [O].** NW w210488455, w279864415, w279864419 hgv=no i maxweight=3.5. B-5 n13429238122 781707/590904 forward. maxaxleload=11.5 również na odcinkach DK19 ku SE. Tagi masy i nacisku nie dowodzą konkretnych tarcz B-18 i B-19. B-16, wyjątki i faktyczne oznakowanie masy UNVERIFIED. STOP n2583904738 781208/590941 backward, tarcza B-20 UNVERIFIED. Nie traktować braku tagów jako zgody.

## Fikcyjne zlecenia

SOURCED [O,M,G]. ESTIMATED R to promień okręgu przez trzy kolejne punkty osi OSM (abc/4A), nie promień krawężnika ani wymagany promień pojazdu. Szerokości otwarcia, zgoda, skrajnia i wykonalność skrętu UNVERIFIED dla wszystkich.

1. **Skład Północny** w318838827 [G1]. Od Kuronia 781593/590659 na zachód w482308218 między wodą a parkingiem. Brama n4751530085 781417/590685, dalej prywatna w210868225. M droga wewnętrzna 1,3 m od bramy. Ciężarówki przy jezdni, zbiorniki i stosy po stronie hali. Nie kierować na szlaban parkingu 781446/590712. Łuk dojazdu przy 781495/590689 R≈136 m, w samej bramie brak próbek skrętu. Pierwszy wybór do próby.
2. **Hala Południe** w234838470 [G2]. Z Kuronia na południe Kalicińskiego w614216215, w prawo w984030316 przy 781351/590221 (M 0,2 m). Brama 781339/590221 i szlaban 781331/590221. Za nimi plac po zachodniej stronie, przy 781300/590223 R≈10 m z ostrego załamania polilinii. Oś M kończy pokrycie dojazdu na ulicy, przy bramie dystans 12,1 m. Nie mylić z prywatnym wjazdem 781198/590339.
3. **Magazyn Pod Łąką** w884075752 [G3]. Z Eliasza 781724/590334 (M 0,4 m) w1383342216 przez 781692/590330, dalej jednokierunkowa w1080552983 na zachód i północ, wyjazd 781672/590421 → w1383342215. Prywatne 10 km/h. M od bram 31,8 i 35,2 m. G3 widać korytarz między halami, nie rozstrzyga kierunku. R≈6,2 m przy 781581/590325 i 8,5 m przy 781563/590406. Wstrzymać zlecenie do testu naczepy.

## Scenografia i kamery

SOURCED [F1,4,20,25,G1–3] niskie hale o dużym rzucie, jasnoszare i białe płaskie dachy, rytm świetlików i ciemnych paneli, miejscami czerwony pas, lekkie ogrodzenia. Na medianie pary wygiętych ramion. Składowiska z F3,21,24 są z 2017 r., nie utrwalać jako współczesnych. [G4–5,F14,32,34] wolnostojące domy, małe budynki w głębi parcel, dachy dwu- i wielospadowe czerwone, grafitowe i szare, zieleń przy płotach. Liczba kondygnacji UNVERIFIED. [F7–9,27,29,G7] przy cmentarzu zostawić ogrodzenie i szeroki chodnik, pojedyncze łukowe oprawy, czerwone wiaty. [F11,16–19,31–32] białe pnie i luźne korony przy DK19, na Grabowej gęsty las mieszany. Brzozy i sosny ESTIMATED, gatunki UNVERIFIED. Nie powtarzać jednego modelu drzewa w równym rytmie.

Kamery ESTIMATED dla QA, azymut od północy siatki zgodnie z ruchem wskazówek zegara. Punkty G są środkami wycinków, do jazdy przesunąć na właściwy pas.

|E|N|°|cel|
|---:|---:|---:|---|
|781067|590360|95|W Kuronia wjazd|
|781067|590372|275|W powrót|
|781720|590890|130|G0 światła|
|781434|590699|235|G1 brama|
|781335|590283|170|G2 dojazd|
|781677|590424|270|G3 wyjazd|
|782798|589305|65|G4 rondo|
|781854|589150|270|G5 Grabowa|
|782460|590300|130|G6 zmiana nazwy|
|782140|590555|130|G7 cmentarz|
|781627|590663|260|G8 wlot|
|782270|590449|130|F10 pasy|
|781459|591103|130|N Suchowolca|
|781917|591103|220|N Plażowa|
|783115|589528|240|E Stoczni|
|783115|589778|310|E Zabłudowska|
|781854|589055|0|S Dojlidy Górne|
|781067|589101|90|W Grabowa|

KartaView i Panoramax zwróciły po 0 wyników przy 781768/589564, 782552/589284 i 782798/589305 (promień lub półbok 250 m). Stoczni i Dojlidy Górne tylko z góry. Eliasza wymaga osobnego przejazdu fotograficznego.
