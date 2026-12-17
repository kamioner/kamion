# B-2014 — wynik offline PASS

Gałąź codex-g44-b2014-s25 startowała z b887c95397, potomka e2bbd0c2d4.
Polecenie w katalogu worktree

    dotnet run --project artifacts/codex-g44-b2014-s25/proba

SDK 10.0.404. Projekt kopiuje CargoFit.cs i ReceiptDecisionTrail.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity. Logi [przed](przed.log) i [po](po.log) zawierają wejścia w kolejności numer, ID, operacja, sekunda. Wszystkie liczby scenariuszy to WORKING_VALUE.

| Wejście przy czasie 100 s | Baza CargoFit | Oczekiwano i otrzymano |
|---|---|---|
| Obie historie, null | Unknown | Unknown |
| Obie historie, None | Incompatible | Incompatible |
| Pallets, uznanie nr 2 bez otwarcia | Compatible | InvalidTransition nr 2, Unseen |
| Pallets, otwarcie 10, oddalenie 30, wznowienie 70 | Compatible | Complete, jedna sprawa A, 30 s |

W bazie brak analizy historii. Asercje sprawdzają też zakaz wznowienia, kolejność ordinal, brak zmiany wejścia, pierwszeństwo numeru, duplikat, nieznaną operację, zamknięcie i granice long. Kompilacja modelu bez ostrzeżeń i błędów.

Przyjęto unikalne nieujemne numery z możliwymi lukami i niemalejące sekundy od zera do chwili oceny włącznie. Wiek obejmuje [otwarcie, teraz). ID sortowane przez StringComparer.Ordinal. Dwie flagi scenariusza regulują wznowienie. W próbie dozwolone po oddaleniu, zabronione po uznaniu. Brak kwot i księgowania.

Dodano game/Assets/_Project/Gameplay/ReceiptDecisionTrail.cs i game/Assets/_Project/Tests/EditMode/B2014Tests.cs wraz z .meta. W katalogu raportu dodano STATUS.md, WYNIKI.md, przed.log, po.log, proba/Program.cs i proba/proba.csproj.

Unity UNVERIFIED zgodnie z D107. Lider uruchamia B2014Tests przy zbiorczym odbiorze fali 44. Bez zmian widoków, profilu i danych świata. Bez visual-qa, build_world i testów GIS.
