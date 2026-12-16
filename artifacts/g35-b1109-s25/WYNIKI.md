# B-1109 · wynik wariantu po podglądzie

Gałąź `codex-g35-b1109-s25` startowała na 630693abc, potomku c250c424d. Kontrakt ofert bez zmian.
Próba offline na SDK 10.0.404 przeszła 8/8 przypadków. [Log](run.log) pokazuje po powrocie płatność/wynik w PLN.

```powershell
dotnet run --project artifacts/g35-b1109-s25/proba
```

Wszystkie dane próby to WORKING_VALUE. Oferta 1, kolejność A/B, po 300 PLN płatności, 100 km z ładunkiem, 0 km bez, 20 l/100 km i 5 PLN/l. Wynik otwarcia po 200 PLN. B po zmianie ma płatność 350 PLN. Brak wyceny symuluje brak ceny paliwa.

| Wybór i dane po powrocie | Bazowy FindIndex | Stan | Nowy minus stary (PLN) |
|---|---:|---|---:|
| A przy B, A | 1 | Compared | 200 − 200 = 0 |
| B przy B, A | 0 | Compared | 250 − 200 = +50 |
| A przy samym B | -1 | VariantUnavailable | null |
| A przy B, A bez ceny | 1 | MissingEstimate | null |
| A przy B, A z płatnością 275 | 1 | Compared | 175 − 200 = −25 |
| A przy A, A | -1 | VariantUnavailable | null |
| A tylko z oferty 2 | -1 | VariantUnavailable | null |
| A bez ceny na otwarciu, po powrocie wyceniony | 0 | MissingEstimate | null |

Bazowy model zwraca jedynie indeks. Brak i niejednoznaczność klucza pozostają nierozróżnialne. Obie skórki mogą użyć tego samego Capture i Compare. Bez integracji widoków, zmian profilu i danych.

## Pliki i odbiór

- `game/Assets/_Project/Gameplay/PreviewMarginDelta.cs` i .meta
- `game/Assets/_Project/Tests/EditMode/B1109Tests.cs` i .meta
- W katalogu raportu znajdują się STATUS.md, WYNIKI.md, run.log, proba/Program.cs i proba/proba.csproj.

Projekt kopiuje do obj pliki PreviewMarginDelta, OfferPreviewReturn, OfferMargin, FuelQuote i RefuelVolume. Cała ścieżka to czysty C# bez atrap silnika.
Unity **UNVERIFIED** zgodnie z D107. Lider uruchomi B1109Tests przy zbiorczym odbiorze fali. Bez zmian wizualnych, visual-qa i testów GIS nie uruchamiano.
