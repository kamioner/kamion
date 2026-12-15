# g22-zasieg-s25 · B-543 · FuelReachHint

WSTRZYMANE · Szkic fali 22 · M (WORKING_VALUE). Cel gracza — Porównać na HUD paliwo potrzebne do bezpiecznego postoju.
Zależności S24 — B-511, UI-08–09. Start po potwierdzeniu wszystkich zależności i decyzji przez lidera.
Brak M08 i M09 oraz akceptacji treści HUD. Sprawdź spóźnioną odpowiedź dla starej trasy.

## Zakres
Punkt odniesienia tylko do odczytu w game/Assets/_Project — `UI/Driving/DrivingHud.cs`. Dostarcz osobny moduł i próbę. Wpięcie do wspólnego kodu prowadzi lider.
D105. Model widoku oddziel od widoku. Użyj tokenów obu skórek, domyślnej Dyspozytorni i alternatywnej List przewozowy. Bez zmian rejestru.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/UI/Driving/FuelReachHint.cs`
- `game/Assets/_Project/UI/Driving/FuelReachHint.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/Wave22FuelReachHintTests.cs`
- `game/Assets/_Project/Tests/PlayMode/Wave22FuelReachHintTests.cs.meta`

## Odbiór
Unity. Po minięciu ostatniej dostępnej zatoki przelicz zasięg do kolejnej. Zmiana trasy odrzuca starą prognozę. Nieznane koszty dają tekst o braku danych zamiast alarmu. Sprawdź z fotela nocą.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g22-zasieg-s25`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g22-zasieg-s25`. Dołącz XML. Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-543 w docs/owner/BACKLOG-S24.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, bez importu świata, zmian ProjectSettings, Packages, asmdef, scen i prefabów. Zachowaj istniejące meta bez zmian. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g22-zasieg-s25/WYNIKI.md. Bez push i scalania.
