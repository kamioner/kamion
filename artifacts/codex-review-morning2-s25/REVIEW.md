# Przegląd scaleń z 1 grudnia 2026 od 08:30

Stan źródeł `0f3585049`. Przejrzano siedem scaleń wymienionych w zleceniu: signs `7fa16c9f9`, maxspeed `a26f55eeb`, region-ui `cf977f8ab`, hillramp `af8d46c2e`, gis-speed `39b08d229`, waves-fix `eeba86ee4` i hero-raduly `a6f7804bd`. Pozostałe wpisy z dziennika scaleń nie wchodzą do tego przeglądu.

## P1 · W1. Zmiana chodnika sąsiada może zostawić nieaktualny GLB po wznowieniu fali

`tools/worldgen/wave_preflight.py:152`, `tools/worldgen/wave_preflight.py:166–169`, `tools/worldgen/roads/seam_taper.py:628–645,677–688`, `artifacts/regen-wave-20-s25/wave-runtime.ps1:172–174`. Scalenie `eeba86ee4`.

Sygnatura świata obejmuje graf, YAML i pliki zaczynające się od `overrides` sąsiada. Obliczenie szwu czyta dodatkowo jego `generated/osm_context.json`, `generated/streetscape_sources.json` których odcisk pomija. Jeśli na przykład dojdzie chodnik OSM bez zmiany grafu samochodowego, dopasowanie przekroju może się zmienić, ale ponowne `chain` ominie generację na podstawie starego `.world`. Ten sam brak wejść dotyczy odcisku `.done`, który wykorzystuje `final`.

Reprodukcja z katalogiem tymczasowym w worktree: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-review-morning2-s25/repro.py`. W1 zmienia liczbę chodników sąsiada z 0 na 1, odcisk pozostaje identyczny. Odcisk powinien używać tego samego zestawu plików sąsiada co obliczenie szwu. [Wynik](repro.txt)

## P1 · W3. Nowy kafel dostaje kadr „przed” po zbudowaniu i imporcie

`artifacts/regen-wave-20-s25/wave-runtime.ps1:172–196,314–318`. Scalenie `eeba86ee4`, wykonanie współdzielone przez fale 20–24.

Jeżeli wybrany kafel ma już starszą scenę, ale brakuje folderu `before`, kolejka najpierw buduje nowy świat i ponownie importuje scenę. Dopiero potem zapisuje `before` z nowej sceny. Nowo tworzony kafel bez starszej sceny przechodzi ten sam przebieg. Późniejsze `after-none` może przedstawiać ten sam świat, a porównanie nazw kamer i odcisków dopuści publikację. Odbierający może wówczas przeoczyć zmianę względem starszego świata, ponieważ obie strony porównania pochodzą z bieżącej generacji.

Reprodukcja: `pwsh -NoProfile -File artifacts/codex-review-morning2-s25/repro-wave.ps1`. Atrapy rejestrują faktyczną kolejność `build → import → render before` dla kafla bez zapisanej bazy. Przechwycić bazę przed zapisem, gdy istnieje starszy świat, a brak starszej sceny zapisać osobno przy odbiorze. [Wynik](repro-wave.txt)

## P2 · W2. Prepare uznaje starą bazę po wymianie świata kotwicy

`tools/worldgen/wave_preflight.py:152–159`, `artifacts/regen-wave-20-s25/wave-runtime.ps1:91–111`. Scalenie `eeba86ee4`.

Po odświeżeniu grafu oraz zgodnych GLB i manifestu kotwicy weryfikacja ich spójności może przejść. Znacznik `prepare.done` nadal pasuje, ponieważ opiera się na plikach planu, przypięciach i konfiguracji autorskiej. Jeżeli PNG z poprzedniego przygotowania istnieją, `prepare` pomija import i ponowną bazę. Późniejszy hash dowodów potwierdza tylko bajty tych PNG, bez związku z wersją kotwicy.

Reprodukcja W2 w `repro.py`: wymienić treść `roads.graph.json` kotwicy przy tej samej konfiguracji autorskiej i porównać odciski `prepare`. Są identyczne. Powiązać kadry bazowe z grafem i zweryfikowanym manifestem świata kotwicy użytym w imporcie. [Wynik](repro.txt)

## P2 · UI1. Katalog dopuszcza puste pliki scen jako zakończony import

`scripts/export-region-catalog.py:142–167`, `tests/gis/test_region_catalog_0267.py` (`test_stage_registration_needs_imported_scenes_and_routes`). Scalenie `cf977f8ab`.

Samodzielne `--register-stage` sprawdza jedynie, czy istnieje plik Low i Tile. Jeśli został pusty plik po przerwanym zapisie lub podstawiono go jako placeholder, etap wchodzi do katalogu mimo braku używalnej sceny. Test potwierdza ten stan przez `.touch()` jako pozytywny przypadek. `final` używa także własnej kontroli scen i odcisków, więc ustalenie dotyczy bezpośrednio publicznego eksportera.

Reprodukcja UI1 w `repro.py`: dla 13 kafli etapu 2 utworzyć po dwa puste pliki scen i wywołać `register_stage`. Funkcja akceptuje 13 wpisów. Wymagać co najmniej niezerowego rozmiaru obu scen i dodać przypadek odrzucenia pliku o rozmiarze 0 B. [Wynik](repro.txt)

## P3 · G1. Cache JSON i GLB zwracają współdzielone mutowalne obiekty

`tests/gis/conftest.py:37–44`, `tests/gis/route_corridor.py:46–61`. Scalenie `39b08d229`.

Test, który zmieni zagnieżdżony słownik lub listę z QA albo nagłówka GLB, wpływa na kolejnych czytelników przy identycznym wejściu. Odtworzono zmianę wartości czytanej przez następnego konsumenta z 500 na 1 przy pliku nadal zawierającym 500. Ponowny odczyt GLB widzi dopisany element mimo identycznych bajtów. W aktualnych odbiorcach obu cache nie znaleziono takiej mutacji, więc wynik zależny od kolejności potwierdzono syntetycznie. Cache szwów natomiast kopiuje wynik przy każdym pobraniu, uwzględnia wersje plików i ogranicza podmianę funkcji do kontekstu. Świat w `surface_world` nadal jest współdzielony w module, jak przed scaleniem. Test barier zapisuje `net.guardrail_built`, którego pozostałe testy tego modułu nie wykorzystują w asercjach.

Reprodukcja G1 w `repro.py`. Zwrócić osobne kopie wartości albo wymusić odczyt przez typy niemutowalne. [Wynik](repro.txt)

## Radule i pozostałe obszary

- **Radule.** Ścieżka `stage.py:126–138,491` przekazuje identyfikator BDOT z zaakceptowanego planu do `buildings_mesh.py:1715,2097`. Wydzielony obrys zostaje koliderem, a `hero_building.py:285` dodaje jedną instancję. Dwa testy Radul przeszły. Na płaskich wejściach o dwóch rzędnych test potwierdza 0 brył regułowych i 1 instancję hero, a zmieniony obrys powoduje odrzucenie planu. Pomiar lokalnego PBF z weryfikacją SHA-256 wykazał **99,462592%** pokrycia OSM way 224157807 przez obrys BDOT zapisany z modelem. Próg deduplikacji OSM to **30%** w `tools/worldgen/buildings.py:216`. To pokrywa drugą ścieżkę potencjalnego duplikatu. W tym worktree brak wygenerowanych danych `s8-09`, więc gotowy kafel, osadzenie względem rzeczywistego NMT i efekt w Unity pozostają `UNVERIFIED`. [Pomiar](radule-osm.txt) · [Testy](pytest-celowane.txt)
- **Signs i maxspeed.** Sprawdzono pobieranie atrybutów od strony wjazdu na łącznicę, blokadę tablic na cięciu i kolejność `destination:ref` przed `ref`. Testy limitów potwierdziły przejście 50 → 90 km/h dla przykładowego way 272699573 po obu stronach syntetycznego szwu i brak B-33 z samego fallbacku. Regeneracja i porównanie kadrów pozostają `UNVERIFIED`. [Testy](pytest.txt)
- **Region UI i HillRamp.** Sprawdzono wybór grupy, blokadę startu na kaflu przejazdowym, przypięcie siatki kolizji w generatorze i zapisanej scenie oraz test przejazdu przez środkowy szew rampy. Poza UI1 nie znaleziono potwierdzonej usterki. Testy runtime i obrazy w tej recenzji mają status `UNVERIFIED`.
- **PRG/BDOT i przebieg fal.** Test pokrycia wybranych pierścieni z rozszerzenia i odrzucenia obszaru poza wycinkiem przeszedł. Pełne przebiegi fal oraz aktualność danych na kolejnych stanach `main` pozostają poza weryfikacją. [Testy](pytest-celowane.txt)
