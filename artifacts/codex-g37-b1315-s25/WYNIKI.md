# B-1315 — dopłata do budżetu paliwa

Gałąź codex-g37-b1315-s25, start a2b6e13f4 (zawiera a0ccf72ae). Wszystkie dane prób to WORKING_VALUE w PLN.

Przed zmianą OfferMargin dla wypłat/kosztów 50/20, 55/25, 61/30 zwrócił netto 30, 30, 31. Kontrolne maksimum w budżecie 20 wynosiło 30, przy 10 nie było bazy. Model pojedynczej oferty nie podawał dopłaty. Log w [przed.log](przed.log).

| Budżet | Najlepsze netto | Dopłata po zmianie |
|---|---|---|
| 20 | 30 | 10 do 61/30, bo 55/25 daje remis |
| 10 | brak bazy | brak porównania |
| 25 | 30 z pierwszej oferty | 5 |
| 30 | 31 | brak poprawy |

OfferUpgradeCost.Calculate czyta listę dwukrotnie, bez sortowania i mutacji. Zwraca indeksy od zera, zachowuje pierwszy remis. Brak BestResultPln oznacza brak bazy. Przy istniejącej bazie brak AdditionalBudgetPln oznacza brak poprawy. Nieznane koszty są pomijane. Budżet przekazuje wywołujący. Bez integracji widoków.

## Weryfikacja

`dotnet run --project artifacts/codex-g37-b1315-s25/proba`

SDK 10.0.404, 7/7 PASS w [po.log](po.log), także puste wejście, nieznany koszt, strata, remisy i grosze. Każda próba porównuje wejście z kopią. [proba/proba.csproj](proba/proba.csproj) kopiuje OfferUpgradeCost, OfferMargin, FuelQuote i RefuelVolume do obj przed kompilacją. Brak atrap silnika. [proba/Program.cs](proba/Program.cs) używa 100 km i 1 l/100 km, aby cena litra odpowiadała kosztowi próby.

Cztery zestawy GIS przez wgpy.cmd, 77/77 PASS w [gis.log](gis.log). Komenda w [STATUS.md](STATUS.md).

## Pliki i odbiór

- game/Assets/_Project/Gameplay/OfferUpgradeCost.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1315Tests.cs i .meta
- artifacts/codex-g37-b1315-s25/ zawiera powyższe logi, projekt próby, STATUS.md i WYNIKI.md.

Unity **UNVERIFIED** zgodnie z D107. Bez uruchamiania Unity, visual-qa i buildu. Lider uruchomi Game.Tests.EditMode.B1315Tests podczas zbiorczego odbioru fali 37.
