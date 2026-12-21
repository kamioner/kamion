# KTL Q5-03 S25

Walidacja danych PASS. Zakres to suma ID z migawki odbioru i dwóch dodatkowych plików. Nie ustalono kompletności geograficznej etapu 3.
Przed zmianą 4034 wpisy, 4036 plików, 4027 odczytów OK. Siedem plików v1 miało poprawny SHA i brak pola generator w wierszu. Poza migawką były podlaskie-115-072 i podlaskie-115-073.
Eksport dziewięciu ID od źródeł zajął 135,61 s, 7 665 065 B, 0 ponad cel. KtlReader.cs przez .NET 10 odczytał 9/9 i 54 sekcje, następnie 4036/4036 na prywatnej kopii. Archiwum pozostało bez zmian.

Eksporter bada wersje, sekcje, CRC, SHA, rozmiar, ID i zgodność zbiorów po eksporcie oraz w trybie --validate. Pełny odczyt zwiększa czas zakończenia partii. Przy równoległych zapisach powtórzyć walidację po zatrzymaniu wszystkich autorów. --list-file wskazuje wymagane ID. Częściowy sukces zwraca błąd.
Testy w tym cztery zestawy budżetowe dały 81 zaliczeń i jedno pominięcie. Powtórka tests/ktl z KTL_ARCHIVE na trzech historycznych v1 dała 2/2, łącznie 82 różne testy zaliczone.

Dowody w artifacts/codex-ktl-q5-03-s25. Podczas pracy manifest odbioru zmienił się na jednoelementowy. source-manifest.json z archiwum ma te same 4034 ID co source-read.csv i identyczny wynik audytu jak pierwotna migawka (before.json i source-check.json). Lista ids.txt, poprawki ktl/, log export.txt, after.json, candidate-manifest.json, candidate.json, read.csv, read-all.csv, tests.txt, interop.txt. Sonda probe/ kompiluje kopię KtlReader.cs.
Obejrzano wcześniejsze PNG High clear i overcast (reference.jpg). Pary identyczne bajtowo, widać teren i niebo. Przy factory=False nie potwierdzają renderowania poprawki. Nie uruchamiano Unity. Po podłączeniu fabryki lider powinien powtórzyć visual-qa i jazdę.

Odtworzenie w nowym pustym katalogu z konsoli worldgen z lz4, po ustawieniu $d na katalog dowodów i $src na archiwum tylko do odczytu:

    python "$d/stage.py" $src "$d/ktl" artifacts/ktl-candidate "$d/source-manifest.json"
    python tools/worldgen/ktl/export_batch.py --validate --out artifacts/ktl-candidate
    dotnet run --project "$d/probe" -- artifacts/ktl-candidate
