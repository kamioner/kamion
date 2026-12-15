# g24-bariera-s25 · B-612 · Wykryć fałszywego lidera na równoległej jezdni za barierą

Fala 24 · M (WORKING_VALUE). Cel gracza — Nie hamować za autem zza bariery.
Start od ca6bca8dd. Bez zależności od pozostałych kart fali.
D103 · Tylko makieta testowa bez importu świata, pieszych i zaparkowanych aut. Stały krok, sprzątanie w finally. Wynik dotyczy makiety.

## Zakres
Tylko odczyt względem game/Assets/_Project — `Gameplay/Traffic/TrafficBody.cs`, `Gameplay/Traffic/TrafficColumn.cs`.
Na makiecie dwóch równoległych jezdni rozdziel pojazdy przed utworzeniem TrafficColumn. W prywatnym adapterze testu rzutuj pozycje XZ na obie IAxis, sprawdź szerokość pasa i stronę bariery. Odmów przypisania niejednoznacznego. Identyfikatory lokalne mapuj na stałe ID próby.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/PlayMode/Wave24B612Tests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave24B612Tests.cs.meta`

## Odbiór
CSV pozycja, jezdnia, lider i odstęp. Bliższe auto zza bariery nie wypiera dalszego lidera na własnym pasie. Bez własnego lidera droga jest wolna. Wspólna kolumna kontrolna ma odtworzyć fałszywy wybór.

Przed Unity sprawdź PHONE_RUN i poczekaj na zwolnienie blokady. Zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g24-bariera-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g24-bariera-s25`. Dołącz XML. Dla zmian wizualnych wykonaj visual-qa przed i po na High w clear i overcast i obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-612 w docs/owner/BACKLOG-S25.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem. Dane syntetyczne oznacz WORKING_VALUE. Bez zmian ProjectSettings, Packages, asmdef, scen, prefabów, kasowania meta, push i scalania. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g24-bariera-s25/WYNIKI.md.
