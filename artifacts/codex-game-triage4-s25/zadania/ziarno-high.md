# B-093 · Spokojne gradienty nieba na PC High

S (WORKING_VALUE) · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 1a6bc9c24

## Wdrożenie

Wyizoluj źródło ziarnistości przełącznikami RenderOverrides dla AA i ditheringu. Jeśli szum powstaje w aplikacji profilu, skoryguj wybór etapu ditheringu. PC High nie zakłada FSR. Zachowaj wyjątek telefonu i ścieżkę _Tint.

## Wyłączny zakres zapisu w projekcie

- `game/Assets/_Project/Rendering/Runtime/QualityProfileApplier.cs`
- `game/Assets/_Project/Tests/EditMode/LightPostPolicyTests.cs`

## Odbiór

Pokaż stan QUALITY_STATE i RMS w tym samym wycinku czystego nieba. Po korekcie mniej szumu bez nowych pasów tonalnych. Sprawdź Low i ponowne zastosowanie profilu po zmianie kamery.

## Wykonanie

Najpierw przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i źródła B-093. Sprawdź bieżący SHA i odtwórz problem. Gdy poprawka już istnieje, pokaż regresję i zgłoś liderowi. Bez potwierdzenia nie zmieniaj obrazu ani parametrów na wyczucie. Tylko własny worktree i gałąź, WIP + STATUS.md po każdym kroku, bez push i scalania. Obowiązują [zasady fali](../WYNIKI.md#wykonanie). Raport i dowody w artifacts/game-ziarno-high-s25/WYNIKI.md.
