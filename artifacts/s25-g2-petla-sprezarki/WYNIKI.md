# B-144 · Szew sprężarki

Gałąź codex-g2-petla-sprezarki-s25. Baza 5f2bc53ad6adeff08e4535d66af49243697a56c5, pomiar A 9c5461dc6, generator e0b9630cd, regresja 1b98a949a, ostateczna faza abb5e63c6.

Kryteria pomiarowe spełnione dla domyślnego ziarna 63. W tools/audio/sfx_layers.py usunięto składowe poniżej 3 Hz i przesunięto cyklicznie początek o 11744 próbki (WORKING_VALUE). Parametry dobrano dla tego renderu. Bez wycinania uderzeń. Nowy tools/audio/tests/test_compressor_seam.py kontroluje obie perspektywy. Pozostałe pliki to STATUS.md, raport, skrypty i logi w artifacts/s25-g2-petla-sprezarki.

| Miara A → B | Zewnętrzna | Kabina |
|---|---:|---:|
| RMS końca dBFS | −25,852 → −19,837 | −23,802 → −18,288 |
| RMS początku dBFS | −17,443 → −19,701 | −15,800 → −18,292 |
| Początek minus koniec dB | +8,409 → +0,137 | +8,002 → −0,004 |
| Skok bezwzględny w jednostkach PCM16 | 21 → 1 | 20 → 4 |
| DC × 10⁶ FS | +8031,177 → −15,222 | −15,213 → −15,183 |
| True peak dBTP | −5,995 → −5,995 | −5,513 → −5,372 |
| RMS całości dBFS | −19,989 → −19,876 | −18,405 → −18,263 |
| Szpilka HF dB | 21,210 → 5,032 | 21,561 → 5,990 |

Okna po 50 ms (2400 próbek), mono 48 kHz, 96000 próbek = 2 s przed i po. Metoda codex-audio-levels-s25, clip_audit i el_analyze, true peak resample_poly 4× jak pc_capture, limit −1 dBTP z audytu peaks. HF powyżej 4 kHz według el_analyze, margines kabiny do 6 dB tylko 0,010 dB (ADR 0138/0142). Tolerancje testu 0,25 dB WORKING_VALUE.

measure.py odwzorowuje render_all (−6 dBFS, mech, limit kabiny −1 dBFS). W wgpy brak soundfile, użyto kwantyzacji float32 do PCM16 przez floor i zapisu scipy. Wynik A zgodny z klipy.csv audytu do wykazanej precyzji. select_phase.py uruchamiać na źródle A. A.log, B.log i hf.log zawierają pomiary. WAV poza Git, A-ext.wav i B-ext.wav oraz A-cab.wav i B-cab.wav mają po cztery identyczne powtórzenia bez dodatkowego gainu. hf.py sprawdza długość i powtórzenia.

pytest przez wgpy.cmd, audio.log 1 passed po ostatniej zmianie, gis.log 77 passed przed ostatnim przesunięciem o 4 próbki. git diff --check czysty. Bank niepublikowany. Odsłuch UNVERIFIED, brak możliwości oceny słuchowej. Win64 i VQA High clear/overcast przed i po oraz PNG UNVERIFIED, brak Tractor4x2_TRAKT.prefab w worktree, Unity nie uruchamiano.

Lider może rozpocząć od poniższej komendy w katalogu dowodów. Porównać A i B przy stałej głośności na 2., 4. i 6. sekundzie, zwracając uwagę na klik i rytm. Następnie odbiór Win64 i VQA w projekcie z prefabem.

    'A-ext','B-ext','A-cab','B-cab' | ForEach-Object { (New-Object System.Media.SoundPlayer((Resolve-Path "$_.wav").Path)).PlaySync() }
