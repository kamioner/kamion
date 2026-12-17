# B-1613 — rozliczenie skanów palet

PASS offline na gałęzi codex-g40-b1613-s25. Początkowy HEAD d3589a9100 zawiera bazę 56bd151e3.

## Odtworzenie

`dotnet run --project artifacts/codex-g40-b1613-s25/proba`

SDK 10.0.404, C# 9. Projekt proba/proba.csproj kopiuje rzeczywiste CargoFit.cs i PalletScanReconcile.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity. Asercje w proba/Program.cs. Logi [przed](przed.log) i [po](po.log).

## Próba WORKING_VALUE

Plan [B,A,a,C,D], skany [A,X,X,A,X]. Model bazowy to pomocnicza różnica długości ograniczona od dołu zerem, przyjęta do porównania. CargoFit zwraca jedynie ocenę zgodności wyposażenia.

| Deklaracja | Przed | Po |
|---|---|---|
| null | Unknown | Unknown, bez obliczeń |
| None | Incompatible | Incompatible, bez obliczeń |
| Pallets | Compatible, 0 braków według długości | Compatible, 4 braki [B,a,C,D], 1 obce ID [X], 3 powtórki (X × 2, A × 1) |

Pierwszy odczyt każdego ID pomijamy w liczniku powtórek. Porównanie Ordinal zachowuje wielkość liter. Przyjęto, że duplikat w planie i puste lub białe ID są błędami argumentu. Puste kolekcje są poprawne. Próba obejmuje też brak kolekcji, nieznaną flagę, komplet w odwrotnej kolejności i niezmienność wejścia. Licznik rośnie w checked, dla listy o długości int.MaxValue powtórek jednego ID może być najwyżej int.MaxValue − 1. Nie wykonywano próby tej wielkości.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/PalletScanReconcile.cs oraz .meta
- game/Assets/_Project/Tests/EditMode/B1613Tests.cs oraz .meta
- W katalogu raportu znajdują się STATUS.md, WYNIKI.md, oba logi i źródła próby wymienione wyżej.

GUID unikatowe w Assets. Bez zmian w CargoFit, profilach, scenach i widokach. Wynik dostępny dla obu skórek. Bez testów GIS i visual-qa. Unity **UNVERIFIED** zgodnie z D107. Lider uruchamia cztery testy Game.Tests.EditMode.B1613Tests przy zbiorczym odbiorze fali.
