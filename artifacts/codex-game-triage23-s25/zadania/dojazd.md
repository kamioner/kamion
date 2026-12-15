# g23-dojazd-s25 · B-606 · Porównać koszt pustego dojazdu do dwóch ofert przy tej samej cenie z danych

Fala 23 · S (WORKING_VALUE). Cel gracza — Porównać koszt dojazdu bez ładunku przed przyjęciem jednej z dwóch ofert.
Start od bf34e0957. Bez zależności od innych kart fali.
D102 · PLN, stała cena paliwa z ustawień, odblokowanie po 3 opłaconych dostawach, jedna firma na profil, raport o północy symulacji. Parametry pobieraj z danych.

## Zakres
Tylko odczyt względem game/Assets/_Project — `Gameplay/OfferMargin.cs`, `Gameplay/EmptyMileage.cs`.
Dla obu dystansów użyj jednego odczytu ceny i spalania. Wywołaj OfferMargin.Calculate z zerowym odcinkiem ładownym i zerową zapłatą. Zwróć dwa FuelCostPln, różnicę A minus B i wynik porównania, w tym remis i brak danych.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/EmptyLegComparison.cs`
- `game/Assets/_Project/Gameplay/EmptyLegComparison.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave23B606Tests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave23B606Tests.cs.meta`

## Odbiór
Zamiana ofert odwraca znak różnicy. Sprawdź równy dystans, zerowy dojazd, cenę zero i brak ceny. Nie klasyfikuj niepełnej pary ani nie doliczaj odcinka z ładunkiem.

Przed Unity sprawdź PHONE_RUN i poczekaj na zwolnienie blokady. Zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g23-dojazd-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g23-dojazd-s25`. Dołącz XML. Dla zmian wizualnych wykonaj visual-qa przed i po na High w clear i overcast i obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-606 w docs/owner/BACKLOG-S25.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem. Dane syntetyczne oznacz WORKING_VALUE. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen i prefabów, kasowania meta, push i scalania. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g23-dojazd-s25/WYNIKI.md.
