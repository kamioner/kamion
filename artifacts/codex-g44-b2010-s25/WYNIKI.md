# B-2010 — odbiór offline PASS

Gałąź codex-g44-b2010-s25 startowała z b887c95397, potomka e2bbd0c2d4. CargoFit bez różnic względem bazy.

Z katalogu worktree uruchom `dotnet run --project artifacts/codex-g44-b2010-s25/proba`. SDK 10.0.404 kopiuje CargoFit.cs i ReceiptEvidenceGap.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity. Włączono kontrolę przepełnień. Algorytm operuje na zbiorach bez sum, przeliczeń czasu ani kwot.

## Dane i wyniki WORKING_VALUE

Jedna dostawa. Szkody b i A mają przyczynę udar, wymagającą foto i akt. C ma przyczynę inne. Załączono dwa razy b/foto i raz A/akt.

Przed zmianą [przed.log](przed.log) pokazuje tylko wynik CargoFit. Dla null otrzymano Unknown, dla None Incompatible z brakującym Pallets, dla Pallets Compatible. Liczba braków dowodowych była niedostępna.

Po zmianie [po.log](po.log) potwierdza te same werdykty. Pierwsze dwie deklaracje zwracają po 0 wierszy bez odczytu danych. Dla Pallets oczekiwano i uzyskano 3 wiersze, 2 braki i 1 szkodę bez reguły.

| Szkoda | Brak | Reguła |
|---|---|---|
| A | foto | udar |
| C | nie ustalono | HasRule=false |
| b | akt | udar |

Powtórzenia rodzaju w wymaganiach i załącznikach liczą się raz. Przyjęto jedną definicję na ID szkody oraz jedną pełną regułę na przyczynę. Duplikaty definicji, osierocone załączniki, puste ID i brak kolekcji powodują ArgumentException lub jej podtyp. Pusta lista wymagań oznacza znaną regułę. ID i kolejność według StringComparer.Ordinal.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/ReceiptEvidenceGap.cs oraz .meta
- game/Assets/_Project/Tests/EditMode/B2010Tests.cs oraz .meta
- W katalogu raportu STATUS.md, WYNIKI.md, przed.log, po.log, proba/Program.cs i proba/proba.csproj.

Oba GUID występują po jednym razie w game/Assets. Bez zmian UI, profilu, scen i danych. Testów GIS i visual-qa nie uruchamiano. Unity **UNVERIFIED** zgodnie z D107. Lider uruchamia 4 testy B2010Tests w zbiorczym EditMode fali 44.
