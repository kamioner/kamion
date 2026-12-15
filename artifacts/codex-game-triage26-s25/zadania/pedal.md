# g26-pedal-s25 · B-723 · Rozpoznać odwróconą oś pedału przy kalibracji

Fala 26 · M (WORKING_VALUE). Cel gracza — Potwierdź, że zwolniony pedał nie dodaje gazu przy malejącej osi.
Start od 24702b62f lub potomka. Bez zależności od innych kart fali.
Próba PC poza produkcyjną kalibracją i UI.

## Zakres
Tylko odczyt — `game/Assets/_Project/Input/WheelAxis.cs`, `game/Assets/_Project/Tests/EditMode/PcWheelDataTests.cs`.
Przeczytaj docs/adr/0263-kierownica-pedaly-ffb.md. Odtwórz sekwencje zwolnienie, częściowe i pełne wciśnięcie, powrót dla przeciwnych polaryzacji. Użyj AxisCalibrator.Observe, ToPedal i WheelAxisMath.Pedal. Porównaj z AxisCalibration.Pedal. Nie dodawaj sterownika ani obsługi USB.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/EditMode/Wave26B723Tests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave26B723Tests.cs.meta`

## Odbiór
Zapisz surowe i znormalizowane próbki, kierunek oraz błąd względem sekwencji lustrzanej. Sprawdź monotoniczność, krańce 0 i 1 oraz odrzucenie niewystarczającego ruchu przez Covers przed kalibracją. Stała próbka nie dowodzi odwrócenia. Sprzęt bez pomiaru UNVERIFIED.

Poczekaj na zwolnienie PHONE_RUN. Przed Unity zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g26-pedal-s25`. Po udanym zajęciu uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`, dołącz XML. Jeden proces Unity na projekt. W finally zwolnij `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g26-pedal-s25`. Dla zmian wizualnych wykonaj visual-qa przed i po (High, clear i overcast), obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-723 w docs/owner/BACKLOG-S26.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, dane prób oznacz WORKING_VALUE. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen, prefabów, kasowania meta i zapisu do Data. Bez cudzych marek i usług mapowych Google. Tylko pierwszy plan. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g26-pedal-s25/WYNIKI.md. Bez push i scalania.
