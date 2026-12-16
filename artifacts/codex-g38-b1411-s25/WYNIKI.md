# B-1411 · powrót przez pośrednika

Próba offline PASS na gałęzi codex-g38-b1411-s25. Początkowy HEAD febbc8e81 zawiera a2b6e13f4.

Uruchomienie z katalogu worktree

`dotnet run --project artifacts/codex-g38-b1411-s25/proba`

SDK 10.0.404, C# 9. Projekt proba/proba.csproj kopiuje BackhaulIndex.cs i ViaDepotBackhaul.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity. Program.cs odtwarza dane i kontroluje wynik, Checks.cs wykonuje dodatkowe asercje.

## Dane i wyniki WORKING_VALUE

Logi [przed](przed.log) i [po](po.log) zawierają te same wejścia. Dla A→C i listy A,D,B,B,C indeks zwraca 0 bezpośrednich ofert, po 1 na A→B, B→C i A→D oraz 0 na D→C (dc zablokowana). Po zmianie odczyty bezpośrednie pozostają identyczne. Nowe zapytanie zwraca 1 parę (B, ab, bc), przez D nadal 0.

Pierwszeństwo ma kolejność pośredników, potem ofert pierwszego i drugiego odcinka. Sprawdzono ID ordinal, powtórzenia, końce, kolizje ID, pustą listę, brak odcinka i niezmienność wejść. W osobnej próbie dostępność dc zmienia się między 86399 a 86401 s symulacji, wynik przechodzi z B do D,B. Find udostępnia tylko ID. Wywołujący dostarcza aktualny indeks, a logika nie wylicza godzin przejazdu ani odblokowań.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/ViaDepotBackhaul.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1411Tests.cs i .meta
- W tym katalogu STATUS.md, WYNIKI.md, przed.log, po.log i wymienione pliki proba.

Oba GUID wystąpiły po jednym razie w game/Assets. Bez zmian źródła indeksu, profilu, ekonomii, scen i widoków. Wynik wspólny dla obu skórek. Bez testów GIS i visual-qa. Unity UNVERIFIED zgodnie z D107. Lider uruchamia trzy testy Game.Tests.EditMode.B1411Tests przy odbiorze fali.
