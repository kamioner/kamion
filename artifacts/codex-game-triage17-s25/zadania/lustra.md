# g17-lustra-s25 · B-341 · Profile manewrowe

Fala 17 · M (WORKING_VALUE). Cel gracza — Zapamiętać osobne ustawienie lusterek do cofania.
Zależności S22 — brak. Start równoległy. D102 i D103 pozostają bez zmian.

## Zakres
Prześledź MirrorYawOut od HudPreferences do RenderTextureMirror. W panelu pozwól edytować oba profile niezależnie. Przełączaj kąty według faktycznego biegu bez nadpisywania profilu jazdy ani zmiany automatycznego śledzenia naczepy. Przy migracji zachowaj dotychczasowe kąty. Porównaj kąty i kadry w obu trybach przed i po ponownym uruchomieniu.
Poza listą zapisu tylko odczyt. Bez importu świata i zmian ekonomii lub ruchu AI.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/UI/Settings/PcSettingsPanel.cs`
- `game/Assets/_Project/Core/Settings/PcSettingsData.cs`
- `game/Assets/_Project/Input/Display/HudPreferences.cs`
- `game/Assets/_Project/UI/Driving/DrivingHud.Desktop.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave17MirrorProfilesTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave17MirrorProfilesTests.cs.meta`

## Odbiór
Zapisz różne ustawienia dla jazdy i cofania. Sekwencja D–R–D przywraca poprzedni widok. Starszy plik dziedziczy aktualny zestaw w obu trybach. Sprawdź po restarcie.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g17-lustra-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g17-lustra-s25`. Dołącz XML i przypadki graniczne. Na syntetycznym placu DrivingLab wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-341 w docs/owner/BACKLOG-S22.md oraz docs/11_DECYZJE_WLASCICIELA.md. Bez importu świata, zmian ustawień projektu, pakietów, asmdef, wspólnych scen i prefabów oraz kasowania meta. Generuj próby kodem. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g17-lustra-s25/WYNIKI.md. Bez push i scalania.
