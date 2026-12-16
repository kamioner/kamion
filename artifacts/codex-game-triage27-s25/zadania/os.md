# g27-os-s25 · B-724 · Wykryć wspólną oś gazu i hamulca

Fala 27 · M (WORKING_VALUE). Cel gracza — Rozpoznaj dwa pedały na wspólnej osi.
Start od da186130a lub potomka. Bez zależności od innych kart fali 26 i 27.
PC · Syntetyczne wejście bez sprzętu. Wynik sprzętowy UNVERIFIED.

## Zakres
Tylko odczyt — `game/Assets/_Project/Input/WheelAxis.cs`, `game/Assets/_Project/Input/WheelDeviceProfile.cs`.
Porównaj próbki spoczynku, samego gazu i samego hamulca z zachowaniem ID osi. Wymagaj wychyleń przeciwnych względem neutralnego punktu na tej samej osi. Próg szumu podaj jako parametr. Wynik zweryfikuj przez SplitCombined. Wywołaj moduł z testu i opisz sposób integracji dla lidera.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Input/Wave27CombinedAxis.cs`
- `game/Assets/_Project/Input/Wave27CombinedAxis.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave27B724Tests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave27B724Tests.cs.meta`

## Odbiór
Sprawdź obie polaryzacje, niezależne osie, szum i brak ruchu jednego pedału. Przy niepełnym pomiarze zwróć wynik nierozstrzygnięty bez zapisu profilu. W neutralnym położeniu oba wyjścia są zerowe.

Poczekaj na zwolnienie PHONE_RUN. Zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g27-os-s25`. Po udanym zajęciu wykonaj `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`, dołącz XML. Jeden proces Unity na projekt. Dla zmian wizualnych wykonaj visual-qa przed i po (High, clear i overcast), obejrzyj PNG. W finally zwolnij slot `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g27-os-s25`.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-724 w docs/owner/BACKLOG-S26.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, parametry prób oznacz WORKING_VALUE. Bez zmian ProjectSettings, Packages, asmdef, wspólnych scen, prefabów, kasowania meta i zapisu do Data. Bez cudzych marek i usług mapowych Google. Tylko pierwszy plan. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g27-os-s25/WYNIKI.md. Bez push i scalania.
