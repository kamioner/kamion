# B-166 · Czytelny dwutakt kierunkowskazu

Zadanie `s25-g3-dwutakt-migacza` · S (WORKING_VALUE) · baza przeglądu `6da433c56`.
Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-166 w docs/owner/BACKLOG-S21.md wraz z przywołanymi ADR. Sprawdź stan na SHA przydzielonym przez lidera.

## Zakres

Zweryfikuj aktualną parę tick i tock z narzędziem A/B. Zbadaj odsłuch w kabinie przy wyłączonym silniku i podczas jazdy. Korektę względnego poziomu ogranicz do pary w kontrolerze.

Punkt odniesienia `game/Assets/_Project/Gameplay/TruckAudioController.cs`, `tools/audio/b166_indicator_ab.py`.

## Odbiór

Zapisz identyfikatory klipów, poziomy w identycznych oknach i WAV z obu warunków. Każda zmiana stanu ma jeden słyszalny akcent, oba są rozróżnialne, szczyty bez obcięcia. Historyczne LU nie są celem strojenia.

## Dozwolony zapis

Znak + oznacza nowy plik. Pozostałe źródła tylko do odczytu.

- `game/Assets/_Project/Gameplay/TruckAudioController.cs`
- `tools/audio/b166_indicator_ab.py`
- `+artifacts/s25-g3-dwutakt-migacza/WYNIKI.md`

Dowody dodatkowe trzymaj w prywatnym katalogu raportu. Po każdym kroku dopisz STATUS.md w swoim worktree z następną komendą i zrób commit WIP. Bez push, scalania, zmian wspólnych scen, prefabów, ProjectSettings, Packages, asmdef, danych generowanych i kasowania .meta. Nie używaj cudzych marek ani źródeł Google. Bez zadań w tle.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g3-dwutakt-migacza`. W finally wykonaj tę samą komendę z -Release zamiast -Acquire. Przy zmianie obrazu wykonaj visual-qa przed i po na High clear i overcast, obejrzyj PNG. Python generatora i pytest tylko przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Zachowaj cztery budżety GIS z polecenia lidera.

W raporcie po polsku podaj SHA, warunki próby, wyniki przed i po, dowody, PASS/FAIL oraz dalszy krok. Brak sprzętu, właściwego buildu lub pomiaru oznacz UNVERIFIED.
