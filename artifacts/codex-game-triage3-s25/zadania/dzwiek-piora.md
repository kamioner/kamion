# B-145 · Tarcie pióra w chwili nawrotu

Zadanie `s25-g3-dzwiek-piora` · S (WORKING_VALUE) · baza przeglądu `6da433c56`.
Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-145 w docs/owner/BACKLOG-S21.md wraz z przywołanymi ADR. Sprawdź stan na SHA przydzielonym przez lidera.

## Zakres

Analiza offline istnieje. Zestaw ją z dźwiękiem gry dla aktualnych WAV według ADR 0355. W razie potwierdzonego dryfu popraw synchronizację w kontrolerze bez zmian ruchu piór.

Punkt odniesienia `game/Assets/_Project/Gameplay/TruckAudioController.CabMechanisms.cs`, `tools/audio/wiper_timing.py`.

## Odbiór

Nagraj wolny i szybki cykl, zmianę tempa i parkowanie. Zsynchronizuj ślad WiperDrive z akcentami WAV. Podaj przesunięcia w ms i niepewność pomiaru. Nie może narastać dryf między cyklami ani pozostać tarcie po zatrzymaniu.

## Dozwolony zapis

Znak + oznacza nowy plik. Pozostałe źródła tylko do odczytu.

- `game/Assets/_Project/Gameplay/TruckAudioController.CabMechanisms.cs`
- `tools/audio/wiper_timing.py`
- `+artifacts/s25-g3-dzwiek-piora/WYNIKI.md`

Dowody dodatkowe trzymaj w prywatnym katalogu raportu. Po każdym kroku dopisz STATUS.md w swoim worktree z następną komendą i zrób commit WIP. Bez push, scalania, zmian wspólnych scen, prefabów, ProjectSettings, Packages, asmdef, danych generowanych i kasowania .meta. Nie używaj cudzych marek ani źródeł Google. Bez zadań w tle.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g3-dzwiek-piora`. W finally wykonaj tę samą komendę z -Release zamiast -Acquire. Przy zmianie obrazu wykonaj visual-qa przed i po na High clear i overcast, obejrzyj PNG. Python generatora i pytest tylko przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Zachowaj cztery budżety GIS z polecenia lidera.

W raporcie po polsku podaj SHA, warunki próby, wyniki przed i po, dowody, PASS/FAIL oraz dalszy krok. Brak sprzętu, właściwego buildu lub pomiaru oznacz UNVERIFIED.
