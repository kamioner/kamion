# B-071 · Powtarzalność cofania na rampie

Rezerwa poza otwartym backlogiem. Nowa regresja dla wdrożonej pozycji. Rozmiar S (WORKING_VALUE). Źródło w docs/owner/BACKLOG-S21.md, wiersz B-071. Punkt odniesienia `tools/physics-runner/Tests/HillStartCrossSlopeTests.cs`.

## Zakres

Uruchom reverse_grade6pct_comb na analitycznej rampie dwukrotnie, rozdzielając próby jazdą naprzód. Porównaj stan regulatora tuż po starcie, bieg oraz prędkość w punktach kontrolnych scenariusza.

## Dozwolony zapis

- `tools/physics-runner/Tests/G12ReverseRepeatTests.cs`

## Odbiór

Wynik po jeździe naprzód zgodny ze świeżą instancją według tolerancji runnera. Sprawdź znak kierunku niezależnie od modułu prędkości. Zapisz pierwszy rozbieżny krok.

Uruchom na pierwszym planie.

```powershell
dotnet test tools/physics-runner/Tests/Tests.csproj --filter FullyQualifiedName~G12ReverseRepeatTests
```

Pracuj na własnej gałęzi zgodnie z CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Bez importu świata, zmian ustawień, pakietów i asmdef. Sprawdź istniejące pokrycie przed dodaniem testu. Jeśli scenariusz już jest, wskaż test i wynik zamiast duplikować kod. Po każdym kroku STATUS.md i commit WIP. Wyniki przed i po oraz log w artifacts/codex-g12-cofanie-s25/WYNIKI.md. Nie scalaj i nie pushuj.
