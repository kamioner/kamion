# g27-filtr-s25 · B-718 · Zachować filtr ofert po powrocie z mapy

Fala 27 · M (WORKING_VALUE). Cel gracza — Wróć z mapy do przefiltrowanych ofert.
Start od da186130a lub potomka. Bez zależności od innych kart fali 26 i 27.
D105 · Dyspozytornia domyślna i List przewozowy alternatywny. Wspólny model, istniejące tokeny, bez zmian rejestru i szablonów. D102 · Jeden profil = jedna firma, klient po trzech opłaconych dostawach. Zachowaj PLN, stałą cenę paliwa z danych i raport o północy symulacji.

## Zakres
Tylko odczyt — `game/Assets/_Project/UI/Skins/DispatchBoard.cs`, `game/Assets/_Project/Gameplay/CustomerOffers.cs`.
Dodaj stan filtra klienta na czas sesji ekranu. Przed otwarciem mapy zachowaj klucz klienta i ID oferty. Po powrocie filtruj aktualne dane, następnie użyj Sync i Select modelu DispatchModel. Nie uruchamiaj Confirm. Wywołaj moduł z testu i opisz sposób integracji dla lidera.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/UI/Wave27OfferFilter.cs`
- `game/Assets/_Project/UI/Wave27OfferFilter.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave27B718Tests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave27B718Tests.cs.meta`

## Odbiór
Po zmianie kolejności ofert wybór zostaje przy ID. Po wygaśnięciu oferty znika tylko zaznaczenie. Pusty wynik pozwala wyczyścić filtr. Drugi profil startuje bez stanu pierwszego.

Poczekaj na zwolnienie PHONE_RUN. Zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g27-filtr-s25`. Po udanym zajęciu wykonaj `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`, dołącz XML. Jeden proces Unity na projekt. Wykonaj visual-qa przed i po (High, clear i overcast), obejrzyj PNG. W finally zwolnij slot `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g27-filtr-s25`.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-718 w docs/owner/BACKLOG-S26.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, parametry prób oznacz WORKING_VALUE. Bez zmian ProjectSettings, Packages, asmdef, wspólnych scen, prefabów, kasowania meta i zapisu do Data. Bez cudzych marek i usług mapowych Google. Tylko pierwszy plan. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g27-filtr-s25/WYNIKI.md. Bez push i scalania.
