# B-104 · Ostrzeżenie z kabiny

**Odbiór z kabiny UNVERIFIED. Regresja offline PASS.**

Gałąź codex-g3-ostrzezenie-kabina-s25, SHA wejściowy 092d75bec63f9fb220541c5949dbab42acc19908. NoReturnWarning.cs i Nav0168Tests.cs bez różnic względem bazy przeglądu 6da433c56 i paczki #12 c4ba86cd503d. Paczki nie uruchamiano. Pod game brak Tractor4x2_TRAKT.prefab. Bez Unity, przejazdów, filmu HUD i PNG High clear/overcast. Nie zmieniano obrazu, kodu, danych ani zakazów godzinowych. Zapis w repo obejmuje STATUS.md i niniejszy raport.

## Wyniki przed i po

Przed próbą BACKLOG-S21 podawał 2 ostrzeżenia na 2 wjazdy i 0 bez flagi. Po powtórzeniu xUnit Release na syntetycznym TrapGraph uzyskano 2/2 i 0 bez flagi. W Nav0168Tests.cs:334 próbki wejścia w t=1 s i t=8 s rozdziela próbka poza strefą w t=7 s. Utrata dopasowania nie powtarza ostrzeżenia. Zwykła ślepa ulica i aktywne prowadzenie pozostają ciche. To czasy z testu. Nie symulowano fizycznego zawracania.

| Próba z kabiny | Przed | Po | Odległość do granicy (m) | Czas do granicy (s) |
|---|---|---|---|---|
| Wjazd 1 | UNVERIFIED | UNVERIFIED | UNVERIFIED | UNVERIFIED |
| Wjazd 2 po zawróceniu | UNVERIFIED | UNVERIFIED | UNVERIFIED | UNVERIFIED |
| Kontrola bez flagi | UNVERIFIED | UNVERIFIED | nie dotyczy | nie dotyczy |

NavigationService.cs:285 próbkuje bieżącą krawędź. NoReturnWarning.Sample reaguje po dopasowaniu do strefy. Limit 5 s (WORKING_VALUE, ADR 0168) dotyczy widoczności. Sam test nie dowodzi wyprzedzenia względem granicy ani czytelności tekstu „Punkt bez powrotu” w MiniMapView.cs:205.

## Dowody i dalszy krok

W katalogu C:\Users\matma\Documents\Claude\kamion\artifacts\codex-g3-ostrzezenie-kabina-s25 plik nav.log zawiera 5/5 PASS, a gis.log 77/77 PASS w 71,65 s (budget_0221, typology_0238, world_v31, hero_bridge).

Lider na buildzie z kabiną i regionem powinien nagrać HUD bez trasy i zlecenia. Wjechać na oznaczony odcinek, zawrócić do dopasowania poza strefą i ponowić wjazd. Dla każdej pierwszej czytelnej klatki zapisać metry wzdłuż drogi do granicy oraz czas do jej osiągnięcia z nagrania i telemetrii. Powtórzyć bez flagi granicy. PASS wymaga po jednym czytelnym ostrzeżeniu przed granicą i ciszy w kontroli. Przy spóźnieniu porównać chwilę dopasowania z pierwszą klatką HUD, przy powtórce sprawdzić wyjście ze strefy w Sample.
