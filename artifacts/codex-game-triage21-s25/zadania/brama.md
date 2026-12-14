# g21-brama-s25 · B-527 · AccessStrip

Fala 21 · M (WORKING_VALUE). Cel gracza — Zaparkować na skraju wsi bez zablokowania wspólnego wjazdu.
Zależności — B-309 i syntetyczny plan wsi. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkt odniesienia w game/Assets/_Project — `Gameplay/TruckBayFit.cs`. Poza listą zapisu tylko odczyt. Po wyniku TruckBayFit sprawdź oba obrysy osobno względem pasa wjazdu. Uwzględnij przecięcie krawędzi bez narożnika wewnątrz.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/AccessStrip.cs`
- `game/Assets/_Project/Gameplay/AccessStrip.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave21AccessStripTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave21AccessStripTests.cs.meta`

## Odbiór
Na placu z cofniętym płotem wyklucz zatokę przecinającą korytarz bramy mimo zgodnego obrysu zestawu. Po przesunięciu korytarza dopuść zatokę. Sprawdź również naczepę pod kątem.
Zapisz wynik dla samego ciągnika i dla zestawu pod kątem. Obrót całego planu zachowuje decyzję. Za krótka zatoka nadal odpada.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g21-brama-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g21-brama-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-527 w docs/owner/BACKLOG-S24.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, bez importu świata, zmian ProjectSettings, Packages, asmdef, scen i prefabów. Zachowaj istniejące meta bez zmian. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g21-brama-s25/WYNIKI.md. Bez push i scalania.
