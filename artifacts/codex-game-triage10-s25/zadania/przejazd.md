# B-251 · Pomiar płynności rzeczywistej jazdy

M (WORKING_VALUE) · Pomiar PC · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 8fd142d30.
Wynik offline już istnieje. Zacznij od raportu artifacts/codex-b251-s25/WYNIKI.md i sprawdź stan bieżącego Win64.

## Zakres

Zarejestruj Win64 od Boot przez start na trasie i szew scen. Sprawdź, czy indeks w frames.csv odpowiada faktycznej scenie jazdy podczas doczytywania. Popraw źródło indeksu tylko przy potwierdzonym błędzie zapisu.

Dodaj regresję PlayMode. Zmiany produkcyjne ogranicz do odtworzonego problemu. Jeśli próba przechodzi, zachowaj test i dowód bez strojenia parametrów.

## Pliki do zapisu

- `game/Assets/_Project/Telemetry/PcFrameMetricsRecorder.cs`
- `game/Assets/_Project/Tests/PlayMode/B251IntegrationTests.cs`
- `game/Assets/_Project/Tests/PlayMode/B251IntegrationTests.cs.meta`

## Odbiór

Zestaw znaczniki przejazdu z CSV i wynikiem tools/pcperf/pc_metrics.py. Próba zdominowana przez Boot pozostaje nieważna, poprawny przejazd z deklarowanym przejściem jest rozpoznany. Nie luzuj progów parsera.

Po sprawdzeniu PHONE_RUN zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b251-przejazd`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter B251IntegrationTests`. Jeden proces Unity na katalog, na pierwszym planie. Wykonaj visual-qa High clear i overcast przed i po, obejrzyj PNG. Zwolnij slot tą samą komendą z -Release zamiast -Acquire.

Pracuj na własnej gałęzi zgodnie z CLAUDE.md, AGENT-RULES i docs/06. Bez zmian kafli, generatorów, scen, prefabów, ProjectSettings, Packages i asmdef. Po każdym kroku commit WIP i własny STATUS.md z następną komendą. W artifacts/b251-przejazd/WYNIKI.md podaj SHA, wersję danych, wynik przed i po, dowody oraz braki jako UNVERIFIED. Bez scalania i push.
