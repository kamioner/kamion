# B-1302 · codex-g37-b1302-s25

Baza a0ccf72ae bez BACKLOG-S32.md. Zakres według karty w zleceniu.
DayProfitTarget.Evaluate zwraca jeden wynik na dzień w kolejności wejścia. Met oznacza osiągnięcie lub przekroczenie celu. ShortfallPln wynosi wtedy zero. Obliczenia w decimal.

## Próba WORKING_VALUE, cel 10 PLN

Przed zmianą CompanyDaySeries udostępniał salda bez oceny celu. Obie próby odtwarzają te same kwoty i dni. Techniczne GUID zdarzeń są losowe.

| Dzień | Otwarcie → zamknięcie przed | Zysk po | Cel | Brak PLN |
|---|---|---|---|---|
| 0 | 100 → 110 | 10 | tak | 0 |
| 1 | 110 → 107 | −3 | nie | 13 |
| 2 | 107 → 117,01 | 10,01 | tak | 0 |
| 3 | 117,01 → 127 | 9,99 | nie | 0,01 |
| 4 | 127 → 137 | 10 | tak | 0 |

Pusty zakres dał 0 dni i 0 wyników. Zachowano kolejność 4, 0, 1, referencje dni, salda i identyfikatory zdarzeń.

## Dowody i pliki

- `dotnet run --project artifacts/codex-g37-b1302-s25/proba` (SDK 10.0.404). Logi [przed](przed.log) i [po](po.log), 8/8 PASS łącznie z kontrolami bazowymi. proba/proba.csproj kopiuje do obj rzeczywiste CashReconciliation.cs, CompanyDaySeries.cs i DayProfitTarget.cs. Asercje w proba/Program.cs. Bez atrap silnika.
- `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` — [77 zaliczonych](gis.log).
- W game/Assets/_Project dodano Gameplay/DayProfitTarget.cs i Tests/EditMode/B1302Tests.cs wraz z .meta. Oba GUID unikalne w Assets. Postęp w STATUS.md.

Unity UNVERIFIED (D107). Lider uruchomi Game.Tests.B1302Tests przy odbiorze fali. Bez zmian UI, profilu i scen, bez build_world i visual-qa.
