# g25-waluta-s25 · B-627 · Sprawdzić, czy kwota i symbol PLN pozostają razem przy dużym tekście

Fala 25 · M (WORKING_VALUE). Cel gracza — Utrzymaj PLN przy kwocie na kwicie.
Start od 625905a21. Bez zależności od innych kart fali.
D105 · Przeczytaj docs/adr/0546-ui-skorki.md. Wspólny model i widok, domyślna Dyspozytornia i alternatywny List przewozowy. Użyj SkinCatalog.Select(id, false), przywróć wybór w finally.

## Zakres
Tylko odczyt — `game/Assets/_Project/UI/Skins/Modules/M12/M12Binder.cs`.
Wyświetl kwit M12 z ujemnym wynikiem i długą kwotą grupowaną po polsku. Zmieniaj szerokość panelu i rozmiar fontu w próbie. Po ustaleniu layoutu porównaj pozycje ostatniej cyfry i PLN na wyrenderowanym tekście.
Wzoruj się na istniejących testach SkinM w Tests/PlayMode. Sprawdź rzeczywiste odświeżenie widoku.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/PlayMode/Wave25B627Tests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave25B627Tests.cs.meta`

## Odbiór
Tabela skórka, szerokość, font, podział wiersza, przycięcie. Dołącz wycinki PNG i kontrolę z wymuszonym złamaniem. Sama obecność PLN w stringu nie wystarcza.
Dodaj test regresji. Jeśli wykryjesz defekt poza zakresem zapisu, zachowaj reprodukcję i XML w dowodach, zgłoś liderowi osobną poprawkę. Nie osłabiaj asercji.

Przed Unity poczekaj na zwolnienie PHONE_RUN. Zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g25-waluta-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. Dołącz XML. Dla prób wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG. W finally wykonaj `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g25-waluta-s25`.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-627 w docs/owner/BACKLOG-S25.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, dane syntetyczne oznacz WORKING_VALUE. Bez zmian ProjectSettings, Packages, asmdef, scen, prefabów, Data/raw/derived i generated, kasowania meta, push i scalania. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g25-waluta-s25/WYNIKI.md.
