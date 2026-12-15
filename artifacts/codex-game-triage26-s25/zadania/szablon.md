# g26-szablon-s25 · B-722 · Pokazać powód odrzucenia szablonu nowej skórki

Fala 26 · M (WORKING_VALUE). Cel gracza — Dowiedz się, która kontrolka uniemożliwia użycie skórki.
Start od 24702b62f lub potomka. Bez zależności od innych kart fali.
D105 · Dyspozytornia domyślna, List przewozowy alternatywny. Zachowaj podział ViewModel, widok i skórka oraz dziedziczenie szablonów. Czytaj docs/adr/0546-ui-skorki.md.

## Zakres
Tylko odczyt — `game/Assets/_Project/UI/Skins/SkinCatalog.cs`, `game/Assets/_Project/Tests/PlayMode/SkinSwitchTests.cs`.
W PlayMode zbuduj w pamięci drzewa VisualElement dla tego samego kontraktu. Wywołaj Require dla poprawnego pola, braku, duplikatu i złego typu. Dodaj do raportu testu polski opis przyczyny, ID skórki, widok, pole, oczekiwany typ i zastany stan. Oddziel komunikat katalogu od diagnozy testu.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/PlayMode/Wave26B722Tests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave26B722Tests.cs.meta`

## Odbiór
Pokaż tabelę przyczyn i surowy komunikat. Sprawdź oba rzeczywiste warianty przez Discover oraz dziedziczenie opcjonalnego szablonu na istniejących danych, jeśli dostępne. Nie myl braku opcjonalnego pliku z uszkodzoną kontrolką. Nie zmieniaj preferencji. To diagnostyka, nie nowy ekran.

Poczekaj na zwolnienie PHONE_RUN. Przed Unity zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g26-szablon-s25`. Po udanym zajęciu uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`, dołącz XML. Jeden proces Unity na projekt. W finally zwolnij `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g26-szablon-s25`. Dla zmian wizualnych wykonaj visual-qa przed i po (High, clear i overcast), obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-722 w docs/owner/BACKLOG-S26.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, dane prób oznacz WORKING_VALUE. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen, prefabów, kasowania meta i zapisu do Data. Bez cudzych marek i usług mapowych Google. Tylko pierwszy plan. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g26-szablon-s25/WYNIKI.md. Bez push i scalania.
