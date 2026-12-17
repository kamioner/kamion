# B-1510 • codex-g39-b1510-s25

Baza febbc8e81 bez BACKLOG-S34. Zakres według karty w zleceniu.
Z katalogu worktree uruchom `dotnet run --project artifacts/codex-g39-b1510-s25/proba`.
SDK 10.0.404 kopiuje TruckBayFit.cs i BayRouteCoverage.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity.

Dane WORKING_VALUE w metrach, zestaw 10 × 2, łączny zapas 1 na każdej osi.
W przed.log zapisano wejście i odpowiedzi Fits zagregowane dla pojedynczych postojów.
Dla indeksów 0–8 otrzymano kolejno brak, brak, nieznany, brak, brak, pasuje, brak, brak, brak. Baza nie wyznaczała granic.
W po.log dla tych samych danych najdłuższy potwierdzony ciąg ma 3 postoje od 6 do 8 włącznie. Wynik niepełny przez indeks 2.
Na pierwszych pięciu postojach wygrywa 0–1 przed 3–4. Równość 11 × 3 wystarcza, 11 × 2,99 nie wystarcza.
Próba .NET dała 12 zgodnych wyników i potwierdziła zachowanie wejścia.

Indeksy od zera, brak serii daje (0, -1, -1). Pusta trasa jest kompletna.
Brak trasy lub błędne parametry zestawu dają niepełny wynik bez serii.
Pusty katalog liczy się do serii. Null lub dowolny błędny wymiar zatoki unieważnia cały katalog, także po trafieniu.

Dodano game/Assets/_Project/Gameplay/BayRouteCoverage.cs oraz game/Assets/_Project/Tests/EditMode/B1510Tests.cs z unikalnymi .meta.
Dowody w tym katalogu obejmują STATUS.md, WYNIKI.md, przed.log, po.log, proba/Program.cs i proba/proba.csproj.
Bez zmian UI i profilu. Unity i EditMode UNVERIFIED według D107. Bez visual-qa, build_world i testów GIS.
Lider przy odbiorze fali uruchamia `pwsh scripts/test.ps1 -Platform EditMode` po zajęciu slotu heavy.
