# B-1605 — codex-g40-b1605-s25

Baza 56bd151e3 nie zawiera BACKLOG-S35. Zakres według karty. Wynik offline PASS.
Wszystkie liczby scenariusza i rozmiary prób są WORKING_VALUE.

## Porównanie
Podłoga 3000 × 2000 mm, sztuka 1200 × 1000 mm bez obrotu. Zajęte prostokąty (x, y, szerokość, głębokość) w mm od lewego tylnego narożnika, x w prawo, y w głąb.
Stałe przeszkody (0,0,3000,500) i (0,500,500,1500). Wyjmowany prostokąt (1500,500,500,1500).
Baza to rzeczywisty CargoFit.Check i pomocnicze porównanie pól w próbie. Sam CargoFit ocenia deklarację, nie wyznacza pozycji.

| Plan dla Pallets | Wolne mm² | Przed, wymagane 1 200 000 mm² | Po |
|---|---:|---|---|
| Z przegrodą | 3 000 000 | Compatible, pole wystarcza | NoSpace, oba pasy mają po 1000 mm szerokości |
| Bez przegrody | 3 750 000 | Compatible, pole wystarcza | Found (500,500) mm |

W obu planach null daje Unknown, None daje Incompatible przed i po. Find kończy wtedy pracę przed analizą geometrii.
InvalidInput obejmuje wadliwe wymiary, brak planu, wyjście poza podłogę i nakładanie. Granice są sprawdzane przez odejmowanie przed sumowaniem.
Wynik jest wspólny dla obu skórek. Zakres obejmuje wyłącznie geometrię i deklarację palet, bez oceny masy, zmian UI i profilu.
Najgorszy koszt dla n prostokątów to O(n³) czasu i O(n) dodatkowej pamięci.

## Weryfikacja
- `dotnet run --project artifacts/codex-g40-b1605-s25/proba` (SDK 10.0.404). proba/proba.csproj kopiuje CargoFit.cs i PalletFreeRectangle.cs do obj przed kompilacją z kontrolą przepełnień. Bez atrap silnika i zależności Unity. proba/Program.cs zawiera dane i asercje.
- przed.log (1810ff126), po.log — 6 przypadków, błędne dane, granice int, 8192 zgodne porównania z pełnym przeszukaniem (512 masek × 16 wymiarów), bez zmian wejścia.
- budzety.log — 77 passed in 125.87s. Komenda z kroku 3 STATUS.md, TEMP i TMP w katalogu zadania.
- Nowe pliki pod game/Assets/_Project/ to Gameplay/PalletFreeRectangle.cs i Tests/EditMode/B1605Tests.cs wraz z .meta. Oba GUID unikalne. Pozostałe pliki zadania to raport, STATUS.md, projekt próby i logi w tym katalogu.
- Unity UNVERIFIED (D107). Lider uruchamia 4 testy Game.Tests.EditMode.B1605Tests przy odbiorze fali. Bez build_world i visual-qa, brak zmian wizualnych.
