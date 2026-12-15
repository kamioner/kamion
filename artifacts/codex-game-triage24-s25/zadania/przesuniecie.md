# g24-przesuniecie-s25 · B-611 · Zachować odstęp po zmianie początku układu współrzędnych w trakcie ruszania

Fala 24 · M (WORKING_VALUE). Cel gracza — Ruszyć bez nagłej zmiany odstępu.
Start od ca6bca8dd. Bez zależności od pozostałych kart fali.
D103 · Tylko makieta testowa bez importu świata, pieszych i zaparkowanych aut. Stały krok, sprzątanie w finally. Wynik dotyczy makiety.

## Zakres
Tylko odczyt względem game/Assets/_Project — `Gameplay/Traffic/TrafficColumn.cs`, `Gameplay/Traffic/TrafficBody.cs`.
Powtórz ten sam zator w lokalnej scenie fizyki. W drugim przebiegu między krokami po ruszeniu czoła przesuń jednocześnie początki IAxis i pozycje wszystkich Rigidbody o ten sam wektor XZ. Zachowaj prędkości i istniejący kontroler. Synchronizuj fizykę przed próbką.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/PlayMode/Wave24B611Tests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave24B611Tests.cs.meta`

## Odbiór
CSV według ticku i ID z LeaderId, Gap, Station i prędkością przed przesunięciem i po nim. Porównaj z kontrolą bez przesunięcia, osobno oznacz wolną drogę. Uzasadnij tolerancję precyzją float. Przesunięcie tylko jednego auta ma ujawnić błąd.

Przed Unity sprawdź PHONE_RUN i poczekaj na zwolnienie blokady. Zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g24-przesuniecie-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g24-przesuniecie-s25`. Dołącz XML. Dla zmian wizualnych wykonaj visual-qa przed i po na High w clear i overcast i obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-611 w docs/owner/BACKLOG-S25.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem. Dane syntetyczne oznacz WORKING_VALUE. Bez zmian ProjectSettings, Packages, asmdef, scen, prefabów, kasowania meta, push i scalania. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g24-przesuniecie-s25/WYNIKI.md.
