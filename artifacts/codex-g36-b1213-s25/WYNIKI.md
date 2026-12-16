# B-1213 — wynik offline PASS

Gałąź codex-g36-b1213-s25 startowała z a0ccf72ae, potomka 630693abc. Wobec braku BACKLOG-S31.md zastosowano zakres z karty.

## Odtworzenie

`dotnet run --project artifacts/codex-g36-b1213-s25/proba`

SDK 10.0.404. Projekt kopiuje DeliveryLedger.cs i PendingByRoute.cs do obj i kompiluje je razem z Program.cs. Bez atrap silnika i bez Unity. Próba konstruuje migawki przez wewnętrzne konstruktory w tym samym zestawie. Testy NUnit używają publicznego API profilu tymczasowego i rozliczają B przed przyjęciem drugiego A.

## Dowody

Dane syntetyczne i liczby prób WORKING_VALUE. [Przed](przed.log) i [po](po.log) mają identyczne wejścia. Skróty ID oznaczają pierwsze pola GUID.

| Przed, płaska lista Deliveries | Po, PendingByRoute.Build |
|---|---|
| A/1/null, B/2/0 PLN, A/3/null | 1 grupa A [1, 3], migawka bez zmian |
| 0 wpisów | 0 grup |

Dodatkowa próba A/a/A dała 2 grupy A [1, 3] i a [2]. Przyjęto dokładne porównanie DefinitionId (Ordinal). Wynik ILookup jest wspólny dla obu skórek. Bez zmian UI, API księgi i zapisu.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/PendingByRoute.cs oraz .meta
- game/Assets/_Project/Tests/EditMode/B1213Tests.cs oraz .meta
- W katalogu raportu znajdują się STATUS.md, WYNIKI.md, przed.log, po.log, proba/Program.cs i proba/proba.csproj.

GUID obu plików są unikalne w game/Assets. Unity i NUnit EditMode UNVERIFIED zgodnie z D107. Lider uruchamia Game.Tests.EditMode.B1213Tests przy odbiorze fali. Bez visual-qa i testów GIS, zakres obejmuje tylko logikę C#.
