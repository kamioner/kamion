# g24-zatoka-s25 · B-614 · Zwolnić miejsce w kolejce po wycofaniu rezerwacji przez środkowy pojazd

Fala 24 · M (WORKING_VALUE). Cel gracza — Zwolnić zatokę po rezygnacji.
Start od ca6bca8dd. Bez zależności od pozostałych kart fali.
D103 · Tylko makieta testowa bez importu świata, pieszych i zaparkowanych aut. Stały krok, sprzątanie w finally. Wynik dotyczy makiety.

## Zakres
Tylko odczyt względem game/Assets/_Project — `Gameplay/Traffic/BayQueue.cs`, `Gameplay/Traffic/FollowingController.cs`.
W kolumnie trzech pasujących pojazdów daj środkowemu wyłączną pierwszą prośbę. Gdy pozostali czekają, wycofaj WantsExit i wywołaj Release właściciela. W następnym ticku ponów Resolve dla oczekujących w obu kolejnościach. BayQueue przechowuje tylko Occupant, listę chętnych odtwarza test.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/PlayMode/Wave24B614Tests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave24B614Tests.cs.meta`

## Odbiór
Ślad tick, żądania, wynik Release i Occupant. Obcy agent nie zwalnia miejsca, wycofany nie wraca, wygrywa najmniejsze uprawnione ID. Spóźnione drugie Release nie usuwa następcy.

Przed Unity sprawdź PHONE_RUN i poczekaj na zwolnienie blokady. Zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g24-zatoka-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g24-zatoka-s25`. Dołącz XML. Dla zmian wizualnych wykonaj visual-qa przed i po na High w clear i overcast i obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-614 w docs/owner/BACKLOG-S25.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem. Dane syntetyczne oznacz WORKING_VALUE. Bez zmian ProjectSettings, Packages, asmdef, scen, prefabów, kasowania meta, push i scalania. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g24-zatoka-s25/WYNIKI.md.
