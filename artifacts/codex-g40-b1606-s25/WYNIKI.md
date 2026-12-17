# B-1606 · codex-g40-b1606-s25

Start d3589a9100 zawiera bazę 56bd151e3. Implementacja 28e6e9821, NUnit 08175b23c.
Wszystkie dane scenariusza to WORKING_VALUE w kg. Limit 1000, zajęte 200, kolejno Z 800, B 10, A 20.

| Deklaracja | Przed (CargoFit, bez wyniku masy) | Po (Calculate) |
|---|---|---|
| null | Unknown | Unknown, brak liczb |
| None | Incompatible | Incompatible, brak liczb |
| Pallets | Compatible | Calculated, razem 1030, zapas −30, pierwsza B |

Przy limicie 1030 zapas wynosi 0. Przy limicie 100 zapas wynosi −930. W obu przypadkach ID jest puste, bo żadna sztuka nie powoduje przejścia z dopuszczalnej masy do przeciążenia.
Przyjęto całkowite kg typu long, nieujemny limit i zajętość, dodatnie masy oraz unikalne niepuste ID porównywane ordinalnie. Błędy i przepełnienie nie zwracają częściowych sum.

## Dowody offline

- `dotnet run --project artifacts/codex-g40-b1606-s25/proba` — SDK 10.0.404, 20/20 PASS i kontrola kolejności. Logi [przed](przed.log) i [po](po.log). Program bazowy z commitu 356c25f2d. Projekt proba/proba.csproj kopiuje CargoFit.cs i PalletPayloadMargin.cs do obj przed kompilacją. Asercje w proba/Program.cs. Bez atrap silnika i zależności Unity.
- [Budżety GIS](gis.log) — 77/77 PASS w 147,78 s. Komenda wgpy w STATUS.md.
- Nowe pliki gry pod game/Assets/_Project to Gameplay/PalletPayloadMargin.cs i Tests/EditMode/B1606Tests.cs oraz ich .meta. Oba GUID sprawdzone w Assets. Bez zmian UI, scen i zapisu.
- Unity i NUnit EditMode UNVERIFIED według D107. Bez renderów i buildu. Lider uruchamia testy zbiorczo przy odbiorze fali 40.
