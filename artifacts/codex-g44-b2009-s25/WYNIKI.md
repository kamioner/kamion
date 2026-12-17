# B-2009 — który protokół obowiązuje?

PASS offline. Gałąź codex-g44-b2009-s25 od b887c95397 zawiera bazę e2bbd0c2d4.

Dodano game/Assets/_Project/Gameplay/ReceiptReceiptRevision.cs i game/Assets/_Project/Tests/EditMode/B2009Tests.cs wraz z unikalnymi .meta. W katalogu raportu są BAZA.md, STATUS.md, WYNIKI.md, proba/Program.cs, proba/proba.csproj, dotnet.log i gis.log.

## Odtworzenie

    dotnet run --project artifacts/codex-g44-b2009-s25/proba

SDK 10.0.404, C# 9, kontrola przepełnień. MSBuild kopiuje rzeczywiste CargoFit.cs i ReceiptReceiptRevision.cs do obj. Brak atrap silnika i zależności Unity. Log dotnet.log zawiera wejścia i wyniki. Próby WORKING_VALUE, 16/16 PASS, w tym kontrola niezmienności wejść.

Model bazowy z BAZA.md pozostawiał P po Compatible. W czterech podstawowych próbach Pallets trafność wzrosła z 0/4 do 4/4. Odwrócone korekty ze szkicem dały B. Dwie gałęzie, cykl i brak poprzednika dały odpowiednio Fork, Cycle i Orphan bez bieżącego ID. Deklaracje null i None zachowały Unknown i Incompatible. Sam szkic pozostawia P.

Jedna dostawa na wywołanie. Limit dotyczy podpisanych korekt. Przyjęto, że każdy błąd blokuje wybór, także poza głównym łańcuchem. Flagi można łączyć. Duplikat podpisanego ID, kolizja z oryginałem, puste ID lub przekroczenie limitu kończą walidację jako InvalidInput. Brak sumowania, kwot i przedziałów czasowych w regule następstwa. Bez księgowania i integracji z UI.

    cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

GIS 77/77 PASS w 93,11 s (gis.log). Unity UNVERIFIED według D107. Lider uruchamia B2009Tests w zbiorczym EditMode. Bez build_world i visual-qa, brak zmian wizualnych.
