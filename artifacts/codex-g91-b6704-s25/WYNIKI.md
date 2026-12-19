# B-6704 · codex-g91-b6704-s25
SHA kodu i testów 70e96c8cf1e54d25d375f331f5c7dd08c444973d. Baza 1d4ce4c9 bez modelu i testów B-6704.
Dodano Gameplay/BowlingPinSets.cs i Tests/EditMode/B6704Tests.cs pod game/Assets/_Project oraz oba .meta. Każdy GUID występuje raz. Get-FileHash potwierdził zgodność 3 kopii w proba.
Game.Tests.EditMode.B6704Tests — .NET SDK 10.0.404, NUnit 3.14, 10/10 PASS, 47 wywołań Assert z pętlą i parametrami (16+9+4+3+8+7). Log offline.log.
Dane WORKING_VALUE przed → po przy rozmiarze 2
- z,a,Z,B,A i uszkodzony 0 → [A,B], [Z,a], reszta z. Identycznie w obu przebiegach, wejście bez zmian.
- A/I y,x oraz A/II a i B/I b,d (d uszkodzony) → A/I [x,y], reszty A/II a i B/I b. Dwie pojedyncze sztuki różnych modeli bez pełnej grupy → CanDeliver=false.
Przyjęto identyfikatory tekstowe ordinal i kontrolę duplikatów także wśród uszkodzonych. Unknown/Incompatible kończą kurs przed walidacją, bez planu. Przy Compatible błędne dane zgłaszają wyjątek.
Komendy z katalogu worktree
```powershell
dotnet test artifacts/codex-g91-b6704-s25/proba -c Release --logger 'console;verbosity=normal'
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```
GIS 77/77 PASS w 118,72 s (gis.log). Bez Unity, build_world i visual-qa. Brak zmian wizualnych.
Unity UNVERIFIED wg D107. Lider uruchamia EditMode zbiorczo i sprawdza 10 przypadków klasy w XML.
