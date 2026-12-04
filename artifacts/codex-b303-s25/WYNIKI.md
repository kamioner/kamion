# B-303 — selektor banku głosu GPS

- **PASS offline** na gałęzi `codex-b303-s25`. Kod poprawki `ccdd8b1ab`. Źródła kryterium: [runda 14, TOP-20 poz. 8](../codex-backlog-r14-s25/WYNIKI.md), [ADR 0328](../../docs/adr/0328-glos-gps-kamion-gps.md) i klucze [PACK](../../tools/audio/gps/pack.py).
- **Przed → po.** `--only 99`, `--only 1 99`, samo `--only` oraz `--only 99 --only 1` zwracały 0 i przepisywały manifest oraz odpowiednio 0, 1, 2 i 1 WAV. Teraz zwracają 2, podają błąd na stderr, zapisują 0 plików i nie rozpoczynają obróbki. Osobna próba potwierdza brak utworzenia katalogu wyjściowego.
- **Poprawne wywołania.** `--only 15` aktualizuje 1 z 2 WAV i 1 z 2 wpisów manifestu. Drugi WAV zachowuje SHA-256 i czas modyfikacji, a jego wpis pozostaje identyczny. Bez flagi wywołanie aktualizuje 2 z 2 klipów. Powtórzone `--only` łączy listy bloków i sprawdza każdą podaną wartość.
- **Testy.** B-303 2/7 → 7/7 PASS, wymagane `test_budget_0221.py`, `test_typology_0238.py`, `test_world_v31.py` i `test_hero_bridge.py` łącznie 77/77 PASS. Logi [przed](przed.txt), [po](po.txt), [GIS](gis.txt). Próba używa syntetycznych fal i podstawionego dekodera, a zapis wykonuje rzeczywisty SoundFile. Uruchomiono przez `wgpy.cmd` z pakietami audio z `tools/audio/uv.lock` w lokalnym katalogu `--target`.
- **Pliki.** `tools/audio/gps/process_pack.py`, `tools/audio/tests/test_gps_process_pack.py`, `STATUS.md`, `artifacts/codex-b303-s25/WYNIKI.md`. Dowody PNG i logi w katalogu zadania.
- **Zakres odbioru.** Kafle do odświeżenia: **0**. Bank produkcyjny pozostał nietknięty. Pominięto Unity, visual-qa High clear/overcast, przebudowę kafli i odtwarzanie na rzeczywistym banku. Załączone PNG są wizualizacją pomiaru offline i zostały obejrzane.
- **Lider po publikacji #12.** W gałęzi integracyjnej użyj `git merge --no-ff codex-b303-s25`. Do kontroli Unity zajmij slot heavy, wywołaj `Game.Editor.Audio.GpsVoiceImporter.ImportBatch` jako `-executeMethod` i potwierdź `GPSVOICEIMPORT_RESULT: OK` oraz zgodność liczby importowanych klipów z `clip_count` manifestu. W przejeździe sprawdź komunikat skrętu i nazwę ronda, następnie zwolnij slot.
- **Propozycja wiersza dla lidera** `| B-303 | PASS offline | Błędne selektory: kod 2, zero zapisów. Poprawna partia: zmiany wyłącznie w jej klipach i wpisach manifestu. 7/7 GPS, 77/77 GIS. | Scalić po #12, 0 kafli. |`

![Stan przed poprawką](przed.png)

![Stan po poprawce](po.png)
