# B-102 · Czy GPS pozwala usłyszeć kolejny skręt

Zadanie `s25-g3-glos-przed-skretem` · S (WORKING_VALUE) · baza przeglądu `6da433c56`.
Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-102 w docs/owner/BACKLOG-S21.md wraz z przywołanymi ADR. Sprawdź stan na SHA przydzielonym przez lidera.

## Zakres

Z B-102 wybierz wyłącznie gęstość komunikatów. Zarejestruj zapowiedzi w kabinie dla pojedynczego manewru, dwóch bliskich skrętów i ponownego planowania. Nie wracaj do wyciszania z B-232.

Punkt odniesienia `game/Assets/_Project/Core/Navigation/NavVoice.cs`, `game/Assets/_Project/Core/Navigation/NavVoicePlayer.cs`.

## Odbiór

Win64 z aktywnym głosem. Zestaw czas, klucz, manewr i faktycznie słyszalny tekst. Nie może zabrzmieć stary kierunek po zmianie trasy ani spóźniona zapowiedź po minięciu skrętu. Oceń powtórki odsłuchem i dołącz WAV.

## Dozwolony zapis

Wyłącznie odbiór. Przy FAIL dołącz kroki reprodukcji i wskaż miejsce poprawki. Znak + oznacza nowy plik. Pozostałe źródła tylko do odczytu.

- `+artifacts/s25-g3-glos-przed-skretem/WYNIKI.md`

Dowody dodatkowe trzymaj w prywatnym katalogu raportu. Po każdym kroku dopisz STATUS.md w swoim worktree z następną komendą i zrób commit WIP. Bez push, scalania, zmian wspólnych scen, prefabów, ProjectSettings, Packages, asmdef, danych generowanych i kasowania .meta. Nie używaj cudzych marek ani źródeł Google. Bez zadań w tle.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g3-glos-przed-skretem`. W finally wykonaj tę samą komendę z -Release zamiast -Acquire. Przy zmianie obrazu wykonaj visual-qa przed i po na High clear i overcast, obejrzyj PNG. Python generatora i pytest tylko przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Zachowaj cztery budżety GIS z polecenia lidera.

W raporcie po polsku podaj SHA, warunki próby, wyniki przed i po, dowody, PASS/FAIL oraz dalszy krok. Brak sprzętu, właściwego buildu lub pomiaru oznacz UNVERIFIED.
