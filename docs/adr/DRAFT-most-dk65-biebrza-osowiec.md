# ADR DRAFT — przeprawa DK65 i kratownice kolejowe w Osowcu

Status proponowany do fali 21. Gałąź `codex-hero-biebrza-s25`. Powiązane ADR 0067, 0210, 0217, 0320 oraz [most w Bokinach](DRAFT-most-dw678-bokiny.md).

## Podstawa

- Oś drogowa `w58806560` ma 82,51 m. Obrys OSM daje 10,91 m szerokości pomostu. BDOT10k podaje 75,04 m długości konstrukcji i 7,0 m szerokości jezdni. Zdjęcie potwierdza trzy przęsła, dwa filary ścianowe, zielony gzyms i niebieskie balustrady. [Oś OSM](https://www.openstreetmap.org/way/58806560) · [Obrys OSM](https://www.openstreetmap.org/way/1039136841) · [Janusz Jurzyk, CC BY-SA 3.0](https://commons.wikimedia.org/wiki/File:Biebrza.JPG)
- Oba mosty kolejowe leżą po południowej stronie DK65. Research zmierzył 79,11 m minimalnej odległości od osi drogi do czynnego toru i 8,70 m między osiami kratownic. Zdjęcia pokazują kratownice z jazdą dołem i różnicę między jasnoszarym czynnym a rdzawym starszym mostem. [Czynny tor](https://www.openstreetmap.org/way/97087559) · [Starsza kratownica](https://www.openstreetmap.org/way/1039136842) · [geo573, CC BY 3.0](https://commons.wikimedia.org/wiki/File:Osowiec-Twierdza,_most_kolejowy_nad_Biebrz%C4%85_(geo573).jpg)
- Położenie betonowych umocnień wyznaczono na ortofotomapie GUGiK 2025. NMT 1 m z arkusza `N-34-94-C-b-1-1` dało wysokości dojazdów drogowych ok. 113 m n.p.m. oraz podejść kolejowych ok. 110–111,4 m n.p.m. Wymiary członów, profil podpór, proporcje przęseł 21 / 33,04 / 21 m, niwelety stalowych pomostów, wysokość kraty 8,4 m i rozstaw słupków 1,7 m przyjęto jako `WORKING_VALUE`. Zdjęcia Commons wykorzystano jako referencje kształtu i barwy.

## Decyzja

- `beam_bridge` z Bokin wiąże belki, podpory i balustradę z profilem wygenerowanej DK65. Końce konstrukcji BDOT umieszczono symetrycznie wewnątrz biegu OSM. Dwie bariery W-beam i geometria jezdni pochodzą z generatora dróg. Nadpisanie obejmuje wskazany bieg OSM. Generyczne podpory przypadające na inne biegi i balustrady na przyległych murach ramp zachowują swoje reguły.
- `rail_bridge_silhouette` tworzy parę przęseł z osi i szerokości obrysów. High zachowuje dziesięć pól z krzyżulcami i górnymi tężnikami. Low zachowuje pięć pól i podstawowy rytm portali. Obie wersje trafiają do istniejących warstw `buildings` i `buildings_low`. Fala 21 pozyska taflę Biebrzy z etapu `water` w konfiguracji kafla 09.

## Odbiór

Na wycinku OSM, BDOT i NMT generator rozpoznał bieg drogowy 81,91 m, z rozpiętościami 20,83 + 32,78 + 20,83 m, oraz kratownice 64,32 i 63,61 m. Dodatkowa geometria drogowa wraz z dylatacjami ma 4537 tris High i 1113 Low. Kratownice razem mają 1976 tris High i 776 Low. Wycinek obejrzano przed i po w Unity High i w Blenderze dla `clear` i `overcast`. Testy GIS, w tym regresje dla Biebrzy i Bokin, zakończyły się wynikiem 74/74. Dowody są w `artifacts/codex-hero-biebrza-s25/`. Widoczność wśród roślinności, rzeczywiste podłączenie do trasy oraz budżet klatki po pełnym imporcie są `UNVERIFIED` do pilota fali 21.

## Korekta po przeglądzie s25

Słupki generycznej balustrady pozostają na rampie wzdłuż zachowanych pasów poręczy. Opaska grodzic ma żebra w High i uproszczony obrys w Low. Wysokość górnej krawędzi 107,40 m EVRF2007 to `WORKING_VALUE`, 0,68 m ponad taflą podglądu. Beton filarów korzysta z szalunkowego zestawu `retaining_wall_cast`, a płyty umocnień z `concrete_panels_wall`. Niebieska balustrada i zielony pas gzymsowy mają paletę dobraną do zdjęcia `biebrza_01`. Porównanie Unity zapisano w `artifacts/codex-hero-fix-bridges-s25`.

## B-153 — zachodni najazd i tor czynny

- Lokalny override `west_north_cheek_m` zamyka styk północnej kapy DK65 z nasypem na zachodnim wlocie. Górna krawędź policzka podąża za wyemitowanym spodem kapy, a dolna wchodzi w grunt. Zakres wzdłuż osi mostu od −1,60 do +3,735 m to `WORKING_VALUE` dopasowana do końca przyczółka. Pomiar na wycinku wykorzystał cztery przekroje od −1 do +2 m.
- Czynna kratownica otrzymuje w High szyny, po około 24 m podsypki na obu dojazdach i dwa słupy z przewodem jezdnym. Oś pochodzi z lokalnego OSM (w97087559, w97087551, w1529391757). OSM podaje rozstaw 1435 mm i 3 kV. Zdjęcia potwierdzają podsypkę, słupy i przewody. Wymiary oraz lokalizacja słupów są `WORKING_VALUE`. Skrajnię sprawdzono względem uproszczonego profilu ADR 0217. Ocena względem normy i aktualny stan osprzętu są `UNVERIFIED`. [Przyczółek i maszt, geo573, CC BY 3.0](https://commons.wikimedia.org/wiki/File:Most_kolejowy_na_Biebrzy_-_panoramio.jpg) · [Dojazd, geo573, CC BY 3.0](https://commons.wikimedia.org/wiki/File:T%C4%99dy_przez_bagna_p%C4%99dzi_poci%C4%85g_do_Grajewa_-_panoramio.jpg)
- Detal toru korzysta z istniejących materiałów i jest częścią podglądu kratownicy. Przy ewentualnym włączeniu etapu `rail` w kaflu 09 trzeba uzgodnić pokrycie osi i wysokości, żeby nie nałożyć dwóch siatek. Odbiór pełnego kafla w Unity High po #12 obejmuje zachodni wlot DK65 w obu kierunkach, obie głowice czynnego mostu oraz budżet w kadrze. Dowody offline w `artifacts/codex-b153-s25/`.
