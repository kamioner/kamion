# B-1512 · codex-g39-b1512-s25

Baza febbc8e81 bez BACKLOG-S34. Zakres według karty. Wynik offline PASS.
Komenda z katalogu worktree: `dotnet run --project artifacts/codex-g39-b1512-s25/proba`.
SDK 10.0.404 kopiuje do obj rzeczywiste GatePlanDivergence, GateWaypoint, CompanyDirectory, DeliveryReceipt i DeliveryLedger. Bez atrap silnika, bez odczytu profilu. Program.cs buduje punkty przez katalog i TryCreate.

## Przed i po

Dane i liczby prób WORKING_VALUE. Model odniesienia to SequenceEqual na trójkach identyfikatorów przygotowany w próbie (commit 2cc36471f). Logi przed.log i po.log zawierają te same wejścia. A oznacza r/c/a.

| Wejście | Równe w bazie | Wynik | Wspólny początek | Pierwsze przed / po |
|---|---|---|---:|---|
| A,A → A | nie | Shortened | 1 | druga A / brak |
| pusty → pusty | tak | Identical | 0 | brak / brak |
| A → A,A | nie | Extended | 1 | brak / druga A |
| A,A → A,R/c/a | nie | Diverged | 1 | A / R/c/a |
| A → r/C/a lub r/c/A | nie | Diverged | 0 | A / zmieniona brama |
| A,A → A,A | tak | Identical | 2 | brak / brak |

7 porównań z kontrolą tożsamości punktów i braku mutacji oraz 4 odrzucenia przeszły. Brak planu daje ArgumentNullException, brak punktu także po rozbieżności daje ArgumentException. Katalog waliduje klucze. Koszt liniowy, stała pamięć dodatkowa.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/GatePlanDivergence.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1512Tests.cs i .meta
- W tym katalogu STATUS.md, WYNIKI.md, proba/Program.cs, proba/proba.csproj, przed.log, po.log i gis.log.
- Budżety GIS 77/77 PASS w 118,36 s. Komenda w STATUS.md, log w gis.log.
- Unity UNVERIFIED zgodnie z D107. Lider uruchamia Game.Tests.EditMode.B1512Tests przy odbiorze fali 39. Bez visual-qa i zmian wizualnych. Obie skórki mogą korzystać z tego samego wyniku. Bez integracji widoków, zmian zapisu i scen.
