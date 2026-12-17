# B-1609 · codex-g40-b1609-s25

Start d3589a9100 zawiera 56bd151e3. CargoFit.cs bez różnic. Wszystkie dane stosu to WORKING_VALUE.

| Od dołu | Masa kg | Limit kg | Wolno postawić na niej kolejną | Masa powyżej kg | Naruszenie |
|---|---:|---:|---|---:|---|
| A | 80 | 100 | tak | 110 | przekroczenie o 10 kg |
| B | 60 | 50 | nie | 50 | zakaz piętrowania |
| C | 50 | 0 | nie | 0 | brak |

Przed zmianą (przed.log) CargoFit oceniał tylko wyposażenie. Po zmianie (po.log) null nadal daje Unknown, None daje Incompatible, oba bez wierszy. Pallets daje Compatible i trzy wiersze z tabeli. B i C osobno mieszczą się na A. Compatible dotyczy wyposażenia, bezpieczeństwo stosu wymaga sprawdzenia obu flag każdego ID.

Próba PASS na SDK 10.0.404. Uruchom z katalogu worktree.
```powershell
dotnet run --project artifacts/codex-g40-b1609-s25/proba
```
proba/proba.csproj kopiuje CargoFit.cs i PalletStackSupport.cs do obj przed kompilacją. proba/Program.cs sprawdza też oba naruszenia jednocześnie, błędne dane, przepełnienie i zachowanie wejścia. Bez atrap silnika i zależności Unity.

Budżety GIS (gis.log) 77 zaliczonych w 146,62 s.
```powershell
$env:PYTHONDONTWRITEBYTECODE='1'
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider --basetemp=artifacts/codex-g40-b1609-s25/tmp tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

Nowe pliki pod game/Assets/_Project to Gameplay/PalletStackSupport.cs oraz Tests/EditMode/B1609Tests.cs z własnymi .meta. Poza nimi tylko ten katalog dowodów wraz z STATUS.md.

Przyjęto jeden niepusty stos, unikalne ID porównywane ordinalnie, dodatnie całkowite kg i nieujemne limity. Liczona jest suma nad każdą sztuką, bez geometrii i rozdziału obciążeń między stosami. Bez integracji widoków, zmian profilu i scen. Unity i cztery testy NUnit UNVERIFIED do zbiorczego odbioru fali przez lidera (D107). Bez visual-qa.
