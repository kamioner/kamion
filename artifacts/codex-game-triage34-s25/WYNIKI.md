# Fala 34 · codex-game-triage34-s25

Z 20 kandydatów [S29](../../docs/owner/BACKLOG-S29.md) po fali 33 wybrano 18. Baza 8d1d2d65b, karty f63f1b93a. Przed selekcją kandydaci nie mieli przydzielonych plików. Po selekcji 16 kart dodaje modele i testy, dwie wyłącznie testy. S30 nie jest potrzebny do tej fali.

## Kolejność dla lidera

Wszystkie grupy mogą startować równolegle. Przy ograniczonej liczbie wykonawców proponuję kolejność poniżej. Każda karta korzysta tylko z bazy, a wskazane w niej dane wejściowe dostarcza próba offline.

1. B-1011–1015 obejmują powroty, księgę i koszty. B-1011 czyta ChangesSince z B-1001. Stan rampy pochodzi z próby, więc wynik wskazuje zbieżność zdarzeń.
2. B-1016–1020 obejmują trasę i bramy. B-1018 czyta SecondsBetween z B-1010. B-1020 czyta istniejący katalog niezależnie od B-1017.
3. B-1021–1025 dotyczą modeli obu skórek D105. B-1022 korzysta z B-1003, B-1025 z B-1006. B-1024 otrzymuje plan bez udziału B-1019. Podłączenie do widoków i wizualny odbiór wymagają osobnego kroku.
4. B-1026 i B-1027 sprawdzają BayQueue i TrafficBay na makietach D103. B-1030 porównuje próbki AxisCalibrator bez urządzenia i zapisu ustawień.

Odłożono B-1028 do ustalenia sposobu przejścia między osiami przy dwóch bramach. TrafficColumn przyjmuje jedną oś. B-1029 wymaga stabilnego wyróżnika fizycznego urządzenia. RuntimeId oraz wspólne dane produktu w Wave27DeviceMatch nie potwierdzają zamiany.

## Dowody i ograniczenia

- Kontrola list zapisu wykazała 68 ścieżek, 68 unikalnych, 0 istniejących w worktree. Obejmują 16 modeli, 18 testów oraz ich .meta. STATUS.md każdy dopisuje lokalnie, lider zachowuje wpisy przy scalaniu.
- Porównanie nazw plików z 85 kartami z katalogów UI, ruchu AI i fal 16 oraz 33 wykazało 0 trafień. Wśród sprawdzonych katalogów codex-* nie znaleziono osobnych zadania dla KTL i kierownic. Kontrola nie obejmuje rezerwacji nieopisanych nazwą pliku.
- 18 kart zawiera zakaz Unity, dotnet run i NUnit EditMode. git diff --check dla kart bez uwag.
- Polecenie poniżej dało 77 passed in 152.34s, kod 0. Pomiar tylko po przygotowaniu dokumentów. Nie mierzono wydajności gry.

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

Zmieniono tylko STATUS.md, niniejszy raport i poniższe karty. Bez implementacji, build_world, Unity i PNG. Brak zmian wizualnych. Lider uruchamia zadania z indeksu we własnych worktree, sprawdza dowody offline, a po integracji zajmuje slot heavy i wykonuje zbiorczy odbiór Unity D107, po czym zwalnia slot. Wyniki przyszłych implementacji pozostają UNVERIFIED.

## Karty
- [g34-b1011-s25 · B-1011 · Powiązać utracony powrót ze zmianą dostępności rampy](zadania/b1011.md)
- [g34-b1012-s25 · B-1012 · Odtworzyć listę ofert sprzed wyjazdu z bazy](zadania/b1012.md)
- [g34-b1013-s25 · B-1013 · Wyodrębnić przejazdy bez przypisanego oddziału](zadania/b1013.md)
- [g34-b1014-s25 · B-1014 · Porównać koszt planowanego i wykonanego dojazdu do rampy](zadania/b1014.md)
- [g34-b1015-s25 · B-1015 · Wskazać pierwszą dostawę po przerwie w historii firmy](zadania/b1015.md)
- [g34-b1016-s25 · B-1016 · Odnaleźć najdłuższy odcinek bez możliwości zawrócenia na makiecie S8](zadania/b1016.md)
- [g34-b1017-s25 · B-1017 · Odróżnić dwie bramy tego samego zakładu w planie GPS](zadania/b1017.md)
- [g34-b1018-s25 · B-1018 · Przeliczyć czas do bramy po pominięciu postoju w Knyszynie](zadania/b1018.md)
- [g34-b1019-s25 · B-1019 · Wskazać ostatni wspólny zjazd dwóch wariantów objazdu](zadania/b1019.md)
- [g34-b1020-s25 · B-1020 · Zachować wybrany wjazd do bazy po odwróceniu kierunku pętli](zadania/b1020.md)
- [g34-b1021-s25 · B-1021 · Utrzymać zaznaczenie kwitu po zmianie skórki i sortowania](zadania/b1021.md)
- [g34-b1022-s25 · B-1022 · Przenieść filtr nierozpoznanych dostaw między skórkami](zadania/b1022.md)
- [g34-b1023-s25 · B-1023 · Wrócić z podglądu kosztu do właściwego wariantu oferty](zadania/b1023.md)
- [g34-b1024-s25 · B-1024 · Zachować fokus na zjeździe po odświeżeniu planu trasy](zadania/b1024.md)
- [g34-b1025-s25 · B-1025 · Wyjaśnić brak porównania dwóch wycen w obu skórkach](zadania/b1025.md)
- [g34-b1026-s25 · B-1026 · Sprawdzić kolejność AI po wycofaniu pierwszego auta z kolejki testowej](zadania/b1026.md)
- [g34-b1027-s25 · B-1027 · Wykryć powtórne przydzielenie tej samej zatoki na makiecie](zadania/b1027.md)
- [g34-b1030-s25 · B-1030 · Porównać zakres pedału przed i po przerwaniu kalibracji](zadania/b1030.md)
