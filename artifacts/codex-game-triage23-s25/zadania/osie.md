# g23-osie-s25 · B-617 · Porównać profil wysokości pod każdą osią na scenie i jej odpowiedniku KTL

Fala 23 · M (WORKING_VALUE). Cel gracza — Wskazać oś i miejsce, gdzie zmienia się podparcie zestawu.
Start od bf34e0957. Bez zależności od innych kart fali.
D104 · Prototyp porównawczy. Bez zmiany produkcyjnej ścieżki kafli S/DK i miast ani domykania wsi, pól i lasów.

## Zakres
Tylko odczyt względem game/Assets/_Project — `World/Runtime/Procedural/ContactStrip.cs`, `World/Runtime/Procedural/RoadJobs.cs`.
Według ADR 0546 wygeneruj lokalny odcinek z podjazdem i spadkiem poprzecznym. Zbuduj niezależną referencję MeshCollider z profilu w metrach oraz ContactStrip z rzędnych w cm. W PlayMode użyj refleksji po publicznym API TileLab.ContactStrip, TileLab (Point, Part, Attach, Dispose), bo asmdef testów nie odwołuje się do TileLab. Brak typu to błąd testu. Próbkuj Collider.Raycast pionowo pod lewym i prawym kołem każdej osi ciągnika i naczepy dla tych samych pozycji. Zwolnij obiekty w finally.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Tests/PlayMode/Wave23B617Tests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave23B617Tests.cs.meta`

## Odbiór
Do CSV wpisz kilometraż, oś, stronę, obie wysokości i różnicę w mm. Podaj maksimum i pierwsze przekroczenie tolerancji wynikającej z kwantyzacji i precyzji obliczeń. Identyczny płaski profil ma się zgadzać. Podniesiony wiersz ma zostać wykryty, brak trafienia raportuj osobno. To pomiar pasa kontaktu na makiecie, bez migracji i bez deklaracji wyniku dla regionu.

Przed Unity sprawdź PHONE_RUN i poczekaj na zwolnienie blokady. Zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g23-osie-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g23-osie-s25`. Dołącz XML. Dla zmian wizualnych wykonaj visual-qa przed i po na High w clear i overcast i obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-617 w docs/owner/BACKLOG-S25.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem. Dane syntetyczne oznacz WORKING_VALUE. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen i prefabów, kasowania meta, push i scalania. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g23-osie-s25/WYNIKI.md.
