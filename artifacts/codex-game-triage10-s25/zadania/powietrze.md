# B-248 · Kontrolka po odzysku ciśnienia

M (WORKING_VALUE) · Integracja · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 8fd142d30.
Wynik offline już istnieje. Zacznij od raportu artifacts/codex-b248-s25/WYNIKI.md i sprawdź stan bieżącego Win64.

## Zakres

Odtwórz w DrivingLab obie osie czasu downhill_7pct_air_recovery_* z tests/physics/scenarios. Zsynchronizuj odczyt na desce i HUD z LowPressureWarning, uwzględniając też ParkTrailer.

Dodaj regresję PlayMode. Zmiany produkcyjne ogranicz do odtworzonego problemu. Jeśli próba przechodzi, zachowaj test i dowód bez strojenia parametrów.

## Pliki do zapisu

- `game/Assets/_Project/UI/CabDisplays/CabDisplaySource.cs`
- `game/Assets/_Project/UI/Driving/DrivingHud.Desktop.cs`
- `game/Assets/_Project/Tests/PlayMode/B248IntegrationTests.cs`
- `game/Assets/_Project/Tests/PlayMode/B248IntegrationTests.cs.meta`

## Odbiór

W CSV Win64 porównaj air_front_bar, air_rear_bar, low_air_warning i drogę drugiego zatrzymania z próbą kontrolną. Po pompowaniu ostrzeżenie pojawia się i trwale gaśnie po odbudowie, w kontroli pozostaje wyłączone. Pokaż klatki obu przejść.

Po sprawdzeniu PHONE_RUN zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b248-powietrze`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter B248IntegrationTests`. Jeden proces Unity na katalog, na pierwszym planie. Wykonaj visual-qa High clear i overcast przed i po, obejrzyj PNG. Zwolnij slot tą samą komendą z -Release zamiast -Acquire.

Pracuj na własnej gałęzi zgodnie z CLAUDE.md, AGENT-RULES i docs/06. Bez zmian kafli, generatorów, scen, prefabów, ProjectSettings, Packages i asmdef. Po każdym kroku commit WIP i własny STATUS.md z następną komendą. W artifacts/b248-powietrze/WYNIKI.md podaj SHA, wersję danych, wynik przed i po, dowody oraz braki jako UNVERIFIED. Bez scalania i push.
