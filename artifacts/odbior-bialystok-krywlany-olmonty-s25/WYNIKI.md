# Krywlany – Olmonty · ADR 0376

**DO POPRAWY.** Wstrzymać otwarcie obu kierunków. [Dokumentacja pierwotna](../bialystok-krywlany-olmonty/WYNIKI.md) wskazuje kolizję dachu na 1610–1614 m N→E. Nie ma podstaw do zmiany obrysu bez weryfikacji. Kierunek E→N omija problem. Lokalne dane i pliki integracji pozostawiono bez zmian.

## Po scaleniu main · 13.12

[Powtórka GIS](retest.txt) — 94 → 118 zaliczonych przy zmianie liczby testów z 97 na 121. Nadal 3 błędy. Wszystkie cztery zestawy budżetowe zielone, w tym 0238. Pozostały dwie opisane niżej usterki DW678. Dodatkowo CSV szwów Antoniuk–Bema różni się od eksportu w ostatnim polu pierwszego wiersza. Prośba do integratora o uzgodnienie CSV i powtórzenie test_city_membership_and_seams.

[build_world](build.log) ukończony w prywatnym stagingu w 1169,3 s bez przebudowy grafu. 64 fragmenty terenu, 45 drogowych, 395 planowanych działek, 0 ścian terenu powyżej 0,15 m. Pięć lane_blind_end poza trasą, zero na trasie. [Kontrola GLB](mesh.py) sprawdziła nagłówki i długość 130 plików, w tym oba poziomy horyzontu. Produkty robocze pozostają w scratch/mesh/world w tym worktree.

### Obejrzane PNG · GUGiK 2024 i nowa geometria GLB

Po prawej rzut dróg, warstwy oznakowania i budynków na 128 × 128 m. Tło umowne, bez drzew i materiałów Unity. Ciemny pas wskazuje granicę danych terenu.

![Wiosenna](A01-pair.png)

Kierunek i położenie Wiosennej odpowiadają ortofotomapie. Do sprawdzenia w High pozostaje gęstość lasu i widoczność pobocza.

![Olmonty](A18-pair.png)

Ulica i rząd zabudowy po obu stronach są czytelne. W GLB widać przerywaną oś, której nie rozróżniam na ORTO. [Zdjęcie z 2010](../../research/refs-bialystok-krywlany-olmonty/10340654.jpg) według manifestu pokazuje asfalt bez osi. Aktualne oznakowanie UNVERIFIED. Bez zmiany geometrii.

### Blokada i wznowienie

[Przygotowanie High](pbr.log) przerwane przez Errno 28 przy 0 B wolnych na C:. Usunięto 28 PNG z tej niepełnej generacji PBR. Po odzyskaniu miejsca pozostało tylko 103 903 232 B wolnych. Import Win64, VQA High clear/overcast przed i po oraz przejazd w playerze niewykonane. Brak aktywnego route_links tego kafla po scaleniu. Pary GIS nie potwierdzają przejazdu ani prześwitu dachu.

Lider powinien zapewnić miejsce na C: lub przenieść zadanie do zarejestrowanego prywatnego worktree na innym dysku. W obecnym worktree po zwolnieniu miejsca można pominąć ponowny build i wykonać z katalogu głównego

~~~powershell
$n = 'odbior-bialystok-krywlany-olmonty-s25'
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $n
if ($LASTEXITCODE) { throw 'Brak slotu' }
try { pwsh "artifacts/$n/view.ps1" }
finally { pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $n }
~~~

## Przed scaleniem · GIS i trasa

[Pytest](pytest.txt) objął test_bialystok_full, test_budget_0221, test_typology_0238, test_world_v31, test_hero_bridge i test_route_links_s23. 94 zaliczone, 3 błędy przed generacją. W trzech z czterech zestawów budżetowych wszystkie testy przeszły. Lider powinien sprawdzić globalną kalibrację typologii (mediana 1,38 m dla 57 640 pozycji, BASE_M 1,50 m, różnica 0,12 m przy wymaganej <0,10 m). Dwa błędy poza kaflem dotyczą przesunięcia poprzecznego 0,213 m między dw678-01 i dw669-wiadukt oraz 5 próbek kół poza twardą nawierzchnią na dw678-06-to-krywlany.

[Kontrola trasy](check.log) potwierdziła 17 węzłów. [Eksport](export.log) odtworzył 881 punktów E→N bez różnicy w Git, długość 1760,7 m. [Cztery arkusze NMT](nmt.txt) i odtworzony R16 zgodne z SHA-256. [Sprawdzenie stagingu](stage.txt) objęło 15 plików. Użyto kontekstu OSM z gałęzi, bez wymiany wspólnego grafu KRTG.

## Szwy i zadania dla codex-bialystok-integ2-s25

[Kontrola statyczna](seams.md) · [dane](seams.json). Oba pliki powstały przed błędem wypisania Δ w konsoli cp1250. 13 przecięć dróg, 0 FAIL, 0 UWAGA. Brak aktywnych route_links kafla w tej gałęzi. Przejazd w playerze pozostaje UNVERIFIED.

| Granica | Drogi / na trasie | Kontrola integracyjna |
|---|---:|---|
| N · bialystok-krywlany | 1 / 1 | Wiosenna w425374106, teren 152,53 m, po stronie sąsiada brak Z. Zmierzyć obie siatki i przejazd zestawu. |
| E · bialystok-dojlidy-izabelin | 5 / 1 | Na trasie w1390698138 teren 145,42 m po obu stronach. Poza trasą sprawdzić przejście w208413730 o 0,25 m na 25 m. |
| W · dw678-01 | 7 / 0 | Osobny łuk W–S. Sprawdzić oddzielnie, nie dodawać skrótu do Wiosennej. |

Po kontroli dachu i obu kierunków uzgodnić route_links.yaml, graf kafli, zasoby streamingu, katalog, menu i listę regionów buildu. Powtórzyć testy integracyjne i przejazdy pod obciążeniem. Nie mierzono FPS.

## Porównanie GIS

Po lewej ORTO GUGiK z 27.05.2024, po prawej archiwalne zestawienia ortofotomapy i geometrii z [junctions](../bialystok-krywlany-olmonty/junctions/). [Źródła i licencje](../../research/refs-bialystok-krywlany-olmonty/README.md). Czarne pola wychodzą poza zasięg kafla.

![Wiosenna – A01](A01.jpg)

Wiosenna biegnie ukośnie przez zwarty las. Rzut potwierdza kierunek osi, wymaga sprawdzenia ciągłości drzew po obu stronach.

![Olmonty – A18](A18.jpg)

Na wschodzie układ drogi i poprzecznych wjazdów odpowiada wąskim parcelom. Z rzutu nie da się ocenić prześwitu pod dachami.

