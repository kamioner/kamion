# B-1712 · czas od zamknięcia do potwierdzenia

Gałąź codex-g41-b1712-s25 od 36f0a0379 zawiera bazę 56bd151e3. Bez zmian CargoFit i widoków. Wspólny wynik Evaluate zawiera status i opcjonalne opóźnienie w sekundach.

## Odtworzenie

Z katalogu worktree uruchom `dotnet run --project artifacts/codex-g41-b1712-s25/proba`. SDK 10.0.404 kopiuje CargoFit.cs i ChillRecoveryClock.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity. Log bazowy przed.log pochodzi z 800b5f604 (CargoFit.Check), po.log z próby zegara. PASS dla 12 porównań z kontrolą wejścia i 12 przypadków brzegowych, w tym long.MaxValue, błędnych zakresów i nakładania.

## Dane WORKING_VALUE

Okno [10,20) s, pasmo [-20,0] w dziesiątych °C, wymagane 5 s. Każda trójka w logach oznacza początek, koniec wyłączny i temperaturę. Przed zmianą Refrigeration dawało tylko Compatible. Po zmianie uzyskano poniższe wyniki.

| Próba | Czas od zamknięcia |
|---|---|
| Odcinek od 8 do 15 | 5 s |
| Wyjście z pasma od 14 do 15 | 10 s |
| Luka od 13 do 14 | NotConfirmed |
| Styk odcinków w 19, koniec przy otwarciu | 10 s |

Dla null i None przed i po odpowiednio Unknown i Incompatible bez czasu. Przyjęto nieujemne czasy, dodatnie okno i czas stabilizacji. Luka przerywa ciągłość. Walidacja obejmuje cały pomiar. Pusta seria daje NotConfirmed.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/ChillRecoveryClock.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1712Tests.cs i .meta
- W katalogu raportu STATUS.md, WYNIKI.md, proba/Program.cs, proba/proba.csproj, przed.log, po.log, gis.log.

Budżety przez wgpy.cmd -m pytest dla test_budget_0221.py, test_typology_0238.py, test_world_v31.py i test_hero_bridge.py przeszły 77/77 (gis.log). Bez build_world i visual-qa. Unity UNVERIFIED według D107. Lider uruchamia B1712Tests w zbiorczym odbiorze EditMode.
