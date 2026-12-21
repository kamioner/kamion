# ADR 0546 · codex-ktl-q5-02-s25

Wariant Win64 powstaje przez `pwsh scripts/build-windows.ps1 -ExperimentalKtl` po zajęciu heavy. Osobny sufiks -ktl i extraScriptingDefines tylko dla tego buildu. Domyślna ścieżka pozostaje wyłączona, sprawdzona w kompilacji offline. Start eksperymentu przez `Kamion.exe -stream 1 -ktl 1 -ktlDir <katalog>`. Bez katalogu używa StreamingAssets/KTL.

Przed zmianą player zawsze zwracał false. Po zmianie Win64 4540e31a05, content 5bd18bdef514, zwrócił False dla 0, True dla 1 i False dla 1 ze złym SHA-256 biblioteki. Unity zwróciło Succeeded, errors=2 warnings=6, 137 s. Przyczyny obu błędów UNVERIFIED. Trzy starty bez wyjątków w logach. Manifest odpowiada export_batch.py. Identyfikator biblioteki to SHA-256 tekstu ktl-library-1, bez potwierdzenia zawartości binarnej. Zły manifest wyłącza KTL. Dla zadeklarowanego kafla błąd pliku, sumy lub adaptera prowadzi do MarkMissing.

W tym worktree brakowało materiałów odbioru. Odtworzone dowody w artifacts/codex-ktl-odbior-unity-s25 dotyczą syntetycznego kafla 209 B. Player potwierdza aktywację flagi. Odczyt i blokadę bez fabryki sprawdzono w rzeczywistych metodach streamera z atrapami Unity. Testy offline 2 passed, 1 skipped (brak KTL_ARCHIVE). GIS 77 passed. Polecenie offline `uv run --no-project --with pytest --with lz4 python -m pytest tests/ktl -q`.

DrivingLab High przed i po, 59 par na pogodę, obejrzane arkusze PNG. 48 clear i 46 overcast różni się bajtowo. Średnia różnica bezwzględna RGB w skali 0–255 wyniosła 0,00192 i 0,00311. Bez widocznej zmiany, w obu seriach naczepa bez ciągnika. Brak oceny szwu w jeździe. Dowody w artifacts/codex-ktl-q5-02-s25. Unity wygenerowało 26 nieśledzonych .meta poza zakresem, pozostawione bez commitu.

Zmiany obejmują BuildCommands.cs, build-windows.ps1, WorldStreamer.cs, KtlPackage.cs z .meta, Offline.cs, test_ktl.py, STATUS.md i WYNIKI.md. Lider powinien podłączyć KtlRootFactory i sprawdzić przejazd na rzeczywistym pakiecie oraz scenie startowej.
