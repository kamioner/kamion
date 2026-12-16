# B-1611 · PASS offline

Gałąź codex-g40-b1611-s25, baza 56bd151e3. S35 brak w bazie, zastosowano zakres z karty.

## Odtworzenie
`dotnet run --project artifacts/codex-g40-b1611-s25/proba`

SDK 10.0.404. proba/proba.csproj kopiuje rzeczywiste CargoFit.cs i PalletExitBlockers.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity. proba/Program.cs zawiera dane i asercje. Logi przed.log oraz po.log.

## Porównanie
WORKING_VALUE, 150 × 120 mm. Cel i cztery pozostałe prostokąty w pierwszej linii obu logów. Baza CargoFit przyjmuje wyłącznie deklaracje, więc liczba przeszkód przed zmianą jest nieokreślona.

| Deklaracja | Przed | Po |
|---|---|---|
| null | Unknown | Unknown, bez obliczeń |
| None | Incompatible, brak Pallets | Incompatible, bez obliczeń |
| Pallets | Compatible | Compatible, 2 ID w kolejności drzwi, blisko |

Boczny styk i paleta za celem pominięte. Pokrycie 1 mm blokuje. Dla celu drzwi wynik 0. PASS dla remisu, kolejności wejścia, błędnej deklaracji, błędów układu i przepełnień obu osi.
Cztery zestawy GIS przez wgpy.cmd, 77 passed in 104.27s (budzet.log, komenda w STATUS.md).

## Pliki i ograniczenia
- game/Assets/_Project/Gameplay/PalletExitBlockers.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1611Tests.cs i .meta
- W tym katalogu STATUS.md, WYNIKI.md, trzy logi oraz źródła proba.

Pełny otwór, ruch liniowy do y=0, bez obrotu. Remis y rozstrzyga rosnące x. Walidacja par O(n²) odrzuca nakładanie i powtórzone ID. Tylko Compatible pozwala interpretować pustą listę jako wolne wyjście. Bez zmian UI, zapisu i źródła CargoFit.
Unity i 4 testy NUnit UNVERIFIED zgodnie z D107. Bez zmian wizualnych i renderów. Lider uruchamia EditMode przy odbiorze fali.
