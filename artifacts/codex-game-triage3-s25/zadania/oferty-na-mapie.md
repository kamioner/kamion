# B-221 · Dlaczego nie ma przewozu na mapie

Zadanie `s25-g3-oferty-na-mapie` · M (WORKING_VALUE) · baza przeglądu `6da433c56`.
Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-221 w docs/owner/BACKLOG-S21.md wraz z przywołanymi ADR. Sprawdź stan na SHA przydzielonym przez lidera.

## Zakres

Relayout po skanie pokazuje tylko cel. Przenieś wynik kwalifikacji do osobnego pola według tabeli B-221. Zachowaj możliwość zmiany zwykłego celu i komunikat przerwanego przewozu.

Punkt odniesienia `game/Assets/_Project/UI/Navigation/FullMapView.cs`, `game/Assets/_Project/UI/Navigation/NavText.cs`, `game/Assets/_Project/UI/Navigation/NavigationService.cs`, `game/Assets/_Project/UI/Navigation/NavTrip.cs`, `game/Assets/_Project/Gameplay/NavStreamFollower.cs`.

## Odbiór

PlayMode na syntetycznym katalogu. Zapisz tekst dla wszystkich ośmiu stanów, także po zmianie warunków. Dwie oferty na różnych placach nie mogą łącznie spełnić warunków. Pierwszy poprawny wynik widać przed końcem skanu. Nie zatwierdzaj rzeczywistych placów.

## Dozwolony zapis

Znak + oznacza nowy plik. Pozostałe źródła tylko do odczytu.

- `game/Assets/_Project/UI/Navigation/FullMapView.cs`
- `game/Assets/_Project/UI/Navigation/NavText.cs`
- `game/Assets/_Project/UI/Navigation/NavigationService.cs`
- `game/Assets/_Project/UI/Navigation/NavTrip.cs`
- `game/Assets/_Project/Gameplay/NavStreamFollower.cs`
- `+game/Assets/_Project/Tests/PlayMode/B221Wave3Tests.cs`
- `+game/Assets/_Project/Tests/PlayMode/B221Wave3Tests.cs.meta`
- `+artifacts/s25-g3-oferty-na-mapie/WYNIKI.md`

Dowody dodatkowe trzymaj w prywatnym katalogu raportu. Po każdym kroku dopisz STATUS.md w swoim worktree z następną komendą i zrób commit WIP. Bez push, scalania, zmian wspólnych scen, prefabów, ProjectSettings, Packages, asmdef, danych generowanych i kasowania .meta. Nie używaj cudzych marek ani źródeł Google. Bez zadań w tle.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g3-oferty-na-mapie`. W finally wykonaj tę samą komendę z -Release zamiast -Acquire. Przy zmianie obrazu wykonaj visual-qa przed i po na High clear i overcast, obejrzyj PNG. Python generatora i pytest tylko przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Zachowaj cztery budżety GIS z polecenia lidera.

W raporcie po polsku podaj SHA, warunki próby, wyniki przed i po, dowody, PASS/FAIL oraz dalszy krok. Brak sprzętu, właściwego buildu lub pomiaru oznacz UNVERIFIED.
