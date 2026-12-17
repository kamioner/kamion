# B-1806 — codex-g42-b1806-s25

Baza 36f0a0379 bez S37, zakres według karty. PASS offline.
W game/Assets/_Project dodano Gameplay/BulkLoaderQueue.cs i Tests/EditMode/B1806Tests.cs wraz z .meta.
W artifacts/codex-g42-b1806-s25 dodano STATUS.md, WYNIKI.md, proba/{Program.cs,proba.csproj}, przed.log, po.log i gis.log.

Próba: `dotnet run --project artifacts/codex-g42-b1806-s25/proba`. SDK 10.0.404 kopiuje rzeczywiste CargoFit.cs i BulkLoaderQueue.cs do obj. Bez atrap silnika.
Dane WORKING_VALUE i wyniki w przed.log oraz po.log. Baza CargoFit sprawdza tylko deklarację, bez harmonogramu.
Przed i po null → Unknown, None → Incompatible, LooseBulk → Compatible. Pierwsze dwa wyniki blokują obliczenia.
Po zmianie dla LooseBulk z 4 zgłoszeń przydzielono 3. A → A [20,28), b → b [20,24), c → b [24,27). Czekanie odpowiednio 10, 10 i 12 s. X pominięto z powodu braku stanowiska dla żwiru.
Założenia: jedna deklaracja na scenariusz, zgodność według listy ID materiałów stanowiska, zajętość początkowa do FreeFromSeconds. Wadliwe dane zgłaszają ArgumentException lub jej podtyp, przepełnienie OverflowException.
GIS przez wgpy.cmd (komenda w STATUS.md z dodatkowym --basetemp=artifacts/codex-g42-b1806-s25/tmp-gis i PYTHONDONTWRITEBYTECODE=1) — 77 passed, gis.log.
Unity i 4 testy NUnit EditMode UNVERIFIED wg D107. Bez zmian UI, scen, profilu i bez visual-qa.
Lider po integracji fali i zajęciu slotu: `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`.
