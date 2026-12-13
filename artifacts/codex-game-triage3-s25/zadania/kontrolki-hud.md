# B-230 · Widoczność ostrzeżeń przy migaczu

Zadanie `s25-g3-kontrolki-hud` · S (WORKING_VALUE) · baza przeglądu `6da433c56`.
Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-230 w docs/owner/BACKLOG-S21.md wraz z przywołanymi ADR. Sprawdź stan na SHA przydzielonym przez lidera.

## Zakres

Układ sprawdzono offline. Odtwórz docs/reports/B-230-HUD.md w Win64. Popraw rozmieszczenie tylko przy potwierdzonym zasłanianiu.

Punkt odniesienia `game/Assets/_Project/UI/Driving/DrivingHud.Desktop.cs`, `game/Assets/_Project/Input/Display/DesktopHudLayout.cs`, `tools/hud-runner/Tests/DesktopTelltalesB230Tests.cs`.

## Odbiór

1280×720 i 640×360 przy obu skrajach skali HUD. Pokaż obie fazy migacza przy postojowym i niskim ciśnieniu. Oba ostrzeżenia pozostają czytelne bez obcięcia. Po odzyskaniu ciśnienia pozostaje postojowy. Dołącz kadry i wynik dotnet test tools/hud-runner/Tests.

## Dozwolony zapis

Znak + oznacza nowy plik. Pozostałe źródła tylko do odczytu.

- `game/Assets/_Project/UI/Driving/DrivingHud.Desktop.cs`
- `game/Assets/_Project/Input/Display/DesktopHudLayout.cs`
- `tools/hud-runner/Tests/DesktopTelltalesB230Tests.cs`
- `+artifacts/s25-g3-kontrolki-hud/WYNIKI.md`

Dowody dodatkowe trzymaj w prywatnym katalogu raportu. Po każdym kroku dopisz STATUS.md w swoim worktree z następną komendą i zrób commit WIP. Bez push, scalania, zmian wspólnych scen, prefabów, ProjectSettings, Packages, asmdef, danych generowanych i kasowania .meta. Nie używaj cudzych marek ani źródeł Google. Bez zadań w tle.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g3-kontrolki-hud`. W finally wykonaj tę samą komendę z -Release zamiast -Acquire. Przy zmianie obrazu wykonaj visual-qa przed i po na High clear i overcast, obejrzyj PNG. Python generatora i pytest tylko przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Zachowaj cztery budżety GIS z polecenia lidera.

W raporcie po polsku podaj SHA, warunki próby, wyniki przed i po, dowody, PASS/FAIL oraz dalszy krok. Brak sprzętu, właściwego buildu lub pomiaru oznacz UNVERIFIED.
