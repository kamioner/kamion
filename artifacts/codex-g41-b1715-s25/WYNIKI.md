# B-1715 — sekundy pracy agregatu według dni

Gałąź codex-g41-b1715-s25. Start 36f0a0379 zawiera wskazaną bazę 56bd151e3.
Wynik offline PASS. Unity, EditMode i visual-qa UNVERIFIED zgodnie z D107.

## Próba WORKING_VALUE

Uruchom z korzenia worktree `dotnet run --project artifacts/codex-g41-b1715-s25/proba`.
SDK 10.0.404, C# 9. Kopie CargoFit.cs i ChillDailyMinutes.cs zgodne z Assets według SHA-256.
Brak atrap silnika i zależności Unity. Po zmianach źródeł odśwież obie kopie w proba.
Przed wdrożeniem model odniesienia liczył aktywne sekundy pojedynczo (baza.log).
Po wdrożeniu Program.cs porównuje wynik z tym samym modelem (dotnet.log).

Granice [10,70,131,190,250,310], okresy [300,330), [68,134), [1,11), [180,190).

| Deklaracja | Model przed | Raport po |
|---|---|---|
| null | Unknown, brak sumy | Unknown, brak sumy |
| None | Incompatible, brak sumy | Incompatible, brak sumy |
| Refrigeration | [3,61,13,0,10], 87 s | [3,61,13,0,10], 87 s |

Przyjęto nieujemne czasy long. Kolejne rosnące północe wyznaczają dni, skrajne wyznaczają okno.
Okresy mogą się stykać. Sortowanie kopii zachowuje wejście. Błędne okresy także poza oknem powodują wyjątek.
Suma pochodzi z przyciętych okresów przed podziałem. Sprawdzono także long.MaxValue i pustą listę pracy.
Temperatury i ekonomia nie uczestniczą w obliczeniu czasu z gotowych okresów.
Budżety GIS z czterech plików karty przeszły, 77/77 w 70,06 s (budzety.log, komenda w STATUS.md).

## Pliki i odbiór

- game/Assets/_Project/Gameplay/ChillDailyMinutes.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1715Tests.cs i .meta
- artifacts/codex-g41-b1715-s25/ zawiera STATUS.md, WYNIKI.md, trzy logi oraz projekt proba.

Bez zmian widoków, profilu i scen. Lider uruchamia zbiorczo EditMode w slocie Unity i sprawdza cztery testy B1715Tests.
