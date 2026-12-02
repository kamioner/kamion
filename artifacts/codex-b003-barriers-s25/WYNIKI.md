# B-003 — zapory edge-west

- **Wynik** — B-003 można zamknąć. Gałąź `codex-b003-barriers-s25`, baza `f7f121e81`. Punkt „34 zamiast 36” z backlogu jest wynikiem scalenia dwóch par Mączka × `trunk_link`.
- `WorldEdgeBuilder` bierze wyjazdy z `ReadExits`, rozwiązuje konflikty w `ResolveClosures` i przed budową odrzuca pozostałe nakładki. Dane `WorldBoundary`, kolizje i geometria korzystają z listy wynikowej. `WorldEdgeClosureDuplicateTests` sprawdza surowy i rozwiązany układ na grafie C. [Kod](../../game/Assets/_Project/World/Import/WorldEdgeBuilder.cs#L95) · [Test C#](../../game/Assets/_Project/Tests/EditMode/WorldEdgeClosureDuplicateTests.cs) · [ADR 0169, merge `8c73d2a8f`](../../docs/adr/0169-world-edge-one-closure-source.md)
- **Przed → po według ADR** — 36 → 34 zapory i kolidery w Industrial C, 74 483 → 74 439 trójkątów na kamerze `edge-west` w Low, 32 → 32 wywołania rysowania w estymacji edytora. Wolne końce barier pomostów 2 → 0. [ADR 0169](../../docs/adr/0169-world-edge-one-closure-source.md) · [Testy GIS bez `xfail`](../../tests/gis/test_barrier_ends.py)
- **Bieżąca weryfikacja** — 89/89 pytest przez `wgpy.cmd`, w tym cztery wymagane pliki budżetowe i dwa pliki regresji barier. Audyt odczytał 50 przebiegów barier z wygenerowanego `streetscape_qa.json` dla C. Wykrył 0 wolnych końców na pomostach i 0 nakładających się rzędów prowadnic. [Log](pytest.log) · [Audyt](barrier-audit.json)
- **Obrazy** — obejrzane plansze PNG z oryginalnych renderów High fali 15. U góry stan przed falą, u dołu po fali. W obu pogodach i stanach widać po jednym rzędzie z B-1 na każdej jezdni. Pierwotne pary Low sprzed i po ADR 0169 są opisane w niezależnej recenzji s17. Tych plików nie znaleziono w lokalnym archiwum. [High clear](edge-west-high-clear-fala15.png) · [High overcast](edge-west-high-overcast-fala15.png) · [Recenzja s17](../../docs/reports/visual/REVIEW-2026-11-13-s17-0169.md)
- **Zmienione pliki** — `STATUS.md` i ten raport. PNG, log i JSON są dowodami w katalogu zadania. Lista kafli do redo z B-003 jest pusta. Unity, EditMode C#, nowy render i regeneracja kafli nie były uruchamiane. Stan sceny z aktualnego importu pozostaje `UNVERIFIED`.
- **Dla lidera** — zamknąć B-003. Przy następnym imporcie Industrial C sprawdzić `edge-west` w izolacji w obu pogodach. Komenda poniżej. Szew w playerze odpowiada parze `bialystok-industrial-c` ↔ `bialystok-maczka`.

```powershell
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b003-vqa
try {
    foreach ($weather in 'clear','overcast') {
        pwsh scripts/visual-qa.ps1 -Scene WorldC -Tier High -BuildTarget Win64 -Neighbours none -Cameras edge-west -Lighting $weather -OutputDir "artifacts/codex-b003-barriers-s25/control/$weather"
        if ($LASTEXITCODE) { throw "Visual QA $weather exit $LASTEXITCODE" }
    }
} finally { pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner b003-vqa }
```
