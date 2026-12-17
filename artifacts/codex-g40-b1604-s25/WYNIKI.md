# B-1604 · codex-g40-b1604-s25

Baza 56bd151e3 bez BACKLOG-S35.md. Zakres z karty. Wynik offline PASS, kod wyjścia 0.

`dotnet run --project artifacts/codex-g40-b1604-s25/proba`

SDK 10.0.404, C# 9. Projekt proba/proba.csproj kopiuje CargoFit.cs i PalletOverlapPairs.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity. Asercje w proba/Program.cs. Log bazowy przed.txt (a2cecfac1), log porównania po.txt.

Dane prób WORKING_VALUE w obu logach. Jedna warstwa 12 × 12 mm, początek z tyłu po lewej. Baza CargoFit sprawdza tylko deklarację, bez wyniku geometrycznego.

| Deklaracja | Przed | Po | Pary i pola mm² |
|---|---|---|---|
| null | Unknown | Unknown | brak obliczeń |
| None | Incompatible | Incompatible | brak obliczeń |
| Pallets | Compatible | Compatible | A–B 2, A–C 20, B–C 20 |

C zawiera A i B. D dotyka C narożnikiem, E krawędzią. Odwrócenie kolejności zachowało wynik, wejście pozostało bez zmian. PASS również dla pustej warstwy, maksymalnego pola Int32.MaxValue² w Int64, odrzucenia przepełnienia końca, błędnych granic, braku danych i niepoprawnych ID.

Przyjęto unikalne tekstowe ID porównywane ordinal, wymiary warstwy z wejścia i wyjątki ArgumentException lub pochodne dla błędów po Compatible. Porównanie wszystkich par ma koszt kwadratowy. Wynik wspólny dla obu skórek, bez zmian widoków.

Nowe pliki pod game/Assets/_Project to Gameplay/PalletOverlapPairs.cs i Tests/EditMode/B1604Tests.cs wraz z .meta. W katalogu zadania są też STATUS.md i WYNIKI.md oraz wymienione wyżej logi i projekt próby.

Unity i NUnit EditMode UNVERIFIED zgodnie z D107. Bez visual-qa, buildu i testów GIS. Lider uruchamia B1604Tests przy zbiorczym odbiorze fali.
