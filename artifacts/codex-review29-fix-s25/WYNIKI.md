# Wyniki codex-review29-fix-s25

Gałąź `codex-review29-fix-s25`. Ostatni commit kodu `0e2372a26`. Gotowe do przeglądu lidera.

| Punkt | Przed | Po |
|---|---|---|
| P1 | Po zmianie skrótu playera z `f0c320e34483` na `69af4f01aebe` postbuild przypisywał obu buildom tę samą migawkę. | Build usuwa poprzednią migawkę przed zapisem playera. Bieżąca migawka otrzymuje SHA-256 manifestu `Kamion_Data` po zapisaniu zasobów z raportu. Postbuild pomija starą migawkę, a `--release --dry-run` zwraca 3. Starsza migawka bez znacznika wymaga nowego buildu do wydania. |
| P2, wznowienie #11 | Podmienione `level0` przy tym samym EXE i `build-id.json` nadal dawało `PASS`. | Measure i Summary odrzucają katalog po przeliczeniu manifestu. Oryginalny player nadal pozwala wykorzystać zapisany `PASS`. |
| P3 | Eksporter akceptował wszystkie 5 pierwotnych przypadków ucięcia, w tym oba sześciobajtowe nagłówki. | Odrzuca 6/6 przypadków ucięcia oraz nadmiarowe bajty. Zachowuje identyczne bajty poprawnych grafów v1 i v2. Czytnik sprawdził 54/54 rzeczywistych grafów v2 w worktree. |

- **Testy.** Przed zmianami 7 niepowodzeń i 2 sukcesy w celowanych reprodukcjach. Po zmianach 134/134 w 60,88 s, w tym 72/72 `tests/dist` i 62/62 w czterech bramkach GIS. Manifesty C# i Python dały ten sam pełny SHA-256 na próbce trzech uwzględnionych plików.
- **Zmienione pliki.** `BuildCommands.cs`, `postbuild-windows.py`, `package-windows.py`, `pc-metrics-run.ps1`, `artifacts/build11-s25/measure.ps1`, `export-odbl-derivative.py`, `build_route_graph.py`, trzy pliki testów w `tests/dist`, dokumentacja dystrybucji, ADR 0276 i `STATUS.md`.
- **Dowody.** `regresje-przed.txt`, `testy-koncowe.txt`, `hash-parity.txt` i `krtg-worktree.txt` obok raportu w lokalnym i nadrzędnym katalogu dowodów.
- **Zakres weryfikacji.** Zgodnie z poleceniem nie uruchamiano Unity, buildu, visual QA High clear/overcast ani regeneracji. Kompilacja w Unity, rzeczywisty BuildReport i PNG pozostają `UNVERIFIED`. P2 reimportu i KNAV fali są po stronie `codex-wave18-prep-s25`.
- **Następny krok lidera.** `git log --oneline 39e8136e4^..codex-review29-fix-s25`. Przy odbiorze P1 wykonać dwa buildy batchmode do tego samego wyjścia i sprawdzić, że drugi raport z brakującym wymaganym zasobem nie daje związanej migawki, a raport z mniejszą liczbą par zostawia tylko bieżące pliki.
