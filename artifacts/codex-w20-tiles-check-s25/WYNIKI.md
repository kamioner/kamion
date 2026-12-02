# Fala 20 · audyt offline DW678

Gałąź `codex-w20-tiles-check-s25`, baza fali `4bb201693`. Sprawdziłem wszystkie 13 kafli z kolejki, dwie kotwice i sąsiada `dw669-paderewskiego`. Wszystkie polecenia GIS uruchomiłem na grafach i metadanych z własnego worktree, przez `wgpy.cmd` z `KAMION_OFFLINE=1`.

**Wynik.** Na bazie `final` zatrzymałby się przy bramce korytarzy etapu 2. Po poprawce generator i oba sprawdzenia korytarzy zaliczyły po 14 połączeń w każdym kierunku. Etap 1 również przeszedł, a porównanie wygenerowanych danych wykazało identyczne wcześniejsze linki i korytarze. Połączenia DW678 mają największy odstęp 0,070 m do Łupianki i 0,482 m do Krywlan, przy limicie 2 m. Całe wyeksportowane przejazdy mają odpowiednio 23 354,91 m i 23 411,75 m.

## Wynik według kafla

W kolumnie NMT podaję liczbę brakujących próbek oraz liczbę próbek uzupełnionych przez IDW, w tym w jezdni. ORTO podaje liczbę brakujących pikseli maski na 67 108 864 piksele. W kolumnie trasy są długości eksportu pasa w metrach, zaokrąglone do dwóch miejsc. Kolumna etapu 2 dotyczy obu kierunków. Budżety to wspólne testy regresji fali. Pomiary FPS, pamięci i liczby trójkątów per nowy kafel pozostają `UNVERIFIED`.

| Kafel | Strict KRTG / relacje OSM | NMT / IDW / w jezdni | ORTO | Overrides / wejście fidelity | `route_endpoints` → `route_start` | KNAV v2 | Korytarze etapu 2 | QA szwów | Budżety |
|---|---|---:|---:|---|---:|---|---|---|---|
| dw678-01 | OK, 5 | 0 / 0 / 0 | 0 | 1 | 3275,62 → 2104,10 | OK | OK, oba kierunki | 0 FAIL | 69/69 |
| dw678-02 | OK, 1 | 0 / 2 / 0 | 0 | 1 | 502,77 | OK | OK, oba kierunki | 0 FAIL | 69/69 |
| dw678-03 | OK, 11, w tym 1 przycięta | 0 / 11 / 1 | 0 | 1 | 2216,10 | OK | OK, oba kierunki | 0 FAIL | 69/69 |
| dw678-04 | OK, 2 | 0 / 0 / 0 | 0 | 1 | 1052,23 | OK | OK, oba kierunki | 0 FAIL | 69/69 |
| dw678-05 | OK, 4, w tym 1 przycięta | 0 / 0 / 0 | 0 | 1 | 1449,16 | OK | OK, oba kierunki | 0 FAIL | 69/69 |
| dw678-06 | OK, 3 | 0 / 0 / 0 | 0 | 1 | 2135,36 | OK | OK, oba kierunki | 0 FAIL | 69/69 |
| dw678-07 | OK, 0 | 0 / 0 / 0 | 0 | 1 | 2332,18 | OK | OK, oba kierunki | 0 FAIL | 69/69 |
| dw678-08 | OK, 2 | 0 / 0 / 0 | 0 | 1 | 2060,62 | OK | OK, oba kierunki | 0 FAIL | 69/69 |
| dw678-09 | OK, 0 | 0 / 0 / 0 | 0 | 4, w tym most Bokiny | 2092,44 | OK | OK, oba kierunki | 0 FAIL | 69/69 |
| dw678-10 | OK, 0 | 0 / 0 / 0 | 0 | 1 | 1825,25 | OK | OK, oba kierunki | 0 FAIL | 69/69 |
| dw678-11 | OK, 0 | 0 / 0 / 0 | 0 | 1 | 963,86 → 320,86 | OK | OK, oba kierunki | 0 FAIL | 69/69 |
| dw678-12 | OK, 0 | 0 / 0 / 0 | 0 | 1 | 2141,76 | OK | OK, oba kierunki | 0 FAIL | 69/69 |
| dw678-13 | OK, 0 | 0 / 0 / 0 | 0 | 1 | 1299,05 → 794,13 | OK | OK, oba kierunki | 0 FAIL | 69/69 |

W bazie brakowało 13 plików `route_start.json`. Eksporter odtworzył wszystkie, a generator KNAV zwrócił prawidłowy nagłówek `4B4E41560200` dla każdego. Liczby wpisów w kolumnie overrides odnoszą się do plików odczytanych przez pipeline. Fidelity po generacji pozostaje `UNVERIFIED` na każdym kaflu. Pełne uruchomienie zapisuje do `Data/Regions/*/generated` i do wspólnego cache, a jego pomiary korzystają z siatek.

## Co zatrzymywało i co zmieniłem

1. **Korytarze `final`.** Na bazie oficjalny `check-corridors.py` kończył się komunikatem o braku ciągłego przejazdu `bialystok-krywlany → dw678-13`. Etap 2 miał 14 szwów i 0 korytarzy w `route_links.yaml`. Na siedmiu szwach kierunki korzystają z osobnych przecięć. Największa różnica osi to 45,443 m na `dw678-02/03`, przy limicie od osi 8 m. Dodałem siedem punktów drugiej jezdni w `szwy.csv`, zostawiając punkt syntezy jako pierwszy, oraz dwa korytarze i 17 linków w `route_links.yaml`. Tam, gdzie końce linków powrotnych odchodziły od szwu, użyłem `cut_at_tile` i `head_from` dla `dw678-04 → dw678-03` oraz `dw669-wiadukt → bialystok-krywlany`. Na pierwszym połączeniu surowy odstęp wynosił 3,625 m przy limicie 2 m. Skrajny prawy pas w tym miejscu ma tag OSM `slight_right`. Korekta o jeden pas na wprost zmniejszyła odstęp po przycięciu z 4,447 m do 0,124 m przed dopasowaniem początku kolejnego linku. Długość rozłożenia korekty wynosi 60 m (`WORKING_VALUE`).
2. **Trasy kontrolne.** W `dw678-01`, `-11`, `-13` punkty via po przyciągnięciu do grafu wymuszały objazd lub nawrót. W tych trzech kaflach usunąłem via. Trasa ma teraz przejazd skierowany wzdłuż DW678. Metę planu `[757689.82, 581964.23]` generator przyciąga do węzła `n2103321945` na DW678, około 85 m od markera. Zatrzymanie dokładnie przy markerze i dostęp do placu pozostają do sprawdzenia podczas jazdy.
3. **Pozostałe bramki statyczne.** Strict KRTG i `restrictions --compare` zaliczyło 16/16 kafli. Na 13 nowych kaflach przypiętych jest 28 relacji, 26 ma wpis w KRTG i 2 kwalifikują się jako przycięte (`19834260` w `dw678-03`, `19670753` w `dw678-05`). Łata IDW w jezdni `dw678-03` ma jedną próbkę w punkcie EPSG:2180 `[774097,586903]`, więc przechodzi warunek fali. Preflight bez zapisu przeszedł dla wejść 13 nowych kafli, katalogu zależności oraz źródeł kotwic i sąsiada. Testy budżetowe 69/69, po zmianie razem z testem planu 84/84. Graf kafli generuje się offline. Dla DW678 używa zachowawczych wartości zastępczych po 252,4 MB Low i 622,4 MB High na kafel. Rzeczywiste użycie pamięci pozostaje `UNVERIFIED`.

## Dowody i ograniczenia

- `baseline-corridors.log`, `plan-links.log`, `through-lane-probe.log`, `final-corridors.log`, `final-route-audit.log` i `joins.csv` zawierają wynik bramki i odległości połączeń. `route-start-before/` oraz `route-start-after/` zawierają lokalne produkty eksportera.
- `pbf-compare.log`, `krtg-*.log`, `knav-*.log`, `probe.log`, `inputs.log`, `tests-after.log` i `tile-graph.log` dokumentują pozostałe pomiary.
- `seams-after.md` i `seams-after.json` zawierają porównanie 16 szwów i 127 przecięć dróg. Wynik to 0 błędów i 45 pozycji przejść szerokości. Wysokość nawierzchni z nowych GLB pozostaje `UNVERIFIED`. Przy pierwszej próbie zapis raportu udał się, ale wypisywanie pod CP1250 zwróciło błąd na znaku Δ. Powtórzenie z `PYTHONIOENCODING=utf-8` dało kod 0. Tę zmienną ustawia też runtime fali.
- Obejrzałem archiwalną parę High Wiaduktu `route-s1224` (clear i overcast, pliki `wiadukt-before-*.png`). Pokazuje istniejące rozdzielone jezdnie i bariery. Kadry po imporcie dla nowych kafli, jazda zestawem w obu kierunkach, start autopilota z obu krańców i zachowanie na mostach pozostają `UNVERIFIED`. Zgodnie z zakresem audytu nie uruchamiałem Unity, `build_world` ani fidelity. Zasoby Unity i cache pozostawiłem bez zapisu.

## Przekazanie liderowi

Na gałęzi fali zastosuj `dw678-wave20.patch` z katalogu dowodów. Patch zawiera `Data/Streaming/route_links.yaml`, `Data/Plans/d67-etap2/{szwy.csv,PLAN.md}`, `route_endpoints.json` kafli `dw678-01`, `-11`, `-13` i dopasowany test planu `tests/gis/test_d67_etap2.py`. To zmiany z commitów `e2dac1c32`, `7e7211298`, `b9d594a99` w zakresie tych siedmiu plików. Aktualne `route_start.json` i KNAV powinien odtworzyć chain na grafach fali.

Zaczekaj na zatrzymanie bieżącego procesu fali i wybierz moment integracji przed kolejnym pełnym `prepare`. Zmiany `szwy.csv` i `route_endpoints.json` odświeżają odciski etapów. Zachowaj istniejące dowody `before` fali, szczególnie jeżeli kotwice zostały już przebudowane. Znacznik `*.rebuilding-anchor` oznacza przerwany zapis. Najpierw należy wznowić ten zapis zgodnie z procedurą fali na starym zestawie wejść.

```powershell
git apply --3way C:\Users\matma\Documents\Claude\kamion\artifacts\codex-w20-tiles-check-s25\dw678-wave20.patch
pwsh -NoProfile -File .\artifacts\regen-wave-20-s25\prepare.ps1 -Wave19Accepted
pwsh -NoProfile -File .\artifacts\regen-wave-20-s25\chain.ps1
pwsh -NoProfile -File .\artifacts\regen-wave-20-s25\final.ps1
```

W final obejrzyj High clear i overcast, z sąsiadem i bez, zwłaszcza na `dw678-04 → dw678-03`, `dw669-wiadukt → bialystok-krywlany` i na moście w Bokinach. Po sprawdzeniu przejazdu i dowodów użyj `final.ps1 -VisualAccepted`.
