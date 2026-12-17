# B-1915 · codex-g43-b1915-s25

**PASS offline** na bazie e2bbd0c2d4. Zakres według karty, bo w bazie brak S38.
Uruchomiono dwukrotnie `dotnet run --project artifacts/codex-g43-b1915-s25/proba` (SDK 10.0.404, C# 9).
Przed kompilacją MSBuild kopiuje rzeczywiste CargoFit.cs i CrateMidnightReport.cs do obj. Brak atrap i zależności silnika.

## Porównanie WORKING_VALUE

Dane i ręczny model przed wdrożeniem w [BAZA.md](BAZA.md). W bazie nie było tego raportu.
Dla [86400, 172800) w sekundach symulacji uzyskano poniższe salda w groszach PLN.

| Firma | Model przed | Kod po |
|---|---:|---:|
| A | -60 | -60 |
| B | -7 | -7 |
| a | 60 | 60 |

[Log próby](log.txt) potwierdza Unknown dla null i Incompatible dla None bez wierszy oraz Compatible dla Pallets.
Asercje objęły obie granice, porządek Ordinal, rozdzielenie firm, sumowanie, błędne wejścia i przepełnienia.
Przyjęto zero dla brakującego otwarcia, jedno otwarcie na ID, kwoty operacji nieujemne i czas od zera. Ujemne otwarcia są dozwolone.
Raport nie księguje operacji ani nie zmienia profilu i widoków.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/CrateMidnightReport.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1915Tests.cs i .meta
- W tym katalogu BAZA.md, STATUS.md, WYNIKI.md, log.txt, proba/Program.cs i proba/proba.csproj

Oba GUID występują po jednym razie w Assets. Unity i 4 testy EditMode **UNVERIFIED** zgodnie z D107.
Lider uruchamia B1915Tests przy odbiorze fali. Bez visual-qa, build_world i testów GIS w tej próbie czystego C#.
