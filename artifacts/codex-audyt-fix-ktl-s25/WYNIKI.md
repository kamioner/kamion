# KTL przed eksportem etapu 3 — codex-audyt-fix-ktl-s25

Weryfikacja offline 20.12.2026 na własnej gałęzi. Testy KTL 2/2, budżety 77/77. Blokada eksportu pozostaje u lidera.

| Ustalenie | Zmiana | Test |
|---|---|---|
| Helium K-01 | Zachowano ENTRY eksportera. Czytnik przeszedł z 24 na 28 B. Od bajtu 152 wpisy LE, 7 × u32 w kolejności typ, wersja, offset absolutny, rozmiar zapisany, rozmiar surowy, liczność, CRC32 bloku. Limity WORKING_VALUE 64 → 256 sekcji, 4 194 304 łącznie → 1 000 000 rekordów na sekcję, 16 MiB na blok, 64 MiB na kafel. | test_current i test_archive porównują ponowny zapis Pythona z oryginałem oraz metadane i bajty każdej sekcji odczytanej w .NET z Pythonem. |
| Helium K-04 i Codex TOP 1 | Usunięto Cube. Build gracza ignoruje flagę i override, pomija kolejkę. W edytorze brak fabryki, null, wyjątek lub brak renderera albo kolizji kończy się MarkMissing. | Probe.Load liczy wywołania MarkMissing i dojścia do rejestracji. Po awariach poprawna fabryka przechodzi. Osobna kompilacja Player. |
| Codex TOP 2 | Jeden czytnik. KTL1 odrzucany zawsze, usunięto zależność od pliku .crc. Limit przed alokacją, w zadaniu weryfikacja generatora 2, biblioteki 1, oczekiwanego ID, katalogu, CRC i LZ4. | KTL1 bez CRC, naruszenia nagłówka i wpisów, błędne CRC, błędne LZ4 z poprawnym CRC, 64 MiB + 1 B, anulowanie, odrzucenie wersji archiwalnej przy ładowaniu. |
| Helium K-05 | Zamiast tablicy rozmiaru biblioteki bufor SHA 65 536 B i odczyt zakresu z tego samego uchwytu. Limit long. Ostatni użytkownik anuluje odczyt, uchwyt pozostaje do końca pracy z buforami. | Probe.Provider sprawdza współdzielenie, odczyt ostatniego bajtu, zły SHA, unload, ponowne użycie klucza i Dispose. Bez pomiaru szczytu RAM. |

## Dowody

- interop.log — .NET SDK 10.0.404, Player i Editor po 0 ostrzeżeń i błędów. Kompilowano pełny KtlReader i KtlProvider oraz fragment WorldStreamer do bramki rejestracji z zastępnikami API Unity.
- F:/kamion-archiwum/ktl-podlasie — podlaskie-077-093 (1 195 364 B), podlaskie-078-120 (928 388 B), podlaskie-081-119 (993 932 B). Zgodność 3/3, 18/18 sekcji. Wszystkie mają generator 1. Generator 2 sprawdzony na syntetycznym kaflu schema.encode.
- budget.log — test_budget_0221.py, test_typology_0238.py, test_world_v31.py i test_hero_bridge.py, 77 passed. Po tym przebiegu wyłączono wywołanie kolejki w graczu i powtórzono testy KTL.
- Pliki w gałęzi — tools/worldgen/ktl/schema.py, w game/Assets/_Project/World/Runtime przeniesienie Procedural/KtlReader.cs do Streaming/KtlReader.cs (Game.World), Streaming/WorldStreamer.cs, Procedural/KtlProvider.cs, tests/ktl/Offline.cs, tests/ktl/test_ktl.py, STATUS.md i niniejsze dowody.

## Integracja

KtlProvider.Load przyjmuje osobno SHA-256 archiwum i tileLibraryId z zaufanego manifestu. Schedule dostaje delegat ReadAsset. Eksporter używa SHA-256 tekstu ktl-library-1 jako ID wersji. W edytorze ustawić WorldStreamer.KtlExpectedLibrarySha256 na oczekiwane 32 bajty ID. Bez nich odczyt jest blokowany.

Bez Unity zgodnie z D107, bez wizualnego QA, przejazdu, pełnej kompilacji gry, integracji Jobów i masowego eksportu. Obecność komponentów nie potwierdza przejezdności. Lider powinien sprawdzić próbny eksport generatora 2 i manifest przed zdjęciem hold-ktl.txt. Kafle generatora 1 trzeba wygenerować ponownie dla tego runtime.

Powtórzenie z katalogu worktree w PowerShell (wgpy nie zawierał lz4)

~~~powershell
$env:PYTHONPATH="$pwd/artifacts/codex-audyt-fix-ktl-s25/deps"
uv pip install --target $env:PYTHONPATH --python-version 3.12 lz4==4.4.5
$env:KTL_ARCHIVE='F:/kamion-archiwum/ktl-podlasie'
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -qs tests/ktl
~~~
