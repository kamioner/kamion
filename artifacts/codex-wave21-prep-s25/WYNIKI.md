# Wyniki przygotowania fali 21 · DK65 N
Gałąź `codex-wave21-prep-s25`. Pakiet wykonawczy dla 23 kafli od Moniek do Grajewa jest gotowy do przeglądu.
- Data/Plans/d67-etap3/cache.csv — 0 → 88 przypiętych plików. Po 44 NMT i ORTO, w tym 84 z pobrania etapu 3 i 4 z manifestów Moniek.
- Data/SourceManifests — przygotowano 46 indeksów produktów i 23 regionalne pliki dostępności. Assert-Inputs sprawdził rozmiary i SHA-256 źródeł oraz zgodność indeksów.
- artifacts/regen-wave-21-s25 — dodano prepare, chain, reimport, final, wspólne ustawienia, rejestrację katalogu, kontrolę korytarza i README. Postęp zapisano w STATUS.md.
- Plan szwów obejmuje 1 przejście z istniejących Moniek i 22 kolejne przejścia DK65. Etapy 1 i 2 łączą się pośrednio. Final ponawia również kontrolę ich korytarzy.
- Podglądy 0 → 4 zaliczone. Dowody obok raportu w *-whatif.txt i inputs.txt. Testy planu i cztery zestawy budżetowe — 67 passed (testy.txt).
- Unity, ingest, build_region i build_world nie były uruchamiane. Pomiar NoData, odbiór przejazdów po grafach oraz PNG High clear/overcast przed i po pozostają na etap wykonawczy.
- Lider: przejrzeć `git diff 46079b1b8^..codex-wave21-prep-s25`. Po integracji i potwierdzeniu zakresu PRG/OSM oraz odbiorze fali 20 wykonać w osobnym worktree wykonawczym `pwsh artifacts/regen-wave-21-s25/prepare.ps1 -Wave20Accepted`.
