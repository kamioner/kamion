# R-P0-2 — oferta danych nawigacji Kamion

**W skrócie:** gra zawiera dane mapy/GPS zbudowane z OpenStreetMap. Licencja ODbL wymaga, by każdy odbiorca gry mógł za darmo dostać te dane (albo przepis na ich odtworzenie). Trzeba wybrać jeden z trzech sposobów poniżej. Najprostsze do utrzymania są A lub B (gotowy ZIP z eksportera); C jest najdroższe i dziś nie daje identycznego wyniku. Nic nie zostało opublikowane.

**Do decyzji właściciela.** Eksporter działa. Przy wydaniu trzeba powiązać ofertę z rzeczywistą zawartością buildu i rozstrzygnąć R-P1-1 dla danych łączonych z OSM.

## Wybór sposobu udostępnienia

| Wariant | Co robi właściciel | Koszt i ryzyko | Widoczny dopisek w „Informacje” i `THIRD_PARTY_NOTICES.txt` |
| --- | --- | --- | --- |
| **A. Osobny ZIP do pobrania (§4.6(a))** | Udostępnia darmowy ZIP dla każdego wydania pod stałym adresem, np. jako plik w osobnym repozytorium wydań. Zachowuje poprzednie wersje dla odbiorców starszych buildów. | Gra pobiera się bez dodatkowego ZIP-a. Trzeba utrzymywać adresy i skojarzenie wersji gry z archiwum. | „Baza nawigacji tego wydania (ODbL 1.0), bezpłatne pobranie: <URL konkretnego wydania>.” |
| **B. ZIP obok gry w paczce (§4.6(a))** | Dołącza archiwum z opisem formatów i licencją przy każdym buildzie. Przy płatnej lub ograniczonej paczce udostępnia odbiorcom dane bez dodatkowej opłaty i ograniczeń korzystania z bazy, w razie potrzeby przez darmowy plik obok gry. | Brak osobnego hostingu w darmowej paczce. Lokalny ZIP ma 5 607 056 B przed kompresją zewnętrznej paczki. Trzeba dodać sprawdzanie archiwum przy pakowaniu. | „Baza nawigacji tego wydania (ODbL 1.0) znajduje się w pliku `kamion-nav-odbl.zip` w katalogu głównym paczki.” W razie osobnego pobrania dopisać URL. |
| **C. Metoda odtworzenia (§4.6(b))** | Udostępnia wersjonowany przepis, zamrożone źródła lub ich odtwarzalne wskazanie, wszystkie poprawki i dodane dane. Odbiorca pobiera materiał za darmo i może odtworzyć tę samą bazę. | Najwięcej pracy w każdym wydaniu. Trzeba utrzymać zależności i dostęp do historycznych danych oraz wykazać zgodność. Dwie odtworzone mapy KNAV już różnią się od zapisanych w repo. | „Metoda odtworzenia bazy nawigacji tego wydania (ODbL 1.0), wraz z danymi zmian: <URL wersji metody>.” |

§4.6 wymaga oferty kopii całej bazy pochodnej w formie czytelnej maszynowo albo pliku z kompletem zmian lub metodą odtworzenia, wraz z dodanymi danymi. Dostęp przez internet jest bezpłatny, a przy dystrybucji fizycznej opłata może pokryć uzasadniony koszt wykonania kopii. Adres e-mail może obsługiwać zgłoszenia, jeśli odbiorca faktycznie otrzyma materiał spełniający te warunki. §4.2 i §4.4 obejmują informacje o licencji i warunki udostępnienia bazy, a §4.7 uwzględnia ograniczenia techniczne i dodatkowe warunki. [ODbL 1.0, §4.2–4.7](https://opendatacommons.org/licenses/odbl/1-0/)

W każdym wariancie zachować „© OpenStreetMap contributors”, adres licencji i atrybucję GUGiK. Dopisek umieścić jako zwykły akapit pod `== OpenStreetMap` w `attributions.txt`. Ten plik zasila ekran „Informacje”, a `package-windows.py` kopiuje widoczną treść do `THIRD_PARTY_NOTICES.txt`. Po uruchomieniu i sprawdzeniu oferty usunąć komentarz `R-P0-2` i zbudować grę z aktualną treścią ekranu. [Wytyczne atrybucji OSMF dla baz i gier](https://osmfoundation.org/wiki/Licence/Attribution_Guidelines)

## Co jest w danych i jak je odtworzyć

| Zasób | Zawartość i droga do buildu | Generator |
| --- | --- | --- |
| `UI/Resources/CabDisplay/Nav/<id>.bytes` | KNAV v1, mapa i minimapa. Nazwy, klasy, szerokości i geometria dróg, obrysy budynków, linia trasy startowej z limitami. OSM i BDOT10k, w tym szerokości uzupełniane z BDOT10k i obrysy BDOT10k. | `tools/ui/build_nav_map.py` czyta efektywny graf dróg, `buildings.geojson`, `route_start.json` i kotwicę z `region.yaml`. |
| `UI/Resources/CabDisplay/Nav/<id>_route.bytes` | KRTG v2 w tym worktree. Kierunkowy graf z geometrią, nazwami, prędkościami, ograniczeniami ciężarowymi, pasami i zmapowanymi zakazami skrętu. | `tools/worldgen/navgraph/build_route_graph.py` czyta efektywny graf i osie jezdni, poprawki `overrides.yaml` i `Data/Overrides/osm_tag_fixes.yaml`, kotwicę i zakazy skrętu. `build_world.py` wywołuje też etap KRTG. |
| `Data/Regions/<id>/turn_restrictions.json` | Wejście KRTG z relacjami OSM i metadanymi, w tym relacjami, których graf nie koduje. Brak osobnego zasobu JSON w Assets, wynik mapowania jest w sekcji zakazów KRTG. Zmierzono 54 pliki i 228 wpisów po zsumowaniu kafli. | Ten sam generator z `--restrictions-only --pbf <plik> --restrictions-out-dir <dir>`. |
| `WorldStreaming/route_links.json`, `WorldStreaming/tile_graph.json`, `Nav/nav_trips.json` w Resources | Linie łączące i złącza tras, sąsiedztwo kafli i portale drogowe oraz cele i złącza wielokaflowego GPS. Eksport zawiera też `Regions/region_catalog.json`, w którym są m.in. długości i punkty startowe tras. | `tools/worldgen/streaming/route_links.py` (`Data/Streaming/route_links.yaml`, graf, poprawki, trasy i końce tras), `tile_graph.py` (granice, kotwice, końce tras), `tools/ui/build_nav_trips.py` (linki i końce tras), `scripts/export-region-catalog.py` (katalog i trasy startowe). |
| `route_start.json` i `route_endpoints.json` | Wejścia, z których powstaje m.in. linia startowa KNAV i część danych korytarzy. Import sceny zapisuje także `WorldRoute` (punkty, limity, dodana wysokość z kolizji, dystanse) na potrzeby autopilota. Forma scenowa jest poza eksportem zasobów GPS. | `scripts/export-route.py` zapisuje linię prawego pasa na efektywnym grafie. `RegionImporter.cs` i `WorldSceneBuilder.cs` serializują ją w scenie. |

Ścieżki zasobów w tabeli są względne wobec `game/Assets/_Project/` lub wskazują katalog Resources. Windows pakuje te zasoby w pliki danych Unity pod `Kamion_Data`. Katalogu `Nav` przy EXE nie należy szukać. `roads.graph.json`, `buildings.geojson` i surowy PBF to wejścia generatorów. `tools/worldgen/build_region.py` tworzy graf i obrysy z danych z `Data/SourceManifests`, w tym wycinka Geofabrik `podlaskie-261108.osm.pbf` i źródeł GUGiK. Wariant C musi zachować wejścia i parametry, w tym autorskie poprawki i wersje zależności.

**R-P1-1.** KNAV zapisuje m.in. szerokości i geometrię obrysów BDOT10k obok danych OSM. W binariach KNAV brak oznaczenia źródła przy tych rekordach. Przed udostępnieniem trzeba zweryfikować warunki redystrybucji tych pól i zgodność ich połączenia z ODbL §4.4(d), zachowując atrybucje. Gdyby źródła trzeba było rozdzielić, zmienić dane używane w wydaniu i powtórzyć eksport dla nowego buildu. Zakres pozostałych warstw świata oraz postaci scenowej `WorldRoute` wymaga odbioru na konkretnym buildzie, jeśli oferta ma je obejmować. [Rejestr licencji Kamion](../../docs/LICENSES.md) · [Audyt S20](../../docs/reports/LICENSES-AUDIT-S20.md) · [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/)

## Eksport i dowody

```powershell
$wgpy = 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
cmd /c $wgpy scripts/export-odbl-derivative.py --assets-root game/Assets --output artifacts/codex-odbl-offer-s25/kamion-nav-local.zip
cmd /c $wgpy tools/ui/build_nav_map.py --region tykocin --out-dir artifacts/codex-odbl-offer-s25/repro
cmd /c $wgpy tools/worldgen/navgraph/build_route_graph.py --region tykocin --refresh-restrictions --pbf Data/raw/osm/podlaskie-261108.osm.pbf --restrictions-out-dir artifacts/codex-odbl-offer-s25/repro --out-dir artifacts/codex-odbl-offer-s25/repro
```

- Przed zadaniem brak eksportu. Po zmianie ZIP ma **112 zasobów** z bieżącego `Assets` (54 KNAV, 54 KRTG, 4 JSON). Dwa przebiegi dały **5 607 056 B** i ten sam SHA-256 `1298e1e3edb03f50534f16bff69b75f0bb0ea8e3dc00678e5f1f9a5e6153cd3a`. Zawiera manifest SHA-256, opis formatów, atrybucje i pełny tekst ODbL. [Źródło tekstu licencji](https://opendatacommons.org/licenses/odbl/odbl-10.txt)
- Dwa kafle odtworzono do `artifacts/`. KRTG i JSON zakazów skrętu w obu przypadkach zgodne bajt w bajt. W KNAV zmieniły się linie trasy startowej (Tykocin 1271 → 1280 punktów, Białystok C 1202 → 1200) oraz granice mapy Tykocina. Drogi, obrysy budynków i słownik nazw w obu KNAV były zgodne. Szczegóły w `repro.log`.
- **116/116 PASS** w `test-regressions.log` dla `tests/dist` i czterech wymaganych bramek GIS. `test-export.log` obejmuje 5 testów eksportera. Unity, build i visual QA High clear/overcast nie były uruchamiane w zadaniu statycznym. Zgodność z binariami konkretnego builda: **UNVERIFIED**.
- Pliki w gałęzi: `scripts/export-odbl-derivative.py`, `scripts/licenses/ODbL-1.0.txt`, `tests/dist/test_export_odbl_derivative.py`, `STATUS.md`, ten raport. Lokalny ZIP służy do weryfikacji. Publikacja, zmiana `attributions.txt` i odblokowanie `--release` pozostają do wdrożenia.

**Następny krok lidera.** Po wyborze wariantu przejrzeć R-P1-1 i zakres nawigacyjny w wydaniu. Zachować kopię zasobów z checkoutu wydaniowego, wyeksportować ją przez `--assets-root <kopia Assets>`, sprawdzić zgodność z pakowanymi zasobami Unity i przypisać SHA-256 archiwum do `contentHash` z `build-id.json`. Po aktywacji oferty i odbudowie sprawdzić ekran „Informacje” oraz `cmd /c $wgpy scripts/package-windows.py <katalog-buildu> --release --dry-run`.
