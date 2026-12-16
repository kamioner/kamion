# B-1601 • codex-g40-b1601-s25

Baza 56bd151e3 nie zawiera BACKLOG-S35.md. Zakres według przekazanej karty.
Polecenie z katalogu worktree: `dotnet run --project artifacts/codex-g40-b1601-s25/proba`.
SDK 10.0.404, 13/13 PASS. Log w [proba.log](proba.log), wejścia i ręczny model bazowy w [baza.txt](baza.txt).
Przed kompilacją proba/proba.csproj kopiuje rzeczywiste CargoFit.cs oraz PalletRowCapacity.cs do obj. Asercje w proba/Program.cs. Bez atrap silnika i zależności Unity.

## Porównanie WORKING_VALUE

Model bazowy zakłada tylko orientację początkową. CargoFit sam ocenia deklarację. Paleta 800 × 1200 mm, podłoga w mm, wyniki jako rzędy × kolumny.

| Deklaracja | Podłoga | Obrót dozwolony | Przed | Po |
|---|---|---|---|---|
| Pallets | 2400 × 2400 | tak | 2 × 3 = 6 | 2 × 3 = 6, bazowa przy remisie |
| Pallets | 2400 × 2399 | tak | 1 × 3 = 3 | 2 × 2 = 4, obrócona |
| Pallets | 2400 × 2399 | nie | 1 × 3 = 3 | 1 × 3 = 3, bazowa |
| null | 2400 × 2400 | tak | Unknown | Unknown bez układu |
| None | 2400 × 2400 | tak | Incompatible | Incompatible bez układu |

Dodano game/Assets/_Project/Gameplay/PalletRowCapacity.cs i game/Assets/_Project/Tests/EditMode/B1601Tests.cs oraz oba .meta. Sprawdzono unikalność GUID w śledzonych .meta. Przebieg prac w STATUS.md.
Dla Compatible wymiary niedodatnie zgłaszają ArgumentOutOfRangeException. Brak miejsca daje układ o pojemności zero. Iloczyn dwóch dodatnich int mieści się w long. Wyłącznie geometria jednolitych rzędów, bez optymalizacji mieszanej i oceny masy. Wspólna logika bez zmian UI, profilu i CargoFit.

Unity UNVERIFIED według D107. Lider uruchamia B1601Tests w zbiorczym EditMode przy odbiorze fali 40. Bez visual-qa, build_world i testów GIS. Dowody wyłącznie w worktree zgodnie z ograniczeniem zapisu karty.
