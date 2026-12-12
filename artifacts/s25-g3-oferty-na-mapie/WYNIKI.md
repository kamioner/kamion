# B-221 · Dostępność przewozów na mapie

**PASS dla logiki i tekstów. UNVERIFIED dla obrazu w playerze.**

Gałąź codex-g3-oferty-na-mapie-s25. Baza 092d75bec63f9fb220541c5949dbab42acc19908. Pięć źródeł z zakresu bez różnic względem przeglądu 6da433c56. Testowany SHA 1d22ba8cabd848861343dd23348ebd41cc17fdd3.

## Przed i po

Przed zmianą w trakcie skanu przycisk pokazywał „Sprawdzanie ofert…”, a po skanie bez aktywnego celu „Cel trasy: brak”. Osobnych stanów oferty było 0, teraz jest 8. Pole pod przyciskiem nie przechwytuje dotyku. Katalog cargo_trips.authored.json przed i po zawiera 13 kandydatur, 0 zatwierdzonych. Oczekiwany tekst na tych danych to „Brak ofert przewozu w tym wydaniu.”. Żadnego rzeczywistego placu nie zatwierdzono.

NavStreamFollower.cs podłącza wybór przed uzyskaniem pozycji, publikuje wyniki po kolejnych kompletnych planach i odrzuca zmienione warunki. NavTrip.cs sprawdza paczkę, plac i zestaw w obrębie jednej oferty. NavigationService.cs przechowuje status, NavText.cs zawiera teksty, FullMapView.cs odświeża osobne pole. Dodano B221Wave3Tests.cs z .meta i uzupełniono STATUS.md.

## Próba PlayMode

Unity 6000.3.28f1, Win64, slot heavy, PHONE_RUN nieobecny, 4/4 PASS, 0 pominiętych. B221Wave3Tests używa syntetycznego katalogu i grafów dwóch kafli oraz mapy Tykocina jako tła. Dostępność scen symuluje predykat. W każdym wierszu sprawdzono aktywny przycisk „Cel trasy: brak” i wywołanie wyboru tykocin. Pełny wybór celu, odmowę po odpięciu i wyjeździe, zachowanie „Przewóz przerwany” oraz wymóg zatwierdzenia sprawdzają trzy testy NavTripTests.

| Próba | Odczyt pola Text | Działanie kierowcy |
|---|---|---|
| Bez katalogu, bez dodatkowej sceny etapu lub bez drugiego kafla | Brak ofert przewozu w tym wydaniu. | Wybrać zwykły cel. |
| Komplet scen bez pozycji | Oczekiwanie na pozycję pojazdu. | Poczekać na GPS i ponownie otworzyć mapę. |
| Obcy kafel lub 6 m przy promieniu 5 m | Jesteś poza placem odbioru. | Wjechać na plac i zatrzymać pojazd. |
| Odpięta naczepa albo zły wariant na miejscu i właściwy na innym placu | Na tym placu potrzebujesz innego zestawu. | Podpiąć właściwą naczepę i ponownie otworzyć mapę. |
| Granica 5 m, start i 1 z 2 odcinków | Sprawdzanie ofert… | Poczekać na postoju lub wybrać zwykły cel. |
| Zmiana sprzęgu po pierwszej ofercie, kafla, kierunku lub pozycji | Warunki przewozu się zmieniły. Otwórz mapę ponownie. | Zatrzymać pojazd i wznowić skan przez otwarcie mapy. |
| Zakaz ruchu ciężarówek na końcu trasy | Nie udało się wyznaczyć trasy przewozu. | Sprawdzić ograniczenia lub wybrać zwykły cel. |
| 2 z 2 odcinków pierwszej oferty, kolejna jeszcze w toku | Dostępna oferta przewozu. | Przewinąć zwykłe cele do nazwy przewozu. |

Po odpięciu pierwsza gotowa oferta znika. Po wznowieniu z zakazem pozostaje 0 ofert, po usunięciu zakazu 2 oferty za zwykłymi celami. Odległości dotyczą wyłącznie danych testowych.

## Dowody i dalszy krok

Katalog C:\Users\matma\Documents\Claude\kamion\artifacts\codex-g3-oferty-na-mapie-s25\

- tests/playmode-20261212-054141.xml — wpisy [B-221] i wyniki NUnit.
- logs/test-playmode-20261212-054141.log — log Unity, kod wyjścia 0. Slot zwolniony w finally.
- gis.txt — 77 PASS w 67,61 s przez wgpy.cmd, test_budget_0221.py, test_typology_0238.py, test_world_v31.py i test_hero_bridge.py.
- git diff --check 092d75bec HEAD — PASS. Bez zmian ustawień, pakietów, scen, prefabów, asmdef i danych.

Brak Tractor4x2_TRAKT.prefab w worktree. VQA przed/po High clear i overcast, oględziny PNG, odbiór w playerze i na telefonie UNVERIFIED. Lider powinien na pełnej paczce porównać ujęcia przed i po, sprawdzić zawijanie najdłuższego komunikatu i dostęp do przycisku na małym ekranie.

## Odbiór po scaleniu B-155 i B-221 · 12.12

PASS. Scalono 05205ec9d z lokalnym main 37ae4ff0594c43a0f3fd1cd122791006202ab38b. Testowany commit 984db425388f39e2e604df8f549fc212b22be181. STATUS.md przyjęto z main, następnie dopisano wyniki. W FullMapView.cs zachowano widoczność i blokadę aktywnego przewozu poza listą. Podczas skanu zwykły cel nadal można zmienić, a tekst „Sprawdzanie ofert…” trafia do osobnego pola.

- PlayMode Win64, PHONE_RUN nieobecny, heavy zwolniony w finally. ActiveCargoMapTests.ReopenOutsidePickup(False/True) 2/2 PASS, B221Wave3Tests.OfferStatusAndOrdinaryButtonAcrossRescans 1/1 PASS. Łącznie 3/3, 0 pominiętych, Unity exit 0. Filtr po scaleniu obejmował te dwie klasy. NavTripTests wykonano we wcześniejszej próbie.
- Cztery budżety GIS przez wgpy.cmd przed i po scaleniu 77/77 PASS, po scaleniu 120,77 s. git diff --check względem 37ae4ff05 PASS.
- Nowe dowody w podanym wyżej katalogu — tests/playmode-20261212-084104.xml, logs/test-playmode-20261212-084104.log i gis-merge.txt.
- Nadal brak Tractor4x2_TRAKT.prefab. VQA High clear i overcast oraz PNG UNVERIFIED. Lider powinien dodatkowo otworzyć mapę poza placem z aktywnym przewozem i sprawdzić jednoczesną czytelność nazwy i statusu.

## Drugie scalenie · 12.12 · PASS po poprawce

Gałąź codex-g3-oferty-na-mapie-s25. Commit 8f4b6f2d5 łączy b6f919454 i main c6127bb14220212fb84095ad0c6be608746a5598. STATUS.md z main z dopisanymi krokami. FullMapView zachowuje aktywny przewóz B-155, osobne pole ośmiu stanów B-221 i ostrzeżenie HGV. NavStreamFollower porównuje kafel, podpięty wariant i limity oraz przesunięcie i obrót względem początku skanu (WORKING_VALUE z main 0,02 m i 0,1°).

- Przed poprawką 7/13 PASS, 6 FAIL. Próby B-156 z pustym katalogiem i bez streamera kończyły się wyjątkiem w RefreshChoices. W d70faa339 brak streamera oznacza niedostępne sceny. Pusty skan zachowuje wynik kwalifikacji.
- Po poprawce d70faa339, Unity 6000.3.28f1 PlayMode Win64, ten sam filtr 13/13 PASS, 0 pominiętych. B-155 2/2, B-221 1/1 (teksty w tabeli i XML), B-156 6/6, HGV 2/2, katalog i opuszczenie korytarza 2/2. Oba uruchomienia bez PHONE_RUN, slot heavy zwolniony w finally. Bez zatwierdzania placów.
- Dowody w katalogu codex-g3-oferty-na-mapie-s25 podanym wyżej. Pliki tests/playmode-20261212-100641.xml i tests/playmode-20261212-130924.xml oraz odpowiadające logs/test-playmode-*.log. Cztery budżety GIS 77/77 → 77/77 PASS w 87,43 s po scaleniu (gis-hgv.txt).
- Różnice względem c6127bb14 obejmują NavStreamFollower.cs, FullMapView.cs, NavText.cs, NavTrip.cs, NavigationService.cs, B221Wave3Tests.cs z .meta, STATUS.md i raport. git diff --check PASS.
- Brak Tractor4x2_TRAKT.prefab. VQA High clear i overcast przed i po, PNG i player UNVERIFIED. Lider powinien sprawdzić w pełnym buildzie, czy najdłuższy status, nazwa aktywnego przewozu i ostrzeżenie HGV są czytelne równocześnie.
