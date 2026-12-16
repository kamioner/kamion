# g27-fokus-s25 · B-720 · Przywrócić fokus po zamknięciu okna anulowania kursu

Fala 27 · M (WORKING_VALUE). Cel gracza — Po rezygnacji z anulowania wróć klawiaturą do właściwego przycisku.
Start od da186130a lub potomka. Bez zależności od innych kart fali 26 i 27.
D105 · Dyspozytornia domyślna i List przewozowy alternatywny. Wspólny model, istniejące tokeny, bez zmian rejestru i szablonów.

## Zakres
Tylko odczyt — `game/Assets/_Project/UI/Layout/UiFocus.cs`, `game/Assets/_Project/UI/Skins/SkinCatalog.cs`.
Zachowaj element wywołujący i jego stabilny klucz przed otwarciem dialogu. Po zamknięciu przywróć fokus po przebudowie drzewa. Dla UI Toolkit użyj Focus i focusController, UiFocus traktuj jako wzorzec zachowania uGUI. Testuj w panelu podłączonym do dokumentu. Wywołaj moduł z testu i opisz sposób integracji dla lidera.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/UI/Wave27CancelFocus.cs`
- `game/Assets/_Project/UI/Wave27CancelFocus.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave27B720Tests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave27B720Tests.cs.meta`

## Odbiór
Escape i przycisk powrotu oddają fokus wywołującemu. Po potwierdzeniu i usunięciu kursu wybierz pierwszy dostępny element listy lub powrót. Kolejny Enter działa tylko raz. Sprawdź obie skórki.

Poczekaj na zwolnienie PHONE_RUN. Zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g27-fokus-s25`. Po udanym zajęciu wykonaj `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`, dołącz XML. Jeden proces Unity na projekt. Wykonaj visual-qa przed i po (High, clear i overcast), obejrzyj PNG. W finally zwolnij slot `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g27-fokus-s25`.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-720 w docs/owner/BACKLOG-S26.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, parametry prób oznacz WORKING_VALUE. Bez zmian ProjectSettings, Packages, asmdef, wspólnych scen, prefabów, kasowania meta i zapisu do Data. Bez cudzych marek i usług mapowych Google. Tylko pierwszy plan. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g27-fokus-s25/WYNIKI.md. Bez push i scalania.
