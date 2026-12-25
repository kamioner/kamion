# Działy studia

Zasady: `docs/STUDIO.md`. Każdy dział pisze tylko w swoim pliku `docs/studio/<dział>.md` i na swojej gałęzi `studio/<dział>`.

Zrzuty prawdziwej gry z 25.12.2026 (build #13) w `docs/studio/zrzuty/`: `menu.jpg` ekran startowy, `card.jpg` zlecenie przewozu, `hud.jpg` widok po starcie, `kurs.jpg` kadry z dwóch kursów (łuk, brama, cofanie, rozładunek, wypłata).

Sesja w chmurze nie ma Unity, danych map ani gry. Pisze kod i testy offline (`tools/*-runner`, `dotnet test`), a producent uruchamia to w Unity na komputerze właściciela, robi zrzuty i odsyła uwagi. Czego nie da się sprawdzić bez Unity, trzeba oznaczyć UNVERIFIED i dopisać, co obejrzeć w grze.
