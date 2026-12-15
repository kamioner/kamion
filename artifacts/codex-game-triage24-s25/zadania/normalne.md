# g24-normalne-s25 · B-618 · Wykryć odwrócone normalne jezdni na łuku po odtworzeniu z danych

Fala 24 · M (WORKING_VALUE). Cel gracza — Wykryć fragment łuku z odwróconą nawierzchnią.
Start od ca6bca8dd. Bez zależności od pozostałych kart fali.
D104 · Przeczytaj docs/adr/0546-kafel-runtime.md. Tylko prototyp, bez migracji S/DK i miast ani domykania wsi, pól i lasów.

## Zakres
Tylko odczyt względem game/Assets/_Project — `World/Runtime/Procedural/ContactStrip.cs`, `World/Runtime/Procedural/RoadJobs.cs`.
Zbuduj zakręt z przechyłką i pasem pobocza. Z Attach pobierz MeshCollider.sharedMesh. Dla trójkątów jezdni oblicz normalną z kolejności indeksów, porównaj jej zwrot z wektorem ku górze z niezależnego profilu łuku. Oddziel trójkąty zdegenerowane. W PlayMode odwołaj się refleksją do publicznego API TileLab.ContactStrip, TileLab (Point, Part, Attach). Brak typu to błąd testu. W finally wywołaj Dispose i usuń obiekty próby.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/PlayMode/Wave24B618Tests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave24B618Tests.cs.meta`

## Odbiór
CSV część, odcinek, trójkąt, iloczyn skalarny i klasyfikacja. Poprawny łuk w obu kierunkach przechodzi. Zamiana dwóch indeksów w kopii pojedynczego trójkąta ma wskazać dokładnie ten trójkąt.

Przed Unity sprawdź PHONE_RUN i poczekaj na zwolnienie blokady. Zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g24-normalne-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g24-normalne-s25`. Dołącz XML. Dla zmian wizualnych wykonaj visual-qa przed i po na High w clear i overcast i obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-618 w docs/owner/BACKLOG-S25.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem. Dane syntetyczne oznacz WORKING_VALUE. Bez zmian ProjectSettings, Packages, asmdef, scen, prefabów, kasowania meta, push i scalania. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g24-normalne-s25/WYNIKI.md.
