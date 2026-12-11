# Status B-232

- Krok 1. Przeczytano reguły i ADR 0328/0329. Przydzielona czysta gałąź startuje z `fc8c85a757771d099a3506e8f98b567c0b68f4c3`, po bazie triage’u `1fae0ade2`. HANDOVER odnotowuje publikację 81/81 kafli #12. Kod odtwarzacza nadal pochodzi z `6c50cf2a5`, a audyt `206cb43fa` wskazuje identyczne tłumienie przy UI 0 i 50%.
- Następna komenda po dopisaniu regresji i zajęciu slotu heavy to `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter NavVoicePlayer0328Tests`.

- Krok 2. Dopisano regresje EditMode z próbkami `VoiceDuck01` i `DuckGain` dla UI 0, UI 50%, głośności komponentu, Muted, mastera i wyłącznika GPS. Kod odtwarzacza nadal bazowy.
- Następna komenda pod slotem heavy to `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter NavVoicePlayer0328Tests`.

- Krok 3. Na kodzie `fc8c85a75` próba .NET z atrapami audio i banku odtworzyła błąd. Przy UI 0 w 150 ms oraz 400 ms po wyciszeniu w trakcie, `VoiceDuck01=1` i `DuckGain=0,5`. Przebieg w `slad-przed.txt`. Pierwszy proces Unity przerwano przy 0 B wolnego na D:, przed zakończeniem pierwszego importu. Slot zwolniono.
- Następna komenda po przeniesieniu tymczasowej pamięci Library na C: to `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter NavVoicePlayer0328Tests` pod slotem heavy.

- Krok 4. Przeniesiono tymczasową pamięć Library na C: i ponowiono próbę. NUnit projektu nie udostępnia `Assert.Multiple` (CS0117). Zastąpiono go zwykłymi asercjami po zapisie wszystkich próbek.
- Następna komenda pod slotem heavy to `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter NavVoicePlayer0328Tests`, następnie VQA High clear i overcast na nadal bazowym odtwarzaczu.

- Krok 5. Bazowy EditMode Win64 na `1e33899e6` (kod odtwarzacza jak w `fc8c85a75`): 9/14 zielonych, 5 oczekiwanych czerwonych, 0 pominiętych. VQA High w obu pogodach przerwał brak prefabrykatu TRAKT (GUID `4cd4c98f4f348194ea87e419fbf570d6`), bez PNG. Logi zapisane.
- Następna komenda po poprawce warunku w `NavVoicePlayer.Step` to `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter NavVoicePlayer0328Tests` pod slotem heavy.

- Krok 6. Cel obwiedni wymaga dodatniej głośności źródła i dodatniego mastera. UI 0, Volume 0 i Muted inicjują zwykłe zwalnianie. Po przywróceniu podczas zapowiedzi działa zwykłe narastanie. Próba kandydata z atrapą audio pokazuje `DuckGain=1` po wyciszeniu i `0,5` przy dodatniej głośności.
- Następne komendy pod slotem heavy to `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter NavVoicePlayer0328Tests` oraz `& $wg -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 7. Powtórzono próbę .NET na `39927be34`. Po 400 ms od wyciszenia w trakcie, `VoiceDuck01` spadło z bazowego 1 do 0, `DuckGain` wzrosło z 0,5 do 1. Przy UI 0 od startu tło ma pełny mnożnik przez całą ciszę. Obejrzano wykres `obwiednia-ui.png`.
- Następne komendy pod slotem heavy to `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter NavVoicePlayer0328Tests` oraz `& $wg -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.

- Krok 8. EditMode Win64 14/14, 0 pominiętych. Cztery bramki budżetowe GIS 77/77 w 96,09 s. Wszystkie cztery próby kadru High przerwał brak prefabrykatu TRAKT. `game/Assets/_Generated/World` nie jest zaimportowany. Odsłuch Win64 i porównanie obrazów pozostają `UNVERIFIED`. Slot zwolniono.
- Następna komenda przy przekazaniu to `git diff --name-only fc8c85a75..HEAD` oraz weryfikacja SHA-256 kopii dowodów.

- Krok 9. Sprawdzono zamkniętą listę zapisu i opublikowano WYNIKI.md z próbkami, wykresem i logami. Kopia dowodów w głównych artefaktach. Odbiór integracji na zaimportowanym TRAKT i trasie pozostaje `UNVERIFIED`.
- Następna komenda lidera to `git show 39927be34`, potem VQA i odsłuch zgodnie z `WYNIKI.md`.
