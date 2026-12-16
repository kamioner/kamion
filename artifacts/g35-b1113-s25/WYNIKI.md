# B-1113 · codex-g35-b1113-s25

Start gałęzi 630693abc. Względem c250c424d zmiany Gameplay dotyczyły wyłącznie Traffic.
Dodano game/Assets/_Project/Gameplay/PeriodResultDelta.cs i game/Assets/_Project/Tests/EditMode/B1113Tests.cs oraz oba .meta. GUID unikalne w Assets.
W artifacts/g35-b1113-s25 są STATUS.md, WYNIKI.md, proba/Program.cs, proba/proba.csproj i oba logi.

## Odtworzenie
`dotnet run --project artifacts/g35-b1113-s25/proba` (SDK 10.0.404). Projekt kopiuje do obj źródła CashReconciliation, CompanyDaySeries, CompanyPeriodResult i PeriodResultDelta. Brak atrap silnika i zależności Unity.
[Przed](przed.log) z 2a597694a pokazuje osobne wyniki. N/A oznacza brak funkcji porównania w modelu. [Po](po.log) zawiera te same 9 par oraz 4 dodatkowe kontrole. PASS 13/13 offline.

Wszystkie dni i kwoty prób to WORKING_VALUE. Otwarcia 100 i 200 PLN.
| Dni włącznie | Wyniki przed w PLN | Zmiana po w PLN |
|---|---|---|
| 0–1 i 2–3 | 3 i 3 | 0 |
| 0 i 1 | −2 i 3 | +5 |
| 0–1 i 1–2 | −2 i 3 | odrzucono |
| 0–1 i 4–5 | 3 i −2 | −5 |

Odrzucono także odwrócone granice obu okresów, nierówną długość, odwrotną kolejność, różne profile, brak wyniku, pusty GUID, ujemny dzień i przepełnienie decimal.
W próbie odwrócone granice dotyczą kontekstu przekazanego do porównania. Sam wynik źródłowy powstaje dla uporządkowanych dni.
Wywołujący odpowiada za przypisanie profilu i dni do wyniku, bo źródło ich nie przechowuje. Wymagana kolejność chronologiczna, przerwy dozwolone. Obie skórki mogą korzystać z jednej funkcji.
Unity/EditMode UNVERIFIED zgodnie z D107. Lider uruchamia B1113Tests w odbiorze fali. Bez zmian wizualnych, bez visual-qa i testów GIS.
