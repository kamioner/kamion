# B-1908 · Czy zdążę przed zamknięciem?

Baza e2bbd0c2d4 bez BACKLOG-S38. Zakres według karty w zleceniu.
Próba offline PASS (.NET SDK 10.0.404, C# 9). Uruchom z korzenia worktree.

```powershell
dotnet run --project artifacts/codex-g43-b1908-s25/proba
```

Projekt kopiuje rzeczywiste CargoFit.cs i CrateReturnWindow.cs do obj przed kompilacją.
Brak atrap silnika i zależności Unity. Model bazowy z commitu 6ed7d44e7 korzysta tylko z CargoFit.Check.
Logi [przed](przed.log) i [po](po.log) zawierają dane wejściowe.

Wszystkie liczby scenariuszy i prób są WORKING_VALUE. Przyjazd 10 s, przygotowanie 2 s,
4 skrzynki przy limicie 4, po 2 s za sztukę. Okna [15, zamknięcie), [5,15),
przerwy [14,20), [12,16). Kwota całego zwrotu 150 gr PLN bez księgowania.

| Deklaracja | Zamknięcie (s) | Przed | Po |
|---|---|---|---|
| null | 30 i 29 | Unknown | Unknown |
| None | 30 i 29 | Incompatible | Incompatible |
| Pallets | 30 | Compatible, brak planu | Scheduled, start 20, oczekiwanie 10, koniec 30 |
| Pallets | 29 | Compatible, brak planu | NoSlot |

Dodatkowo PASS dla styku okien, limitu, wadliwej przerwy, przepełnień i 10 000 porównań z modelem sekundowym (ziarno 1908).
Założenia dla pojedynczego zwrotu obejmują dodatnią liczbę sztuk i łączny czas, nieujemne czasy i kwotę.
Puste listy są dozwolone, null przy Compatible jest błędem. Brak ID do porównania.
Wynik zawiera jeden najwcześniejszy termin. Bez zmian profilu, ekonomii, widoków i źródła CargoFit.

## Pliki

- game/Assets/_Project/Gameplay/CrateReturnWindow.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1908Tests.cs i .meta
- W katalogu raportu STATUS.md, WYNIKI.md, przed.log, po.log, proba/Program.cs i proba/proba.csproj

Unity UNVERIFIED zgodnie z D107. Lider uruchamia B1908Tests przy odbiorze fali.
Bez visual-qa i build_world. Testów GIS nie uruchamiano, zakres ograniczony do logiki C#.
