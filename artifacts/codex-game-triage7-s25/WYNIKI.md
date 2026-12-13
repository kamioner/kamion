# TOP-15 gry · fala 7
Gałąź codex-game-triage7-s25, baza 85a82251a, karty e50d1cdc0. [Backlog](../../docs/owner/BACKLOG-S21.md) obejmuje 253 ID. Po wyłączeniu 90 z numerowanych tabel fal 1–6 zostały 163 do oceny. Pominięto decyzje właściciela i tile-*. Wliczono otwarte etapy integracji i prób PC po wdrożeniach offline. Brak kolejnego niezależnego zlecenia audio lub ekonomii bez powtórki albo decyzji właściciela.

| Nr | ID | Karta i pliki | Skala | Rodzaj pracy |
|---:|---|---|:---:|---|
| 1 | B-099 | [Pasy i zakazy skrętu na ekranie kabiny](zadania/pasy-gps.md) | M | Dane GPS |
| 2 | B-244 | [Hamowanie z kołami po jednej stronie na mokrym](zadania/hamowanie.md) | M | PlayMode i korekta po reprodukcji |
| 3 | B-150 | [Prowadzenie zestawu na wyjeździe z Bieżeństwa](zadania/wyjazd.md) | M | Korekta po reprodukcji |
| 4 | B-009 | [Dojazd ciężarówki pod wiadukty DK65](zadania/skrajnia.md) | M | Dane GPS |
| 5 | B-246 | [Wykrywanie staczania zestawu przy ruszaniu](zadania/cofniecie.md) | S | Zmiana scenariusza |
| 6 | B-225 | [Właściwa jakość obrazu po powrocie do menu](zadania/jakosc.md) | S | Korekta po reprodukcji |
| 7 | B-223 | [Od wyboru placu do reakcji na gaz](zadania/start.md) | M | Korekta po reprodukcji |
| 8 | B-226 | [Płynny powrót z placu do menu](zadania/powroty.md) | M | Korekta po reprodukcji |
| 9 | B-001 | [Czytelność tabliczek w światłach ciężarówki](zadania/odblaski.md) | M | Korekta po reprodukcji |
| 10 | B-094 | [Równy rytm światła na Andersa i Maczka](zadania/latarnie.md) | M | Korekta po reprodukcji |
| 11 | B-038 | [Widoczna granica przejezdnej drogi](zadania/koniec-drogi.md) | S | Korekta po reprodukcji |
| 12 | B-228 | [Dołączenie właściwego logu po awarii gry](zadania/log-sesji.md) | S | Obsługa logu |
| 13 | B-037 | [Zaparkowane auta z miejscem dla pieszych](zadania/parkowanie.md) | M | Wdrożenie zależne od danych |
| 14 | B-035 | [Widoczne wejścia do budynków na spadku](zadania/progi.md) | M | Korekta po reprodukcji |
| 15 | B-224 | [Przerwy obrazu podczas jazdy na PC](zadania/przyciecia.md) | S | Korekta po reprodukcji |

## Wykonanie

- Osobny worktree i osobny STATUS.md. S do pół dnia, M około sesji (WORKING_VALUE). Bez push, merge, zmian ProjectSettings, Packages, asmdef, wspólnych scen i prefabów, kasowania .meta, zapisów do Data/raw/derived i Data/Regions/*/generated. Nie modyfikuj projektu buildu. Brak spójnych danych zgłoś liderowi. Nie zastępuj ich domysłami.
- Przed Unity sprawdź blokadę PHONE_RUN według AGENT-RULES. Przed Unity lub build_world wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner <nazwa>`, po pracy analogicznie z -Release. Jeden proces Unity na katalog. Wszystko na pierwszym planie. Generator i pytest wyłącznie przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd` z własnego worktree.
- Wykonaj testy karty oraz cztery bramki GIS z polecenia lidera. Dla zmian obrazu visual-qa przed i po na High clear i overcast, obejrzyj PNG z identycznych kamer. Dla zmian nocnych dodaj noc. Odbiór gry na Windows. Podaj pomiary, braki oznacz UNVERIFIED. Bez Google Maps, Street View, Earth i cudzych marek.

## Kontrola i przekazanie

Karty 0 → 15 (5 S, 10 M), 31 istniejących ścieżek, 0 kolizji w 105 parach, 0 powtórzeń ID. Zmienione pliki to STATUS.md, WYNIKI.md, zadania/*.md i [budzety.txt](budzety.txt). GIS 77/77 w 85,08 s na niezmienionym kodzie. Bez implementacji, Unity, eksportów i PNG. Brak pomiaru zmiany gry.

Liderze, sprawdź `git diff --stat 85a82251a codex-game-triage7-s25`, przypnij bazę i udostępnij spójne wejścia dla C i DK65-01. Rozdziel karty według wolnych miejsc, zaczynając od GPS i jazdy. Przy scalaniu zachowaj oddzielne wpisy STATUS.md.
