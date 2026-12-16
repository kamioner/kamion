# g24-akcja-s25 · B-629 · Wykryć podwójne wykonanie akcji po wielokrotnej zmianie skórki

Fala 24 · M (WORKING_VALUE). Cel gracza — Zapłacić za paliwo tylko raz.
Start od ca6bca8dd. Bez zależności od pozostałych kart fali.
D105 · Przeczytaj docs/adr/0546-ui-skorki.md. Dyspozytornia domyślna, List przewozowy alternatywny. Wspólny ViewModel i widok, zasoby z rejestru.

## Zakres
Tylko odczyt względem game/Assets/_Project — `UI/Skins/SkinCatalog.cs`, `UI/Skins/Modules/M06/TruckPanel.cs`, `UI/Skins/Modules/M06/TruckModel.cs`, `Tests/PlayMode/SkinM06.cs`.
Wzoruj się na SkinM06. Podepnij jeden TruckPanel z TruckPage.Fuel i jeden TruckModel. Po PrepareFuel przełączaj dysp i list przez Select(id, false) w kilku cyklach. Po odświeżeniu panelu aktywuj aktualny przycisk zakupu jednym zdarzeniem UI. Powtórz osobno dla myszy i klawiatury. Zachowaj poprzedni przycisk do próby po odpięciu.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/PlayMode/Wave24B629Tests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave24B629Tests.cs.meta`

## Odbiór
Zapisz serię skórek, wejście, liczbę wywołań Purchase, litry i PLN. Przełączenia i stary element nie zlecają zakupu. Jedna aktywacja daje jeden koszt zgodny z wyceną. Porównaj z przebiegiem bez zmiany wyglądu. Przywróć wybór, odłącz panel i zwolnij zasoby w finally.

Przed Unity sprawdź PHONE_RUN i poczekaj na zwolnienie blokady. Zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g24-akcja-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g24-akcja-s25`. Dołącz XML. Dla zmian wizualnych wykonaj visual-qa przed i po na High w clear i overcast i obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-629 w docs/owner/BACKLOG-S25.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem. Dane syntetyczne oznacz WORKING_VALUE. Bez zmian ProjectSettings, Packages, asmdef, scen, prefabów, kasowania meta, push i scalania. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g24-akcja-s25/WYNIKI.md.
