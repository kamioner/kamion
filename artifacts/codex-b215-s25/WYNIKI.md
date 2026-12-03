# B-215 · odbiór offline skrótu Windows

**Wynik.** Wykonano cztery przypadki z backlogu i kontrolę bezpośrednią. Wygenerowany `Kamion-okno.cmd` uruchamia atrapę z katalogu paczki i przekazuje flagi okna oraz dodatkowy argument ze spacją. Przy natychmiastowym błędzie kod widoczny przez skrót wynosił 0.

| Przypadek | Kod procesu wywołującego | stdout / stderr | Obserwacja |
| --- | ---: | --- | --- |
| Ścieżka `Łódź i żółć` | 0 | puste / puste | Atrapa potwierdziła właściwą ścieżkę EXE i komplet argumentów. |
| Wywołanie z `obcy katalog` | 0 | puste / puste | Skrót znalazł EXE obok siebie. Atrapa odziedziczyła obcy cwd. |
| Brak EXE obok CMD | 1 | pusty / ścieżka brakującego pliku | Windows pokazał komunikat o braku pliku. Kod i stderr zapisano po zamknięciu okna. |
| Natychmiastowy błąd przez CMD | 0 | puste / puste | CMD nie przekazał sygnału niepowodzenia. Atrapa odnotowała zaplanowany kod 23 i zakończyła się bez okna gry. |
| Ta sama atrapa wywołana bezpośrednio | 23 | argumenty i cwd / komunikat błędu | System zwrócił kod 23. W porównaniu z wywołaniem bezpośrednim przez skrót dostępne było 0 z 2 strumieni z treścią. |

**Dowody.** [CMD](Kamion-okno.cmd) · [syntetyczny ZIP z atrapą](probka-syntetyczna.zip) · [pełne wyniki](probe-result.json) · [wejście przed próbą](offline-before.png) · [wynik po próbie](offline-after.png) · [okno Windows](missing-dialog.png). Obejrzano trzy PNG. Z archiwum rozpakowano dwie identyczne kopie skryptu. Próbę wywołano przez `cmd /d /u /c call`, a okno braku pliku zaobserwowano i zamknięto programowo.

**Testy.** 82 testy dystrybucji i 77 testów czterech bramek GIS, 159 zaliczonych w 79,10 s. Jedno ostrzeżenie pytest dotyczy `record_property` i formatu JUnit. [Log](pytest.txt) · [JUnit](pytest.xml)

**Pliki.** Zaktualizowano oba wiersze w `docs/owner/BACKLOG-S21.md` oraz `STATUS.md`. [probe.py](probe.py) i [Stub.cs](Stub.cs) odtwarzają próbkę przez `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B artifacts/codex-b215-s25/probe.py`. Generator wydania pozostał w badanej wersji.

**Dla lidera po publikacji #12.** W osobnej kopii rozpakowanej paczki zapisz `gitSha` i `contentHash`, uruchom skrót dwuklikiem i potwierdź Boot w oknie. Z kopii usuń przez zmianę nazwy dostęp do EXE i powtórz dwuklik, aby potwierdzić komunikat. Jeśli prawdziwy player kończy się przed Boot, porównaj kod bezpośredniego uruchomienia z wynikiem CMD. Dwuklik w Eksploratorze, rzeczywisty player i kadry Unity High clear/overcast są `UNVERIFIED`. Przy odbiorze wizualnym #12 powtórz i obejrzyj te same kamery zgodnie z BUILD-12 pod slotem heavy. Kafle do odświeżenia po B-215: brak. Unity, przebudowa świata i generowanie audio pozostały poza próbą.
