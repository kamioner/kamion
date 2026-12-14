# S24 · wynik dla lidera · 14.12.2026

Na gałęzi codex-game-backlog24-s25 powstał [backlog PC](../../docs/owner/BACKLOG-S24.md) i [15 kart fali 18](zadania/). Baza 19e45841d. Wyłącznie Markdown.

| Zakres | Przed | Po |
|---|---:|---:|
| Nowe pozycje S24 | 0 | 45 |
| Karty S24 | 0 | 15 |
| Pozycje wymagające decyzji | 0 | 10 |

35 pozycji można projektować bez kolejnej decyzji w opisanej skali. Zależności techniczne nadal obowiązują. Wybór motywu UI pozostaje otwarty. D102 rozstrzyga walutę, cenę z danych, próg klienta, profil firmy i granicę dnia.

## Pliki i dowody

Zmieniono STATUS.md, dodano docs/owner/BACKLOG-S24.md, ten WYNIKI.md oraz zadania/*.md. Commity przygotowawcze 9a4042e43, 38a115dc1 i eafeeb33d. Poniżej kolejność odbioru kart.

- [B-501 · Przygotować Maczka zanim zabraknie drogi](zadania/okno.md)
- [B-502 · Doładować właściwy wyjazd na kolejnym okrążeniu](zadania/horyzont.md)
- [B-503 · Zostawić miejsce na drogę podczas doczytywania wsi](zadania/rezerwacje.md)
- [B-504 · Uniknąć powtarzanych prób odczytu uszkodzonego odcinka](zadania/ponowienia.md)
- [B-505 · Wiedzieć ile opłaconych kursów brakuje do stałego klienta](zadania/postep.md)
- [B-506 · Odtworzyć dawną wycenę po zmianie ceny paliwa w danych](zadania/wycena.md)
- [B-507 · Rozdzielić przebieg firmy na jazdę z towarem i na pusto](zadania/przebieg.md)
- [B-508 · Odróżnić w księdze wydatek sprzed północy od późniejszej korekty](zadania/bilans.md)
- [B-509 · Dowieźć osprzęt do hali w Augustowie bez blokowania wyjazdu](zadania/hala.md)
- [B-510 · Wybrać pojazd pasujący do ładunku przed dojazdem do firmy](zadania/zabudowa.md)
- [B-511 · Dojechać na parking przed końcem dostępnego paliwa](zadania/postoj.md)
- [B-512 · Nie stracić napędu przez przypadkowe wrzucenie wstecznego w ruchu](zadania/kierunek.md)
- [B-513 · Rozpoznać przejazd osi naczepy przez dylatację po dźwięku](zadania/dylatacja.md)
- [B-514 · Wznowić grę z właściwym zestawem plików firmy](zadania/komplet.md)
- [B-515 · Ustalić, w której fazie kierowca czeka na Maczka](zadania/odczyt.md)

Kontrola tabel po unikalnym ID dała S21 253, S22 45, S23 44, S24 45. Brak przecięcia numerów. Porównanie celu i kryterium najbliższych zadań opisano w sekcji „Kontrola powtórzeń”. Nie stwierdziłem powtórzenia zakresu. Karty AI-05–25 i UI-01–18 pozostają osobnymi zleceniami. Prefiks S24 odróżnia przyszłe testy od istniejących Wave18 z S23.

Sprawdzenie PowerShell objęło kolejność B-501–545, siedem kolumn, rozmiary S/M/L, istnienie punktów odniesienia i brak proponowanych nowych plików. Dla B-501–515 każda karta odpowiada jednemu ID, plikowi i kryterium. Wszystkie 60 ścieżek do zapisu jest różnych i wolnych w migawce.

Cztery zestawy GIS na pierwszym planie, kod wyjścia 0. Wynik konsoli poniżej.

```text
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
77 passed in 127.89s (0:02:07)
```

## Granice i następny krok

Bez kodu, importu, Unity, buildu i visual-qa. Nie zmieniono obrazu gry, brak nowych PNG i pomiarów playera. Czasy Maczka pochodzą z P1 w artifacts/codex-petla-maczka-s25/WYNIKI.md. Przyczyna rozrzutu pozostaje UNVERIFIED. Bez push i scalania.

Lider może rozpocząć od B-501–504 i B-515. Połączyć wyniki w B-516 i porównać przejazd na tej samej makiecie z prefetch i bez. Przed AI-05 potwierdzić obecność TrafficRoute z AI-04. Po wyborze stylu rozpocząć UI-01 i UI-02 przed rozszerzeniami HUD.
