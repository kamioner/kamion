# g24-przeswit-s25 · B-619 · Sprawdzić prześwit pod wiaduktem po kwantyzacji wysokości

Fala 24 · M (WORKING_VALUE). Cel gracza — Sprawdzić zapas wysokości pod wiaduktem.
Start od ca6bca8dd. Bez zależności od pozostałych kart fali.
D104 · Przeczytaj docs/adr/0546-kafel-runtime.md. Tylko prototyp, bez migracji S/DK i miast ani domykania wsi, pól i lasów.

## Zakres
Tylko odczyt względem game/Assets/_Project — `World/Runtime/Procedural/ContactStrip.cs`.
Z profilu w metrach zbuduj niezależną referencję jezdni i spodu przęsła. Odtwórz jezdnię z Point w cm i spód z osobno zaokrąglonych wysokości w lokalnym BoxCollider. Próbkuj pionowo na osi i brzegach obrysu zestawu w tych samych współrzędnych. Wysokość pojazdu podaj jako parametr. W PlayMode odwołaj się refleksją do publicznego API TileLab.ContactStrip, TileLab (Point, Part, Attach). Brak typu to błąd testu. W finally wywołaj Dispose i usuń obiekty próby.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/PlayMode/Wave24B619Tests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave24B619Tests.cs.meta`

## Odbiór
CSV pozycja, oba prześwity, różnica w mm i zapas nad pojazdem. Podaj minimum i pierwszą zmianę znaku zapasu. Sprawdź wartości po obu stronach progu zaokrąglenia, uwzględnij błędy obu powierzchni. Brak trafienia to osobny wynik.

Przed Unity sprawdź PHONE_RUN i poczekaj na zwolnienie blokady. Zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g24-przeswit-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g24-przeswit-s25`. Dołącz XML. Dla zmian wizualnych wykonaj visual-qa przed i po na High w clear i overcast i obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-619 w docs/owner/BACKLOG-S25.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem. Dane syntetyczne oznacz WORKING_VALUE. Bez zmian ProjectSettings, Packages, asmdef, scen, prefabów, kasowania meta, push i scalania. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g24-przeswit-s25/WYNIKI.md.
