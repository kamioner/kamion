# B-184 · Okna biur podczas długiej jazdy

Zadanie `s25-g3-godzina-biur` · M (WORKING_VALUE) · baza przeglądu `6da433c56`.
Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-184 w docs/owner/BACKLOG-S21.md wraz z przywołanymi ADR. Sprawdź stan na SHA przydzielonym przez lidera.

## Zakres

Wydziel podanie godziny sesji do biur według docs/owner/B184-DLUGA-JAZDA.md. Apply obecnie bierze godzinę presetu. Ogranicz zakres do odbiorcy czasu i próby z podanym zegarem. Pełny cykl słońca zostaje poza kartą.

Punkt odniesienia `game/Assets/_Project/Rendering/Runtime/Sky/EnvironmentLighting.cs`, `game/Assets/_Project/Rendering/Runtime/Sky/NightWindows.cs`, `tools/clock-runner/Program.cs`.

## Odbiór

Porównaj z zegarem kabiny przez 17–20, północ i 7–8 przy stałym SwitchOn. Pauza zatrzymuje zmianę, Reapply zachowuje godzinę, stały kadr QA nadal stosuje preset. Uruchom dotnet run --project tools/clock-runner oraz próbę PlayMode. Wskaż osobno brak źródła sesji, jeśli występuje.

## Dozwolony zapis

Znak + oznacza nowy plik. Pozostałe źródła tylko do odczytu.

- `game/Assets/_Project/Rendering/Runtime/Sky/EnvironmentLighting.cs`
- `game/Assets/_Project/Rendering/Runtime/Sky/NightWindows.cs`
- `tools/clock-runner/Program.cs`
- `+game/Assets/_Project/Tests/PlayMode/B184Wave3Tests.cs`
- `+game/Assets/_Project/Tests/PlayMode/B184Wave3Tests.cs.meta`
- `+artifacts/s25-g3-godzina-biur/WYNIKI.md`

Dowody dodatkowe trzymaj w prywatnym katalogu raportu. Po każdym kroku dopisz STATUS.md w swoim worktree z następną komendą i zrób commit WIP. Bez push, scalania, zmian wspólnych scen, prefabów, ProjectSettings, Packages, asmdef, danych generowanych i kasowania .meta. Nie używaj cudzych marek ani źródeł Google. Bez zadań w tle.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g3-godzina-biur`. W finally wykonaj tę samą komendę z -Release zamiast -Acquire. Przy zmianie obrazu wykonaj visual-qa przed i po na High clear i overcast, obejrzyj PNG. Python generatora i pytest tylko przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Zachowaj cztery budżety GIS z polecenia lidera.

W raporcie po polsku podaj SHA, warunki próby, wyniki przed i po, dowody, PASS/FAIL oraz dalszy krok. Brak sprzętu, właściwego buildu lub pomiaru oznacz UNVERIFIED.
