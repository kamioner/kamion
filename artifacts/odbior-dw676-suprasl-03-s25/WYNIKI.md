# DW676 Supraśl 03 · DO POPRAWY

Import i kontrola kamer przeszły. Brakuje przejazdu przez szwy i potwierdzenia detalu ronda. Materiał z izolowanego projektu Win64 obejmuje jeden kafel. Build świata i import pochodzą z poprzedniego uruchomienia, testy i VQA powtórzono po merge main. Porównanie z kopią potwierdziło zgodność definicji, grafu, kamer i treści JSON trasy.

| Kontrola | Przed | Po |
|---|---|---|
| TERYT 03 | 2061, 2002 | 2002, 2061 zgodnie z rejestrem |
| GIS | [87/90](pytest.log), błędy 02, 03 i BASE_M | [87/88](retest.log), tylko 02. Zestawy różnej wielkości. Wszystkie cztery budżety zielone |
| VQA High | brak PNG, błędna scena WorldC_High | [clear](clear.log) 12/12 i [overcast](overcast.log) 12/12. MSAA 4, skala 1 |
| Produkty w stagingu | brak heightmap i GLB na starcie zadania | [świat](world.log) 0 ścian terenu powyżej 0,15 m, 1 lane_blind_end poza trasą. [Eksport](export.log) 386 punktów na 771,27 m |

[Import Win64](import.log) objął 64 chunki, w tym 10 w korytarzu. Estymacja importera wyniosła 96,5 MB Low i 207,1 MB High. Brak pomiaru FPS i pamięci playera. Zmiany regionu obejmują region.yaml i build_manifest.json. Pozostałe pliki zadania to dowody i skrypty w tym katalogu. Nie zmieniano geometrii ani wyglądu. Brak poprawnej serii wizualnej sprzed korekty TERYT. Kamera ortho-tile z JSON nie występuje w scenie.

## Oględziny

![Widoki w parach clear i overcast](index.jpg)

W kolejnych rzędach od lewej są północ DW676 i rondo, zachód DW676 i wschodnia granica, granice N i S, granica W i Karakule N, Karakule S i trasa na 129 m, następnie 386 i 644 m. Każdy widok ma obie pogody. Oryginały w [clear](clear/) i [overcast](overcast/).

![F29 i wlot zachodni](F29-clear.jpg)

[F29 przy zachmurzeniu](F29-overcast.jpg). Na obu obrazach widać las i przejście. Zdjęcie pokazuje kamienny pierścień i trawiastą wyspę. Kamera wlotowa jest za daleko, by ocenić fakturę i szerokość pierścienia lub potwierdzić cztery wloty z A0. Potrzebny kadr z góry i z bliska.

![F28 i odcinek za rondem](F28-overcast.jpg)

[F28 przy pogodnym niebie](F28-clear.jpg). Na zdjęciu otwarta łąka z krzewami. Render pokazuje otwarcie po lewej za przystankiem i zwarty las po prawej. Różne osie obserwacji wykluczają ocenę zgodności pojedynczych drzew. Oba zdjęcia Rakoon, Commons CC0, azymut UNVERIFIED. [Źródła i pozycje](../../research/refs-dw676-suprasl-03/manifest.csv).

## Do integracji przez codex-bialystok-integ2-s25

1. [Szwy i pomiary](szwy.md). Sprawdzić dostępność 02, 03, 04 i Bagnówki-Sowlan w katalogu i menu buildu. Zweryfikować kandydatów 02 E → 03 i Sowlany N → 03, dodać 03 N → 04 po sprawdzeniu portali. Wygenerować runtime JSON i przejechać w obu kierunkach. Brak podstaw do zatwierdzenia szwów na samym grafie.
2. [Zapora na północy](clear/dw676-polnoc.png) zasłania drogę w obu pogodach. Sprawdzić jej wyłączenie po podłączeniu 04. [Naczepa na zachodzie](overcast/dw676-zachod.png) zasłania prawą część kadru. Powtórzyć bez zestawu przed kamerą. [Karakule N](clear/karakule-polnoc.png) pokazuje głównie płot, a [Karakule S](clear/karakule-poludnie.png) pole. Skorygować kadry po weryfikacji osi dróg.
3. Uzgodnić kolejność TERYT 02 z rejestrem oraz opis 03 w ADR 0385. Pliki wspólne i 02 pozostawiono bez zmian.
