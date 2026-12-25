# DRAFT: wypłata, paliwo i oferty stałego klienta

Data: 2026-12-25. Dział: kariera. Stan: do akceptacji producenta. Dotyczy D102.

## Decyzje
1. **Paliwo po kursie płaci firma.** Po wypłacie gra dolewa do baku tyle, ile zużył komputer pokładowy (zaokrąglone do 0,1 l), po cenie z `EconomySettings.json`. Koszt trafia do istniejącej księgi `fuel.bin`. Dzięki temu „Zysk” na ekranie zgadza się ze zmianą salda. Identyfikatorem paragonu jest identyfikator dostawy, więc powtórzenie nie pobiera pieniędzy drugi raz.
2. **Po 3 opłaconych dostawach dla klienta otwiera się pełny zestaw 40 t za wyższą stawkę.** Zwykła oferta zostaje, więc gracz wybiera: lżej albo drożej.
3. **Kursy pochodne w osobnym pliku** `Nav/career.authored.json`. Kopiują trasę i rampę kursu bazowego z `cargo_trips.authored.json`, więc geometria ma jedno źródło.
4. **„Przejmij zestaw” jest w danych, ale wyłączony** (`enabled: false`).

## Zgodność zapisu
Format `deliveries.bin`, `fuel.bin` i `delivery.json` bez zmian. Stary zapis bez `fuel.bin` ma to samo saldo (test `OldSaveWithoutFuelKeepsItsBalance`). Starsza wersja gry nie zna identyfikatorów `*-staly`, więc nie wznowi takiego otwartego kursu.

## Ograniczenia
- Zużycie, droga i czas są liczone od przyjęcia kursu w tej sesji. Po wczytaniu gry w trakcie kursu ekran pisze „od wczytania gry”, a firma płaci tylko za zmierzoną część.
- Gra nie zapisuje kalendarza. Czas w księdze paliwa to suma czasów kursów, więc raport dnia (B-333) wymaga najpierw prawdziwej daty gry.
- Awaria między wypłatą a zakupem paliwa oznacza kurs bez kosztu paliwa. Wypłata jest ważniejsza.
