# S22 · Od wyboru przewozu do wznowienia kursu na PC

Punktem odniesienia jest bb5639597. Najpierw zamykamy pętlę etapu 5 na syntetycznym placu. Rozszerzenia kariery i sieci firm są propozycjami na później. Odbiór na placu nie potwierdza przejezdności prawdziwej trasy ani wydajności klasy PC.

## Skąd ten zakres

- [Wizja](../01_WIZJA_I_ZAKRES.md) i [bramki 2, 5–8](../03_ETAPY_I_BRAMKI.md) łączą manewr, ładunek, wypłatę i wznowienie. W Gameplay/DeliveryLedger.cs są Accept i ConfirmUnload. Wyszukanie DeliveryLedger w C# wskazuje tylko definicję i Tests/PlayMode/DeliveryLedgerTests.cs. Trzeba doprowadzić do księgi zdarzenia z jazdy.
- [Architektura §2–3](../10_ARCHITEKTURA_I_DLC.md) wyznacza stabilne ID, wersjonowanie i globalne współrzędne double. UI/Navigation/NavTrip.cs zawiera już cargoPreset, pickupX/Y, goalX/Y i odcinki trasy. Katalog firm ma je uzupełnić. Bez pobierania paczek.
- [Decyzje](../11_DECYZJE_WLASCICIELA.md) D56, D73, D90, D92 i D101 oraz [projekt HUD §2–5](../design/HUD-MENU-PC-0283.md) wyznaczają wejście PC, widok z fotela, poziom kabiny i kolejność prac. Traffic nie zawiera jeszcze plików C#. D101 blokuje również zaparkowane auta. Puste stanowisko do manewru gracza można badać osobno.

## Kontrola powtórzeń

Porównano cel i wynik odbioru z opisami 253 wierszy S21. Liczbę można odtworzyć poleceniem `rg -c '^\| B-\d{3} \|' docs/owner/BACKLOG-S21.md`. [S21](BACKLOG-S21.md) pozostaje rejestrem wcześniejszych usterek, także tych czekających na ponowny import według raportu triage14. Granice zakresu podano niżej.
