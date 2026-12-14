# Fala 20 gry · 14.12.2026
Gałąź codex-game-triage20-s25, baza 7b3ff00f1 po fali 19, karty dcbe892a8. Dyspozycja 21:55 ma pierwszeństwo. W docs/owner/BACKLOG-S24.md nagłówek „Fala 18” opisuje B-501–515. Adaptacja kart codex-game-backlog24-s25 do formatu fali 16 z nazwami g20 i testami S24.
W zadania/ było 0 kart, jest 15. Każda dostarcza regułę i test EditMode w pamięci. Wszystkie 15 plików odniesienia istnieje w bazie. Bez zależności między kartami, kolejność oznacza priorytet odbioru.

## Kolejność dla lidera
1. Streaming · [501 okno](zadania/okno.md) i [515 odczyt](zadania/odczyt.md) korzystają z [P1](../codex-petla-maczka-s25/WYNIKI.md). Load i aktywacja S8 120773 + 554 ms, Tykocin 1336 + 469 ms. Przyczyna UNVERIFIED. [502 horyzont](zadania/horyzont.md) ma LapCursor B-401, [503 rezerwacje](zadania/rezerwacje.md) przyjmuje budżet z danych, [504 ponowienia](zadania/ponowienia.md) zegar monotoniczny z testu.
2. Firma · [505 postęp](zadania/postep.md) ma PaidClients B-405, [506 wycena](zadania/wycena.md) FuelQuote B-407, [507 przebieg](zadania/przebieg.md) DeliveryFlow B-301 i próbki dystansu. [508 bilans](zadania/bilans.md) używa sztucznego dziennika, [514 komplet](zadania/komplet.md) nagłówków. D102 obowiązuje w całej grupie.
3. Przewóz · [509 hala](zadania/hala.md) korzysta z DockEnvelope B-303 i Augustowa A, [510 zabudowa](zadania/zabudowa.md) z opisów Łap, Moniek A i Augustowa A, [511 postój](zadania/postoj.md) z próbnego grafu z kosztami i dostępem.
4. Pojazd · [512 kierunek](zadania/kierunek.md) wymaga wejścia PC według D56 i D73, [513 dylatacja](zadania/dylatacja.md) globalnych próbek osi. Oba ślady powstają w testach.

## Kontrola i przekazanie
60 deklaracji zapisu, 60 unikalnych ścieżek z .meta, 0 istniejących. Porównanie nazw plików z treścią 18 kart UI, 25 AI i 15 fali 16 dało 0 trafień. STATUS.md pozostaje lokalnym dziennikiem każdej gałęzi, przy integracji zachować wpisy. Dowody osobno według nazw g20.
GIS przez wgpy.cmd, pytest dla test_budget_0221.py, test_typology_0238.py, test_world_v31.py i test_hero_bridge.py w tests/gis — 77/77 w 92,47 s. Tylko Markdown. Bez implementacji, Unity, visual-qa i importu. Brak zmian obrazu.
Lider po przeglądzie może scalić przez `git merge --no-ff codex-game-triage20-s25` i zlecić grupę 1. B-516 zostawić na integrację po odbiorze B-501–504 i sprawdzeniu B-415. B-515 dostarcza diagnostykę. Bez uruchamiania AI i UI w tej fali.
