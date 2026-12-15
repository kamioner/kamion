# g26-archiwum-s25 · B-729 · Powiązać archiwalny build z raportem i renderami po sumie kontrolnej

Fala 26 · M (WORKING_VALUE). Cel gracza — Ustal, z której zawartości gry pochodzi zrzut w raporcie.
Start od 24702b62f lub potomka. Bez zależności od innych kart fali.
D106 · Archiwum HDD i junction tylko do odczytu. Nie uruchamiaj migracji, nie przenoś ani nie naprawiaj danych. Testy na własnych fiksturach, bez wchodzenia do innych worktree.

## Zakres
Tylko odczyt — `scripts/postbuild-windows.py`, `scripts/build-windows.ps1`.
Dodaj niezależny skrypt PowerShell z jawnymi ścieżkami do kopii metadanych buildu, manifestu i raportu z listą renderów. Sprawdź SHA-256 bajtów Kamion_Data.sha256 względem contentSha256 i dowodu w raporcie. Powiąż PNG tylko przez jawny wpis i zgodną sumę pliku. Wynik na stdout. Nie używaj skrótu launchera ani samego prefiksu contentHash jako dowodu.

Do zapisu poza własnym STATUS.md i dowodami
- `scripts/g26-b729-match.ps1`
- `tests/scripts/test-g26-b729-match.ps1`

## Odbiór
Na fiksturach z identycznym launcherem i różną zawartością rozróżnij zgodność, podmieniony manifest, uszkodzony PNG i brak pełnego identyfikatora (UNVERIFIED). Podaj liczbę dopasowań i odrzuceń. Kontrola metadanych nie potwierdza wszystkich plików gry.

Uruchom `pwsh -NoProfile -File tests/scripts/test-g26-b729-match.ps1`. Dołącz stdout, kody wyjścia oraz przykładową komendę odczytu.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-729 w docs/owner/BACKLOG-S26.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, dane prób oznacz WORKING_VALUE. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen, prefabów, kasowania meta i zapisu do Data. Bez cudzych marek i usług mapowych Google. Tylko pierwszy plan. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g26-archiwum-s25/WYNIKI.md. Bez push i scalania.
