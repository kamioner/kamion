# g27-podglad-s25 · B-719 · Odróżnić trasę aktywną od podglądu oferty w obu skórkach

Fala 27 · M (WORKING_VALUE). Cel gracza — Rozróżnij aktywny kurs i oglądaną ofertę.
Start od da186130a lub potomka. Bez zależności od innych kart fali 26 i 27.
D105 · Dyspozytornia domyślna i List przewozowy alternatywny. Wspólny model, istniejące tokeny, bez zmian rejestru i szablonów.

## Zakres
Tylko odczyt — `game/Assets/_Project/UI/Skins/DispatchBoard.cs`, `game/Assets/_Project/UI/Skins/SkinCatalog.cs`.
Dodaj prezentację dwóch ról trasy przez jawne etykiety tekstowe i tokeny skórki. W próbie podepnij ją do kopii widoku obu skórek, podając osobno ID trasy aktywnej oraz Selected. Udokumentuj punkt podłączenia w widoku. Wywołaj moduł z testu i opisz sposób integracji dla lidera.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/UI/Wave27RouteRoles.cs`
- `game/Assets/_Project/UI/Wave27RouteRoles.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave27B719Tests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave27B719Tests.cs.meta`

## Odbiór
Dla aktywnej A i podglądu B widać oba opisy bez polegania na kolorze. Zamknięcie podglądu zachowuje A. Sprawdź ten sam ID, brak kursu i zmianę skórki. Brak wywołań akceptacji.

Poczekaj na zwolnienie PHONE_RUN. Zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g27-podglad-s25`. Po udanym zajęciu wykonaj `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`, dołącz XML. Jeden proces Unity na projekt. Wykonaj visual-qa przed i po (High, clear i overcast), obejrzyj PNG. W finally zwolnij slot `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g27-podglad-s25`.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-719 w docs/owner/BACKLOG-S26.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, parametry prób oznacz WORKING_VALUE. Bez zmian ProjectSettings, Packages, asmdef, wspólnych scen, prefabów, kasowania meta i zapisu do Data. Bez cudzych marek i usług mapowych Google. Tylko pierwszy plan. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g27-podglad-s25/WYNIKI.md. Bez push i scalania.
