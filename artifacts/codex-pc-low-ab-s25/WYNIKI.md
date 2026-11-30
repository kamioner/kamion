# Decyzja 2 · PC Low w buildzie #11

## Wynik pomiaru

C (lodBias 0,5 i far clip 900 m) spełnia progi decyzji 2 we wszystkich trzech kadrach. Największe obciążenie wystąpiło w kabinie na Bojarach. Zmiana A → C obniżyła tam p95 o 862 031 trójkątów (33,8%) i 600 wywołań rysowania (25,0%).

| Scena i wariant | Trójkąty p95 | DC p95 | Klatka p50 [ms] | p95 [ms] | p99 [ms] |
|---|---:|---:|---:|---:|---:|
| [wygoda · A](runs/city-bialystok-wygoda-low30/pc-report.json) | 1750297 | 1907 | 33.334 | 33.337 | 33.404 |
| [wygoda · B](ab-low/wygoda-B/pc-report.json) | 1383822 | 1586 | 33.334 | 33.342 | 33.469 |
| [wygoda · C](ab-low/wygoda-C/pc-report.json) | 945444 | 1192 | 33.334 | 33.634 | 36.04 |
| [bojary-cab · A](runs/cab-bojary-low30/pc-report.json) | 2547608 | 2401 | 33.334 | 33.335 | 33.412 |
| [bojary-cab · B](ab-low/bojary-cab-B/pc-report.json) | 2129718 | 2112 | 33.334 | 33.472 | 47.342 |
| [bojary-cab · C](ab-low/bojary-cab-C/pc-report.json) | 1685577 | 1801 | 33.334 | 33.342 | 33.468 |
| [mickiewicza · A](runs/city-bialystok-mickiewicza-low30/pc-report.json) | 1380507 | 1618 | 33.334 | 33.336 | 33.407 |
| [mickiewicza · B](ab-low/mickiewicza-B/pc-report.json) | 1157701 | 1317 | 33.334 | 33.339 | 33.422 |
| [mickiewicza · C](ab-low/mickiewicza-C/pc-report.json) | 821652 | 974 | 33.334 | 33.34 | 33.441 |

A = 1,0 / 1500 m, B = 0,75 / 1200 m, C = 0,5 / 900 m. Jednostką drugiej wartości jest metr. Budżety są robocze (WORKING_VALUE). Dla A cel wynosi 1,5 mln trójkątów (2 mln w kabinie) i 1600 DC. B powinien zmieścić się w 1,5 mln i 1600 DC. Na Bojarach B przekracza 2 mln i 2000 DC, co według §2 uruchamia ocenę C. C mieści się w 2 mln i 2000 DC. Każdy wariant spełnia progi p50 ≤ 33,4 ms i p95 ≤ 36 ms.

## Warunki i porównywalność

Windows Player #11 b48e83a0b6-dirty, GTX 1070, i5-10400F, D3D11, 1920×1080 borderless, Low/30, VSync 0. Każdy pomiar trwał 45 s, w tym 5 s rozgrzewki. A pochodzi z archiwum buildu. B i C zebrano przy tych samych kamerach i na tym samym buildzie. Kamery Wygody i Mickiewicza to odpowiednio roundabout_01_above i roundabout_03_above. Na Bojarach użyto kabiny z lusterkami przy route_s=612.

Wyniki mają status informational. W Bojarach B wszystkie 30 klatek powyżej 40 ms w analizie pacing przypadło na sekundy obciążone przez inne procesy, w tym Unity i Python. Ogranicza to interpretację różnicy p99 pomiędzy wariantami. Przekroczenie geometrii i DC w B jest niezależną przesłanką do oceny C. [Pacing B](ab-low/bojary-cab-B/pacing.json)

Skrypt sprawdził tożsamość buildu, sprzęt, API, tryb ekranu, sceny, parametry i zgodność okna pomiarowego. Komenda z katalogu worktree: `uv run --no-project python artifacts/build11-s25/decisions.py artifacts/codex-pc-low-ab-s25`. [Pełny wynik](decyzje.txt)

## Odbiór wizualny i rekomendacja dla lidera

**Rekomenduję C dla PC Low na podstawie tych trzech miejsc.** W kabinie na ul. Generała Stanisława Sosabowskiego w C linia przerywana pozostaje widoczna przed pojazdem, krawędź jezdni prowadzi do wzniesienia, a po wyjeździe spomiędzy murów asfalt zachowuje ciągłość. Na postoju C upraszcza bryły na horyzoncie i usuwa część drobnych detali. W sekwencji jazdy nie zauważyłem skokowego pojawienia się całego pasa ani wyrwy w drodze. Odbiór obejmuje jedno miejsce i próbki co sekundę. Krótsze przeskoki pomiędzy próbkami pozostają UNVERIFIED.

- **Postój, Low**, pełny kadr [A](kadry/A.png), [B](kadry/B.png), [C](kadry/C.png). Wycinek drogi, od góry A, B, C: [porównanie](kadry/ABC-droga.jpg).
- **Jazda, Low clear**, start przy route_s=612, autopilot route z zadanym 40 km/h. Plansze pokazują kolejne sekundy 11–30 od uruchomienia playera, wierszami od lewej. [A](kadry/jazda-A.jpg) · [B](kadry/jazda-B.jpg) · [C](kadry/jazda-C.jpg).
- **Odniesienie High**, przed przejazdami i po nich, z tej samej kabiny. Górny wiersz clear, dolny overcast, kolumny przed / po. W obu warunkach zachowany jest przebieg krawędzi jezdni i oznakowania. [Kadry High](kadry/High.jpg).

Cztery wymagane moduły GIS: **63 testy zaliczone**. [Wynik pytest](testy.txt)

Zmiany obejmują STATUS.md i dowody w artifacts/codex-pc-low-ab-s25. W ab-low znajdują się surowe przebiegi B/C, w runs kopie raportów i metadanych #11, a w kadry pełne PNG i logi. Ustawienie domyślne w grze pozostaje A. Następny krok dla lidera: przyjąć C do próby wdrożeniowej w PcTierTable i potwierdzić płynność oznakowania w ciągłym przejeździe na sprzęcie klasy minimum.
