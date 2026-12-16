# Podlasie — karty 261–573

Na gałęzi codex-podlasie-karty5-s25 dodano [indeks](zadania.md), 313 dokumentów zadania/*/task.md, [arkusze](arkusze.csv), [miejscowości](miejscowosci.csv), [wynik testów](testy.log), ten raport i wpisy STATUS.md. Commit kart 0d816f9ee.

| Zakres | Bez karty przed | Dodano | Pozostało |
|---|---:|---:|---:|
| 1 S/DK | 285 | 285 | 0 |
| 2 centra i strefy | 28 | 28 | 0 |

Kolejka wzrosła z 260 do 573 ID. Po odjęciu kart 01–260 i Data/Regions od etapów 1–2 w artifacts/codex-podlasie-plan-s25/plan.csv zostało 313 pól. Zgodnie z aktualizacją lidera z 20:50 uwzględniono wszystkie. Limit 549 pominąłby 24 pola. Etap 3 pozostaje wstrzymany (D104).

Na podstawie artifacts/lead-s25/mapa-podlasie.png rozróżniono 239 gotowych pól i 21 w toku. Wraz z wcześniejszymi regionami poza serią gotowe pola wyznaczyły wyspy. Dla kart 261–376 wybierano kolejno najkrótszą ścieżkę między różnymi wyspami przez wspólne krawędzie, doliczając już zaplanowane połączenia. Indeks wskazuje końce 15 ścieżek. Dalej pierwszeństwo ma etap 1 i sąsiedztwo wcześniej ujętych pól. Przejezdność UNVERIFIED.

- 1193 przypisania do 596 godeł 1:5000 dla obrysu bez bufora po transformacji EPSG:2180 do EPSG:4326. Metoda zgodna z wykazem 161–260. Roczniki, bufor NMT i dostępność do potwierdzenia w WFS.
- 1583 przecięcia z 756 różnymi SIMC. Zachować zera wiodące. Powierzchnie OT_ADMS_A zaokrąglono do m². Zakres ograniczony do powiatów planu. BDOT10k GUGiK z Data/raw/gugik, cache prep2 oraz [GUGiK](https://opendata.geoportal.gov.pl/bdot10k/schemat2021/GPKG/20/) dla 2005, 2006, 2009, 2012, 2062 i 2063. Drogi i budynki wg planu, © OpenStreetMap contributors, ODbL.
- Sprawdzono numerację, unikalność i kompletność ID, bbox, szwy, indeks oraz zgodność obu CSV z kartami. Cztery zestawy GIS przez wgpy.cmd, 77/77 w 101,45 s.
- Tylko dokumenty. Bez generowania świata, Unity i visual-qa. Nie przydzielono ADR ani nie zmieniono rejestru.

Lider może rozpocząć od [karty 261 w Zambrowie](zadania/261-tile-podlaskie-071-087-s25/task.md), przydzielić ADR, przypiąć dane i potwierdzić wloty DK63.
