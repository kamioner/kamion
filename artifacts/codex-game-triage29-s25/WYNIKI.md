# Fala 29 · 16.12.2026

Dyspozycja 07:20, [BACKLOG-S27](../../docs/owner/BACKLOG-S27.md), baza b733f0ad8. Po wyłączeniu 10 kart fali 28 pozostało 36 pozycji. Wybrano 10, do dalszego planowania zostaje 26. Katalog zadania wzrósł z 0 do 10 kart w b8bb236a3.

## Kolejność odbioru

Wszystkie próby można przydzielić niezależnie w osobnych worktree. Kolejność pomaga oddzielić problemy z podłożem od problemów z wyborem drogi i wznowieniem jazdy.

| Karta | Zależność w bazie | Co sprawdzić |
|---|---|---|
| [B-818](zadania/b818.md) | B-803 84cca64f8 | Ochrona obu podłoży do zejścia ostatniej osi |
| [B-816](zadania/b816.md) | B-801 5ad614363 i B-802 145d7a97c | Próg odczytu High po odrzuceniu próbek Low i anulowanych |
| [B-819](zadania/b819.md) | B-801 | Legalny objazd przy wyczerpaniu prób odczytu |
| [B-821](zadania/b821.md) | GPS w bazie | Kierunek wyjazdu na S8 |
| [B-838](zadania/b838.md) | B-806 34f8c507d | Faza wycieraczek po odtworzeniu |
| [B-837](zadania/b837.md) | tor F | Znak momentu po zamianie stron |
| [B-841](zadania/b841.md) | tor F | Zanik szumu po pauzie |
| [B-829](zadania/b829.md) | D102 | Bilans przebiegu przy nieznanym podziale |
| [B-827](zadania/b827.md) | D102 | Rozliczenie kursu w dwóch dobach |
| [B-826](zadania/b826.md) | D102 | Trzecia wypłata po zmianie nazwy |

## Kontrola zakresu

40 wpisów zapisu, 40 unikalnych ścieżek, 18 istniejących plików i 11 nowych par C# z meta. B-821 dostaje osobny ParkingExit w Gameplay, bo SideBay.CanLoad sprawdza załadunek, a RoutePlanner należy do B-819. STATUS.md pozostaje osobny na gałęziach wykonawców. Każda karta ma własny katalog dowodów. Dziewięć prób EditMode i jedna PlayMode ze względu na referencję Game.Audio.

Brak trafień nazw plików w kartach codex-ruch-ai-plan-s25. Wyłączono UI, Traffic, Input, KTL i dane świata. Osobnych zestawów UI, KTL i kierownic brak w tym worktree, więc porównanie z ich pełnymi rezerwacjami pozostaje UNVERIFIED. B-817, B-828 i B-846 odłożono, bo w historii bazy nie potwierdzono obu scaleń B-815 i B-807. B-822 wraca po B-821.

## Weryfikacja i przekazanie

Cztery zestawy GIS przez wgpy.cmd, 77 passed in 90.57s. Komenda w STATUS.md. Zmienione tylko karty, ten raport i STATUS.md. Bez Unity, visual-qa i PNG ze względu na dokumentacyjny zakres. Wyniki przyszłych prób i osiągi playera UNVERIFIED. Bez push i scalania.

Lider porównuje listy zapisu z rezerwacjami spoza worktree, następnie przydziela od B-818. Po integracji porównać przejazd ciągły i wznowiony na pętli Białystok–Knyszyn–Tykocin–S8–Białystok. Utrata podłoża, wyjazd pod prąd lub ponowne rozliczenie kursu blokują odbiór.
