# g22-powrot-s25 · B-541 · ScreenHistory

WSTRZYMANE · Szkic fali 22 · M (WORKING_VALUE). Cel gracza — Wrócić z księgi dokładnie do oglądanej oferty.
Zależności S24 — UI-02, 06, 16. Start po potwierdzeniu wszystkich zależności i decyzji przez lidera.
Potwierdź odpowiedniki starego planu UI w D105 i odbierz finanse M05. Sprawdź cofanie po zmianie skórki.

## Zakres
Punkt odniesienia tylko do odczytu w game/Assets/_Project — `UI/Layout/UiFocus.cs`. Dostarcz osobny moduł i próbę. Wpięcie do wspólnego kodu prowadzi lider.
D105. Model widoku oddziel od widoku. Użyj tokenów obu skórek, domyślnej Dyspozytorni i alternatywnej List przewozowy. Bez zmian rejestru.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/UI/Layout/ScreenHistory.cs`
- `game/Assets/_Project/UI/Layout/ScreenHistory.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave22ScreenHistoryTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave22ScreenHistoryTests.cs.meta`

## Odbiór
Unity. Przejdź z wybranej oferty do klienta i księgi. Po zmianie sortowania wróć według ID z zachowaniem przewinięcia. Zniknięcie oferty wybiera listę bez przyjęcia kursu.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g22-powrot-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g22-powrot-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-541 w docs/owner/BACKLOG-S24.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, bez importu świata, zmian ProjectSettings, Packages, asmdef, scen i prefabów. Zachowaj istniejące meta bez zmian. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g22-powrot-s25/WYNIKI.md. Bez push i scalania.
