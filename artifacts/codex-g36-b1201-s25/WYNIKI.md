# B-1201 — najdłuższa seria pracy firmy

Gałąź codex-g36-b1201-s25 startowała z a0ccf72ae, potomka 630693abc. Obie zależności są identyczne w tych rewizjach. Brak BACKLOG-S31.md, zastosowano zakres z karty.

## Odtworzenie

`dotnet run --project artifacts/codex-g36-b1201-s25/proba`

SDK 10.0.404. Projekt kopiuje do obj rzeczywiste pliki OperatingStreak.cs, CompanyDaySeries.cs i CashReconciliation.cs, po czym je kompiluje. Bez atrap silnika. Log bazowy [przed.log](przed.log) pochodzi z próby w a1e34551a. [po.log](po.log) zawiera te same projekcje i wynik 6/6 zgodny z asercjami. GUID zdarzeń są losowe i odrębne, znaczenie ma liczba zdarzeń w dniu.

## Wyniki WORKING_VALUE

Baza zwracała dni bez wskazania serii. Tabela pokazuje liczbę zdarzeń od dnia 1 i nowy wynik włącznie z dniami granicznymi.

| Zdarzenia w dniach | Przed, liczności | Po, zakres | Długość |
|---|---|---|---|
| 1,2,4,5 | 1,1,0,1,1 | 4–5 | 2 |
| 1,2,4,5 bez wiersza 3 | 1,1,–,1,1 | 4–5 | 2 |
| brak | 0,0,0 | brak | — |
| brak zakończonych dni | [] | brak | — |
| 1,1,2,3,5 | 2,1,1,0,1 | 1–3 | 3 |
| 2,2,3 przy północy rozpoczynającej dzień 3 | 0,2 | 2 | 1 |

## Pliki i odbiór

- game/Assets/_Project/Gameplay/OperatingStreak.cs i .meta. FindLongest zakłada chronologiczną kolejność Project dla jednej firmy. Jeden przebieg, stała pamięć. Brak serii zwraca null. Wynik wspólny dla obu skórek, bez integracji widoków.
- game/Assets/_Project/Tests/EditMode/B1201Tests.cs i .meta. Oba GUID unikalne w Assets.
- W katalogu raportu znajdują się STATUS.md, WYNIKI.md, oba logi, proba/Program.cs i proba/proba.csproj.

Unity **UNVERIFIED** zgodnie z D107. Lider uruchamia B1201Tests w zbiorczym EditMode po zajęciu slotu. Bez zmian wizualnych i GIS, bez visual-qa i pytest.
