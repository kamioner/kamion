# B-100 · Koszt części krawędzi w obie strony

Proponowany test pozostałego zakresu. Pełny odbiór pozostaje osobny. Rozmiar S (WORKING_VALUE). Źródło w docs/owner/BACKLOG-S21.md, wiersz B-100. Punkt odniesienia `tools/nav-runner/Tests/NavRoutingTests.cs`.

## Zakres

Zbuduj graf w pamięci z różnymi długościami metrycznymi i geometrycznymi oraz objazdem. Umieść start i cel wewnątrz krawędzi. Odwróć kierunek i dodaj przypadek z oboma punktami na jednym odcinku.

## Dozwolony zapis

- `tools/nav-runner/Tests/G12PartialCostTests.cs`

## Odbiór

Koszt zgadza się z ręczną sumą proporcji length_m przy stałej prędkości. Dobierz przykład, gdzie podstawienie GeomLength zmienia wybór trasy i pokaż oba wyniki. Bez KRTG regionu.

Uruchom na pierwszym planie.

```powershell
dotnet test tools/nav-runner/Tests/Tests.csproj --filter FullyQualifiedName~G12PartialCostTests
```

Pracuj na własnej gałęzi zgodnie z CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Bez importu świata, zmian ustawień, pakietów i asmdef. Sprawdź istniejące pokrycie przed dodaniem testu. Jeśli scenariusz już jest, wskaż test i wynik zamiast duplikować kod. Po każdym kroku STATUS.md i commit WIP. Wyniki przed i po oraz log w artifacts/codex-g12-trasa-s25/WYNIKI.md. Nie scalaj i nie pushuj.
