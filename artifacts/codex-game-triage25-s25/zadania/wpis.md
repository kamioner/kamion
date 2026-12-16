# g25-wpis-s25 · B-624 · Zachować niedokończony wpis kwoty po zmianie skórki

Fala 25 · M (WORKING_VALUE). Cel gracza — Pozwól dokończyć wpis celu po zmianie wyglądu.
Start od 625905a21. Bez zależności od innych kart fali.
D105 · Przeczytaj docs/adr/0546-ui-skorki.md. Wspólny model i widok, domyślna Dyspozytornia i alternatywny List przewozowy. Użyj SkinCatalog.Select(id, false), przywróć wybór w finally.

## Zakres
Tylko odczyt — `game/Assets/_Project/UI/Skins/Modules/M16/M16Binder.cs`.
Na M16Model.Target wpisz do amount tekst z końcowym przecinkiem, potem w osobnej próbie niepełny ułamek i pusty tekst. Przełącz skórki w obie strony bez zamykania modelu. Po zmianie dopisz grosze i zatwierdź.
Wzoruj się na istniejących testach SkinM w Tests/PlayMode. Sprawdź rzeczywiste odświeżenie widoku.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/PlayMode/Wave25B624Tests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave25B624Tests.cs.meta`

## Odbiór
Porównaj surowy tekst po każdym przebudowaniu i wywołania Save. Bez zapisu przy przełączeniu, dokładnie jeden poprawny zapis PLN po zatwierdzeniu. Sprawdź również powrót do poprzedniej skórki.
Dodaj test regresji. Jeśli wykryjesz defekt poza zakresem zapisu, zachowaj reprodukcję i XML w dowodach, zgłoś liderowi osobną poprawkę. Nie osłabiaj asercji.

Przed Unity poczekaj na zwolnienie PHONE_RUN. Zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g25-wpis-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. Dołącz XML. Dla prób wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG. W finally wykonaj `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g25-wpis-s25`.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-624 w docs/owner/BACKLOG-S25.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, dane syntetyczne oznacz WORKING_VALUE. Bez zmian ProjectSettings, Packages, asmdef, scen, prefabów, Data/raw/derived i generated, kasowania meta, push i scalania. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g25-wpis-s25/WYNIKI.md.
