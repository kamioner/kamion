# g24-wiadukt-s25 · B-613 · Odróżnić kolejkę na wiadukcie od pojazdów pod nim

Fala 24 · M (WORKING_VALUE). Cel gracza — Przejechać pod stojącą kolejką.
Start od ca6bca8dd. Bez zależności od pozostałych kart fali.
D103 · Tylko makieta testowa bez importu świata, pieszych i zaparkowanych aut. Stały krok, sprzątanie w finally. Wynik dotyczy makiety.

## Zakres
Tylko odczyt względem game/Assets/_Project — `Gameplay/Traffic/TrafficBody.cs`, `Gameplay/Traffic/TrafficColumn.cs`.
Ustaw dwie trasy o wspólnym rzucie XZ na odcinku próby i różnych wysokościach. Przed krokiem kolumn w lokalnym adapterze przypisz każdy pojazd według wysokości styku i profilu trasy. Nie przekazuj wysokości do płaskiego IAxis. Oznacz brak dopasowania i remis.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/PlayMode/Wave24B613Tests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave24B613Tests.cs.meta`

## Odbiór
CSV ID, wysokość, poziom, lider, prędkość. Zator na górze nie zmienia przebiegu dolnej kolumny względem pustego wiaduktu. Powtórz po zamianie poziomów i z rzeczywistym liderem na dole. Kontrola ignorująca Y ma wykryć pomyłkę.

Przed Unity sprawdź PHONE_RUN i poczekaj na zwolnienie blokady. Zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g24-wiadukt-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g24-wiadukt-s25`. Dołącz XML. Dla zmian wizualnych wykonaj visual-qa przed i po na High w clear i overcast i obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-613 w docs/owner/BACKLOG-S25.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem. Dane syntetyczne oznacz WORKING_VALUE. Bez zmian ProjectSettings, Packages, asmdef, scen, prefabów, kasowania meta, push i scalania. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g24-wiadukt-s25/WYNIKI.md.
