# B-1402 · codex-g38-b1402-s25

Baza a2b6e13f4 nie zawiera BACKLOG-S33.md. Zakres według karty.

## Odtworzenie
```powershell
dotnet run --project artifacts/codex-g38-b1402-s25/proba
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

SDK 10.0.404. proba/proba.csproj kopiuje CargoFit.cs i TrailerSwapImpact.cs do obj przed kompilacją. proba/Program.cs uruchamia asercje. Brak atrap silnika, oba pliki korzystają tylko z biblioteki standardowej.

## Wyniki
Dane i liczby prób WORKING_VALUE. Dla Pallets → LooseBulk bazowy CargoFit.Check zwracał osobne werdykty (baza.log). Na tych samych wejściach Compare zwraca grupy (po.log).

| ID | Wymagania | Przed | Po | Grupa |
|---|---|---|---|---|
| P | Pallets | Compatible | Incompatible | utracone |
| L | LooseBulk | Incompatible | Compatible | zyskane |
| U | null | Unknown | Unknown | nierozstrzygnięte |

Zgodne 1 → 1, niezgodne 1 → 1, nieznane 1 → 1. Zmieniły się ID dostępnych kursów. PASS 8/8 prób .NET z kontrolą braku mutacji. Kolejność wejścia zachowana w grupach. Znane werdykty bez zmiany pominięte. Unknown po dowolnej stronie wystarcza do oznaczenia niepewności. None oznacza jawny pusty zbiór.

Budżety GIS 77/77 PASS (budzety.log). Komenda pytest z TEMP i TMP w katalogu zadania.

## Pliki i odbiór
- game/Assets/_Project/Gameplay/TrailerSwapImpact.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1402Tests.cs i .meta
- W katalogu zadania STATUS.md, WYNIKI.md, proba/Program.cs, proba/proba.csproj, baza.log, po.log i budzety.log.

Unity UNVERIFIED według D107. Lider uruchamia B1402Tests w zbiorczym EditMode. Bez zmian UI, profilu, scen i CargoFit. Bez visual-qa i build_world.
