# g24-kolejnosc-s25 · B-623 · Wskazać pierwszą różnicę geometrii po zmianie kolejności wykonywania zadań

Fala 24 · M (WORKING_VALUE). Cel gracza — Zlokalizować zmianę drogi przy innej kolejności ukończenia prac.
Start od ca6bca8dd. Bez zależności od pozostałych kart fali.
D104 · Przeczytaj docs/adr/0546-kafel-runtime.md. Tylko prototyp, bez migracji S/DK i miast ani domykania wsi, pól i lasów.

## Zakres
Tylko odczyt względem game/Assets/_Project — `World/Runtime/Procedural/ContactStrip.cs`.
Przekaż te same Part o unikatowych parach Id i Index w kolejności bazowej, odwrotnej i permutowanej ze stałym ziarnem. Uwzględnij kilka części tego samego Id. Porównaj BufferHash oraz rzeczywiste bufory sharedMesh po Attach. Zachowaj mapę zakresów po sortowaniu Id, Index. W PlayMode odwołaj się refleksją do publicznego API TileLab.ContactStrip, TileLab (Point, Part, Attach). Brak typu to błąd testu. W finally wywołaj Dispose i usuń obiekty próby.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/PlayMode/Wave24B623Tests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave24B623Tests.cs.meta`

## Odbiór
Raport kolejność, ziarno, skróty, pierwszy różny bufor, indeks, część i obie wartości. Permutacje muszą być zgodne. Zmiana jednej rzędnej w kopii ma wskazać właściwy wierzchołek. Mierz kolejność dostarczenia wyników, bez wniosków o wydajności planisty.

Przed Unity sprawdź PHONE_RUN i poczekaj na zwolnienie blokady. Zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g24-kolejnosc-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g24-kolejnosc-s25`. Dołącz XML. Dla zmian wizualnych wykonaj visual-qa przed i po na High w clear i overcast i obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-623 w docs/owner/BACKLOG-S25.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem. Dane syntetyczne oznacz WORKING_VALUE. Bez zmian ProjectSettings, Packages, asmdef, scen, prefabów, kasowania meta, push i scalania. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g24-kolejnosc-s25/WYNIKI.md.
