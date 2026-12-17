# B-2011 — termin zgłoszenia

Offline PASS na SDK 10.0.404. Z katalogu worktree uruchomiono
`dotnet run --project artifacts/codex-g44-b2011-s25/proba`.
[Log](run.log) zawiera 13 porównań i wynik asercji. Projekt kopiuje rzeczywiste CargoFit.cs i ReceiptNoticeWindow.cs do proba/obj/source przed kompilacją. Brak atrap silnika i zależności Unity.

## Przed i po

Dane WORKING_VALUE w sekundach symulacji. Odbiór 86390, limit 20. Historia w kolejności B (sukces 86411), F (porażka 86399), A (sukces 86410).
Baza CargoFit.Check dla Pallets zwracała tylko Compatible. Teraz termin wynosi 86410. Dla null i None pozostają odpowiednio Unknown i Incompatible bez obliczeń.

| Teraz | Próby | Oczekiwano i uzyskano |
|---|---|---|
| 86400 | B,F,A | Open, zapas 10 s |
| 86410 | F | Open, zapas 0 s |
| 86410 i 86412 | B,F,A | OnTime, A |
| 86412 | F | Overdue, pozostało −2 s |
| 86412 | F,B | Late, B |
| 86412 | a,A (oba 86410) | OnTime, A według Ordinal |

Przyjęto unikalne, niepuste ID prób i nieujemny limit. Cała lista podlega walidacji, również przyszłe wpisy. Próba przed odbiorem jest błędem. Przepełnienie terminu zgłasza OverflowException. Wynik dla jednej dostawy jest wspólny dla obu widoków. Bez zmian UI, profilu i księgowania.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/ReceiptNoticeWindow.cs i .meta
- game/Assets/_Project/Tests/EditMode/B2011Tests.cs i .meta
- artifacts/codex-g44-b2011-s25/ zawiera STATUS.md, WYNIKI.md, run.log, proba/Program.cs i proba/proba.csproj.

Unity UNVERIFIED zgodnie z D107. Lider uruchamia B2011Tests w zbiorczym EditMode. Bez renderów i testów GIS w tej próbie czystego C#.
