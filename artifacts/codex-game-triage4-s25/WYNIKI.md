# TOP-15 gry · fala 4

Gałąź `codex-game-triage4-s25`, baza `1a6bc9c24`, karty `f8f869139`. [BACKLOG-S21](../../docs/owner/BACKLOG-S21.md). Wykluczono 45 ID z tabel [fali 1](../codex-game-triage-s25/WYNIKI.md), [fali 2](../codex-game-triage2-s25/WYNIKI.md) i [fali 3](../codex-game-triage3-s25/WYNIKI.md), decyzje właściciela oraz prace tile-*. Pominięto m.in. B-179 i B-233, bo check_export.py porównuje już kotwice między LOD, a NavVoicePackTests kontroluje manifest i WAV.

Priorytet mają powrót do jazdy, wybór przewozu, dźwięk i prowadzenie po pasach. Dalej są geometria trasy i obraz z kabiny. B-165 zamyka listę jako poprawka rejestratora dźwięku. Karty 0 → 15, w tym 6 S i 9 M (WORKING_VALUE). Każda przewiduje zmianę kodu, danych lub regresję. Przy niepotwierdzonym objawie wdrożenie zależy od reprodukcji.

| Lp. | ID | Karta | Rozmiar |
|---:|---|---|:---:|
| 1 | B-178 | [Powrót zestawu po przesunięciach świata](zadania/powrot-zestawu.md) | M |
| 2 | B-158 | [Jednoznaczne cele przewozów](zadania/katalog-przewozow.md) | S |
| 3 | B-164 | [Równy szum opon przy zmianie kamery](zadania/szum-opon.md) | M |
| 4 | B-243 | [Strzałki na pasach zgodne z GPS](zadania/strzalki-gps.md) | M |
| 5 | B-136 | [Jedna tablica E-2 na wlocie DW669](zadania/tablice-wiadukt.md) | S |
| 6 | B-134 | [Ciągły pomost DK19 na granicy eksportu](zadania/podpory-na-szwie.md) | M |
| 7 | B-242 | [Pas wspólny bez fikcyjnego pasa na wprost](zadania/pas-wspolny.md) | M |
| 8 | B-092 | [Barwa nieba naprzeciw niskiego słońca](zadania/niebo-pod-slonce.md) | M |
| 9 | B-093 | [Spokojne gradienty nieba na PC High](zadania/ziarno-high.md) | S |
| 10 | B-152 | [Zakończenie kładki w Supraślu](zadania/kladka-suprasl.md) | M |
| 11 | B-153 | [Zachodni najazd DK65 nad Biebrzą](zadania/kapa-biebrza.md) | M |
| 12 | B-031 | [Płyta dotykowa przy przejściu Putry–Andersa](zadania/przejscie-putry.md) | M |
| 13 | B-207 | [Ciągłość torów przy dojeździe do mostu](zadania/tory-osowiec.md) | S |
| 14 | B-080 | [Wskazanie prędkości na wzniesieniu wylotu](zadania/predkosc-wylot.md) | S |
| 15 | B-165 | [Poprawne tempo nagrania po zmianie urządzenia](zadania/nagranie-po-zmianie.md) | S |

## Wykonanie

- Osobny worktree, STATUS.md i katalog dowodów na zlecenie. Pracuj na pierwszym planie. Bez zmian ProjectSettings, Packages, asmdef, usuwania .meta i zapisu do Data/raw/derived oraz Data/Regions/*/generated. Generatory i jawne authored_overrides. Bez cudzych marek, Google Maps, Street View i Earth. Mierz lub oznacz WORKING_VALUE / UNVERIFIED.
- Przed Unity lub build_world użyj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner <nazwa-zadania>`, po pracy zamień -Acquire na -Release. Jeden proces Unity na katalog. Generator i pytest wyłącznie przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Zachowaj cztery bramki GIS z [logu](budzety.txt) i STATUS.md.
- Dla wdrożeń wykonaj visual-qa przed i po na High clear i overcast, obejrzyj PNG z tej samej kamery. Dołącz pomiary, logi i wynik w playerze Win64. Gdy wymagany jest nowy eksport do chronionego katalogu, przekaż liderowi zakres regeneracji i oznacz odbiór UNVERIFIED.

## Kontrola i przekazanie

Sprawdzono 31 istniejących ścieżek i 5 nowych. W 105 parach kart nie ma wspólnych plików projektu. [Budżety GIS](budzety.txt) 77/77 w 65,71 s na niezmienionym kodzie gry. Zmienione pliki to STATUS.md, WYNIKI.md, budzety.txt i 15 kart powyżej. Bez implementacji, uruchamiania wykonawców, Unity, buildów i nowych PNG. Wyniki w grze przed i po pozostają UNVERIFIED.

Liderze, sprawdź `git diff --stat 1a6bc9c24 codex-game-triage4-s25`, przypnij wspólną bazę i przydziel karty według tabeli w limicie 15 agentów. Po integracji powtórz B-243 z B-242 na wspólnym przekroju, B-092 z B-093 przy tej samej ekspozycji oraz B-153 z B-207 na połączeniu 08→09. Oddzielnie sprawdź powrót B-178 na odcinku B-080.
