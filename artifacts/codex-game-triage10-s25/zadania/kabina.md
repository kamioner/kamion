# B-179 · Położenie kierownicy i oka kierowcy

M (WORKING_VALUE) · Integracja · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 8fd142d30.
Wynik offline już istnieje. Zacznij od raportu artifacts/codex-b179-s25/WYNIKI.md i sprawdź stan bieżącego Win64.

## Zakres

Przenieś kontrolę wspólnych kotwic z audytu Blendera na import Unity. Porównaj cztery wspólne kotwice LOD1 i LOD2 względem LOD0 we wspólnym układzie. Użyj tolerancji check_export.py po przeliczeniu jednostek. Skoryguj tylko wykazaną różnicę transformacji importu.

Dodaj regresję PlayMode. Zmiany produkcyjne ogranicz do odtworzonego problemu. Jeśli próba przechodzi, zachowaj test i dowód bez strojenia parametrów.

## Pliki do zapisu

- `game/Assets/_Project/Editor/Setup/TruckAssetBuilder.cs`
- `game/Assets/_Project/Tests/PlayMode/B179IntegrationTests.cs`
- `game/Assets/_Project/Tests/PlayMode/B179IntegrationTests.cs.meta`

## Odbiór

Produkcja przechodzi, kopia z fixture_shifted_anchor.py wykazuje właściwą kotwicę i LOD mimo zgodnego manifestu. Dołącz tabelę odchyleń i widoki DrivingLab cab-driver oraz cab-dash bez przesunięcia względem kierownicy.

Po sprawdzeniu PHONE_RUN zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b179-kabina`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter B179IntegrationTests`. Jeden proces Unity na katalog, na pierwszym planie. Wykonaj visual-qa High clear i overcast przed i po, obejrzyj PNG. Zwolnij slot tą samą komendą z -Release zamiast -Acquire.

Pracuj na własnej gałęzi zgodnie z CLAUDE.md, AGENT-RULES i docs/06. Bez zmian kafli, generatorów, scen, prefabów, ProjectSettings, Packages i asmdef. Po każdym kroku commit WIP i własny STATUS.md z następną komendą. W artifacts/b179-kabina/WYNIKI.md podaj SHA, wersję danych, wynik przed i po, dowody oraz braki jako UNVERIFIED. Bez scalania i push.
