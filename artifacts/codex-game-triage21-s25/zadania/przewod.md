# g21-przewod-s25 · B-535 · ServiceLine

Fala 21 · L (WORKING_VALUE). Cel gracza — Czuć kolejność zadziałania hamulców naczepy.
Zależności — tor F i długości z danych WORKING_VALUE. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkt odniesienia w game/Assets/_Project — `Vehicle/Physics/Components/Pneumatics.cs`. Poza listą zapisu tylko odczyt. Włącz opóźnienie do istniejącej kaskady. Sprawdź, czy obecny model uwzględnia już część zwłoki. Unikaj podwójnego opóźnienia.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Vehicle/Physics/Components/ServiceLine.cs`
- `game/Assets/_Project/Vehicle/Physics/Components/ServiceLine.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave21ServiceLineTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave21ServiceLineTests.cs.meta`
- `game/Assets/_Project/Vehicle/Physics/Components/Pneumatics.cs`

## Odbiór
Zachowaj istniejący model kaskadowy. Podaj skok ciśnienia i zwolnienie. Dla różnych długości przewodu z danych porównaj opóźnienie początku i zaniku momentu względem ciągnika. Brak narastania przed sygnałem. Sprawdź zbieżność po skróceniu kroku.
Dołącz przebiegi sygnału, ciśnienia i momentu osi dla obu kroków. Podaj regułę detekcji początku i końca oraz różnicę wyników po zmianie kroku.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g21-przewod-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g21-przewod-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-535 w docs/owner/BACKLOG-S24.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, bez importu świata, zmian ProjectSettings, Packages, asmdef, scen i prefabów. Zachowaj istniejące meta bez zmian. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g21-przewod-s25/WYNIKI.md. Bez push i scalania.
