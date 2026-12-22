# DW669 — publikacja wstrzymana
Gałąź codex-dw669-publikacja-s25. Merge 1493d85596 do gałęzi zadania w bd26a630c6. Main sprawdzony do 0a3243146b zawiera 2214016b22 i 3e3c209cbe.
Odbiór3 aktywny na 86a4d7307b, bez WYNIKI.md. Brakuje w main poprawki ronda 3bf04b4aab. STATUS odbioru3 dokumentuje dwa zatrzymania na dw678-06 po ok. 1158 m.
Odbiór3 ma też dodatkowe 38 linii overrides.yaml Wiaduktu (odbior3.diff), w tym trzy promienie łuków. Po ich włączeniu SHA wejścia przestanie pasować. Nie publikować tej wersji w ciemno.
Praca na kopii ze względu na równoległy odbiór tej samej trasy. Wspólne katalogi bez podmiany. Kopia 560/560 SHA zgodne, zero zmian sprawdzonych plików źródłowych. candidate/Data to pełna kopia z nakładką 541 plików, wynik 560/560.
Manifesty przed i po mają zgodne 384/384 referencje. Zgodność wejść wzrosła z 9/12 do 12/12. Wcześniej różniły się oba overrides.yaml i roads.graph.json Wiaduktu.
8 szwów obu kafli z sąsiadami, 142 drogi, 5 na trasie, 0 FAIL, 0 UWAGA. Kontrola grafów, nie kolizji playera. Cztery wskazane zestawy GIS 77/77 w 175,16 s.
Obejrzano 8 PNG High z codex-bramy-dw669-s25/qa. W qa.jpg lewa kolumna przed, prawa po. Bacieczki i Wiadukt kolejno clear i overcast. Obie bramy odsunięte z jezdni. Materiał edytora z izolowanego projektu autora, bez nowego renderu.
Win64 High etap2-powrot UNVERIFIED. Bez zintegrowanej poprawki ronda nie uruchomiono buildu ani kursu. Brak własnych zrzutów, przyjęcia, dojazdu, wskazówki, ustawienia, potwierdzenia, wypłaty i obu sald. Bez zmian sterowania i zapisów gracza.
Zmiany własne w repo obejmują STATUS.md i ten raport. Dowody w artifacts/codex-dw669-publikacja-s25 obejmują kopia, candidate, sha.tsv, verify.log, seams.md/json, budget.log, qa.jpg i obie różnice kodu i danych.
Lider po zakończeniu odbioru3 powinien uzgodnić wariant wjazdu i zintegrować rondo. Z katalogu głównego uruchomić cmd /c scripts\cli-jobs\wgpy.cmd artifacts\codex-dw669-publikacja-s25\verify.py artifacts\codex-dw669-publikacja-s25
Przy zmianie wejść ponownie wyeksportować dotknięty kafel. Po wykluczeniu równoległych odczytów odświeżyć kopię, wstawić tylko oba generated i derived, sprawdzić SHA celu i wykonać import oraz kurs pod heavy z osobnym profilem.
