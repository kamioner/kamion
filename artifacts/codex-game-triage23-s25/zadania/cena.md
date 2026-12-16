# g23-cena-s25 · B-602 · Odróżnić brak ceny paliwa w danych od darmowego tankowania

Fala 23 · S (WORKING_VALUE). Cel gracza — Rozpoznać, dlaczego na kwicie nie ma kosztu.
Start od bf34e0957. Bez zależności od innych kart fali.
D102 · PLN, stała cena paliwa z ustawień, odblokowanie po 3 opłaconych dostawach, jedna firma na profil, raport o północy symulacji. Parametry pobieraj z danych.

## Zakres
Tylko odczyt względem game/Assets/_Project — `Gameplay/FuelQuote.cs`, `Gameplay/QuoteArchive.cs`, `UI/Skins/Modules/M06/TruckModel.cs`.
Dodaj klasyfikator wyceny z nullable decimal i wyniku QuoteArchive.Capture. Zachowaj wersję cennika. Osobno oznacz brak ceny, błędną cenę ujemną, brak miejsca, bezpłatną porcję i płatną porcję. Nie zmieniaj autoryzacji zakupu w M06, gdzie PrepareFuel wymaga ceny dodatniej.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/FuelPriceState.cs`
- `game/Assets/_Project/Gameplay/FuelPriceState.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave23B602Tests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave23B602Tests.cs.meta`

## Odbiór
Dla identycznego dodatniego nalania porównaj null, zero i cenę dodatnią. Tylko zero daje dodatnie litry za 0 PLN. Pełny bak nie jest bezpłatnym nalaniem. Pokaż macierz stanów i koszt bez zaokrąglania.

Przed Unity sprawdź PHONE_RUN i poczekaj na zwolnienie blokady. Zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g23-cena-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g23-cena-s25`. Dołącz XML. Dla zmian wizualnych wykonaj visual-qa przed i po na High w clear i overcast i obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-602 w docs/owner/BACKLOG-S25.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem. Dane syntetyczne oznacz WORKING_VALUE. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen i prefabów, kasowania meta, push i scalania. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g23-cena-s25/WYNIKI.md.
