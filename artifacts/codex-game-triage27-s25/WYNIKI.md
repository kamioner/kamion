# Fala 27 · codex-game-triage27-s25 · 16.12.2026

Według dyspozycji z 01:50 źródłem jest docs/owner/BACKLOG-S26.md. Baza da186130a. Pokrycie kartami wzrosło z 12/30 do 25/30. Fala 26 zajmuje B-701–706, 708, 715, 722, 723, 729 i 730. W tej fali powstało 13 kart. Stan wdrożeń pozostaje poza pomiarem.

## Kolejność startu

Wszystkie karty można uruchomić niezależnie w osobnych worktree z tej bazy lub potomka. Przy ograniczonych slotach proponuję najpierw sprawdzić reakcje ruchu, potem graf, powrót do ofert i obsługę skórek, na końcu wejście PC. Numer w tabeli oznacza kolejność przydziału. Żadna karta nie czeka na wynik fali 26 ani sąsiedniej karty. Lider podłącza moduły do wspólnych ekranów i sterowników po odbiorze prób.

| Start | Karta | Zależności do odczytu | Cel próby |
|---|---|---|---|
| 1 | [B-707](zadania/skret.md) | TrafficProfiles, TrafficTick | Rusz dopiero po przejściu ogona naczepy. |
| 2 | [B-709](zadania/wjazd.md) | TrafficColumn, TrafficBody | Zatrzymaj zestaw w połowie wjazdu bez najechania od tyłu. |
| 3 | [B-710](zadania/luk.md) | TrafficProfiles, TrafficColumn, TrafficBody | Zachowaj odstęp za naczepą również na zakręcie. |
| 4 | [B-711](zadania/zwezenie.md) | TrafficTick | Rozpoznaj zakleszczenie przy mijaniu. |
| 5 | [B-713](zadania/zjazdy.md) | RouteGraph, RoutePlanner, bialystok-knyszynska_route.bytes | Sprawdź, czy można wjechać wskazanym zjazdem do miasta. |
| 6 | [B-718](zadania/filtr.md) | DispatchBoard, CustomerOffers | Wróć z mapy do przefiltrowanych ofert. |
| 7 | [B-719](zadania/podglad.md) | DispatchBoard, SkinCatalog | Rozróżnij aktywny kurs i oglądaną ofertę. |
| 8 | [B-720](zadania/fokus.md) | UiFocus, SkinCatalog | Po rezygnacji z anulowania wróć klawiaturą do właściwego przycisku. |
| 9 | [B-721](zadania/nazwy.md) | SkinCatalog, CompanyDirectory | Rozpoznaj nadawcę i odbiorcę przy długich nazwach. |
| 10 | [B-724](zadania/os.md) | WheelAxis, WheelDeviceProfile | Rozpoznaj dwa pedały na wspólnej osi. |
| 11 | [B-725](zadania/usb.md) | WheelDeviceProfile, WheelSettings | Zachowaj przypisania po zamianie portów. |
| 12 | [B-726](zadania/wznowienie.md) | HidWheelDriverInput, PcWheel, DriverIntent | Po utracie kierownicy wznów jazdę świadomie. |
| 13 | [B-727](zadania/kat.md) | WheelSteeringMap, SteeringColumn, WheelDeviceProfile | Porównaj obrót kierownicy w kabinie z profilem. |

## Dowody kontroli

Commit 942844885 zawiera zadania/*.md i wpis w STATUS.md. Ten krok dodaje WYNIKI.md i aktualizuje STATUS.md. Nagłówki 13/13 zgodne z S26. Sprawdzono 29 odwołań do plików, brakujących 0. Z 40 wpisów zapisu wszystkie są nowe i różne (13 testów, 7 modułów i 20 meta). Każda karta ma osobny katalog wyników. Dopiski STATUS.md zbiera lider podczas integracji.

Porównanie nazw bazowych bez rozróżniania wielkości liter dało 0 trafień w 734 wcześniejszych kartach z git ls-files. Dodatkowo sprawdzono dostępne materiały lidera, w tym 17 kart codex-ui-skorki-s25, 25 codex-ruch-ai-plan-s25, 20 codex-swiat-runtime-s25 (KTL), 12 fali 26 i task.md codex-kierownica-g29-s25. Zbiory częściowo się pokrywają. Nie znaleziono osobnego zestawu kart kierownic. Inne rezerwacje poza tymi materiałami są UNVERIFIED. Pliki Wave27 leżą poza UI/Skins, Gameplay/Traffic i World/Runtime/Procedural. Moduły wejścia mają własne nazwy w Input.

## Pozostałe 5 tematów

- B-712 i B-716 proponuję sprawdzić na tej samej parze kafli pod Knyszynem po wskazaniu granicy do porównania pobocza i kontaktu.
- B-714 wymaga punktów odniesienia bram niezależnych od odtwarzania współrzędnych.
- B-717 zostawiam do pomiaru na ustalonej parze kafli z wykazem współdzielonych modeli.
- B-728 wymaga obserwacji po restarcie i potwierdzenia docelowego junction. D106 bez przenoszenia danych.

Tylko dokumenty w worktree. Bez wdrożeń, Unity, visual-qa, testów GIS, zmian danych, scalania i push. Wyniki sprzętowe i obrazy gry pozostają do sprawdzenia podczas realizacji kart.

Lider może rozpocząć od `Get-Content artifacts/codex-game-triage27-s25/zadania/skret.md`.
