# B-157 — kolejne wystąpienie kafla

Gałąź codex-g2-kolejna-wizyta-s25, baza 49e99845a490cd856d6cfcef67fd4998707821a0. Pomiar 448980d8d, regresje 40b11890e, poprawka 8f0e0f359, GIS f22c970d6.

Zmiany w game/Assets/_Project/UI/Navigation/NavTrip.cs i game/Assets/_Project/Tests/PlayMode/NavTripTests.cs. Dowody i STATUS.md w artifacts/s25-g2-kolejna-wizyta/.

Powtórka bieżącego kafla zostawia indeks. Bezpośredni następnik ma pierwszeństwo. Przy odzyskiwaniu zwykłej trasy GPS wybiera pierwsze pasujące wystąpienie od ostatniej znanej pozycji włącznie. Gdy pasuje tylko wcześniejsza część, wraca do pierwszego wystąpienia. Z samego ID nie da się odróżnić celowego C→B wstecz od pominięcia D, więc wygrywa jazda naprzód. Strict zachowuje dotychczasową regułę. X ustawia Current na -1 i zachowuje ostatnią pozycję do powrotu.

## Próba funkcjonalna C# na Windows

pwsh -NoProfile -File artifacts/s25-g2-kolejna-wizyta/probe.ps1 kompiluje metody IndexOf i SetCurrent z pliku gry z minimalnym modelem danych. Każda para to indeks od zera i kolejny kafel z Legs. Kreska oznacza brak następnika. Pełne ślady zawierają before.txt i after.txt. Próba nie mierzy wskazań HUD ani geometrii trasy.

| Próbki | Przed | Po |
|---|---|---|
| A B C D B E | 0/B 1/C 2/D 3/B 4/E 5/– | 0/B 1/C 2/D 3/B 4/E 5/– |
| A B C C B B E | 0/B 1/C 2/D 2/D 1/C 1/C 5/– | 0/B 1/C 2/D 2/D 4/E 4/E 5/– |
| A B C X X B E | 0/B 1/C 2/D -1/– -1/– 1/C 5/– | 0/B 1/C 2/D -1/– -1/– 4/E 5/– |
| A B C D B X B E | 0/B 1/C 2/D 3/B 4/E -1/– 1/C 5/– | 0/B 1/C 2/D 3/B 4/E -1/– 4/E 5/– |
| A B C D B E D | 0/B 1/C 2/D 3/B 4/E 5/– 3/B | 0/B 1/C 2/D 3/B 4/E 5/– 3/B |
| Strict A B C B E | 0/B 1/C 2/D 1/C 5/– | 0/B 1/C 2/D 1/C 5/– |

GIS przez wgpy.cmd, cztery wskazane pliki, 77 zaliczonych w 171,95 s (gis.txt). VQA High clear/overcast przed i po oraz jazda w grze Win64 UNVERIFIED. Brak Tractor4x2_TRAKT.prefab w game/Assets, brak PNG do oceny.
PlayMode Win64 Game.Tests.NavTripTests 33/33 zaliczone, w tym 6 nowych przypadków. Unity exit 0. Slot heavy zwolniony, brak zmian w ustawieniach. Wyniki w tests/playmode-20261212-025229.xml i playmode.txt. Surowy log edytora pozostaje lokalnie w logs/test-playmode-20261212-025229.log. Polecenie dla lidera po sprawdzeniu PHONE_RUN i zajęciu slotu heavy w kompletnym projekcie:

    pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter Game.Tests.NavTripTests

Po próbie zwolnić slot w finally. Odbiór wizualny i przejazd pozostają po stronie lidera.
