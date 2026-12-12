# B-145 · Tarcie pióra przy nawrocie

**PASS offline. Odbiór w grze UNVERIFIED.** Gałąź codex-g3-dzwiek-piora-s25, wejście 092d75bec63f9fb220541c5949dbab42acc19908, poprawka 5b3884c93. W zakresie WiperDrive, kontrolera kabiny, WAV i audytu brak różnic względem 6da433c56. Paczka #12 c4ba86cd503d ma inny WiperDrive i audyt. Wynik dotyczy wejściowego HEAD.

## Przed i po

Przed poprawką tools/audio/wiper_timing.py odrzucał ślad już przy Intermittent, faza 0,000833333 zamiast 0. Runner zapisuje indeks kroku od zera, ale fazę po Step. Teraz dla śladu z pierwszym krokiem 1 ms audyt ustawia początek na 0, dodaje 1 ms do kolejnych odczytów po Step i zeruje reszty fazy na granicy do 1 µs. switch_off pochodzi sprzed Step. Starsze ślady z fazą początkową 0 pozostają bez przeliczenia.

Po zmianie 13 pełnych cykli × 4 warianty = 52 pomiary. Historyczny zakres ADR 0355 wynosił −16,0 do −0,7 ms. Poniżej aktualny pomiar. Nie zmieniano brzmienia, kontrolera ani ruchu. Kontroler na każdy start ponownie wywołuje Stop i Play z pitch równym długości klipu podzielonej przez czas cyklu. Stuk ma osobne źródło. Nie stwierdzono narastającego dryfu offline uzasadniającego korektę.

| Tryb | Szyba | Szczyt od startu ms | Minimum względem nawrotu ms | Szczyt powrotu względem parku ms |
|---|---|---:|---:|---:|
| Slow / Intermittent | sucha | 304,48 | −15,02 | −271,08 |
| Slow / Intermittent | mokra | 294,65 | +0,27 | −323,50 |
| Fast / FastToOff | sucha | 202,99 | −10,01 | −180,72 |
| Fast / FastToOff | mokra | 196,43 | +0,18 | −215,67 |

Kabina i zewnętrze dają te same czasy. Szczyt stuku +2,75 ms od parkowania. Rozstęp przesunięć minimum w obrębie wariantu 0 ms w 4 cyklach Slow i 6 Fast. Pauza Intermittent 2400 ms. PCM16 mono 48 kHz, pitch 1 i 1,5. Filtr górnoprzepustowy 700 Hz, RMS 961 próbek. Niepewność czasowa śladu do ±1 ms plus do jednej próbki PCM (0,021 ms przed pitch). Połowa okna wygładzania odpowiada 10 ms lub 6,67 ms po zmianie tempa. Minimum opisuje obwiednię, nie subiektywny moment akcentu. Opóźnienie DSP i obrazu nieznane.

## Próba zmiany tempa i dowody

Katalog C:\Users\matma\Documents\Claude\kamion\artifacts\codex-g3-dzwiek-piora-s25 zawiera trace.csv, wav-inputs.csv z SHA256, wav-timing.csv, wykresy 01/02 oraz tests.txt. Polecenia z katalogu worktree w PowerShell po ustawieniu $d na ten katalog dowodów i $py na C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd

```powershell
dotnet run --project tools/audio/wiper-runner -- "$d/trace.csv"
cmd /c $py tools/audio/wiper_timing.py "$d/trace.csv" $d
pwsh -NoProfile -File "$d/change.ps1" | Set-Content "$d/change-utf8.csv" -Encoding utf8
cmd /c $py "$d/reference.py"
cmd /c $py -m pytest -q tools/audio/tests/test_wiper_timing.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

153 PASS w 84,35 s. change.ps1 korzysta z klasy WiperDrive z DLL runnera. Wiersz 0 to stan przed rozpoczęciem pierwszego kroku. Slow → Fast zadano przy 700 ms, nowy cykl ruszył przy 1200 ms. Nawroty 600, 1600, 2400, 3200 ms. Off przy 3100 ms, ostatni park 3600 ms, do 4600 ms brak restartu. dry-reference.wav i wet-reference.wav to rekonstrukcje kabinowe z PCM na osi śladu, lewy kanał zawiera suw, prawy stuk. Ostatnia niezerowa próbka suwu przed konwersją do PCM16 przy 3599,958 ms. Cisza suwu po parku wynika z długości i umieszczenia klipów w modelu.

**Dla lidera** Brak Tractor4x2_TRAKT.prefab i właściwego playera w worktree. Unity nie uruchamiano, obraz bez zmian, VQA UNVERIFIED. W DrivingLab Win64 z tym WiperDrive nagrać wyjście miksera i fazę na wspólnej osi czasu dla suchej i mokrej szyby, w kabinie i z zewnątrz. Powtórzyć Slow → Fast → Off, porównać pierwszy i ostatni nawrót z tabelą i sprawdzić kanał suwu po końcowym parku niezależnie od stuku. Rzeczywiste opóźnienie, dryf i cisza po zatrzymaniu pozostają UNVERIFIED.
