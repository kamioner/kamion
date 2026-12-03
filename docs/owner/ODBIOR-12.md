# Odbiór wersji testowej nr 12 na PC

Szkic do uzupełnienia po zbudowaniu paczki. Lider wpisuje wariant buildu (68 kafli etapu 1 albo 81 kafli etapów 1 i 2), identyfikator paczki oraz dostępne starty i trasy dla testerów.

Przy każdym kroku zapisz `OK` albo `BŁĄD`. Przy błędzie opisz miejsce, kierunek jazdy, objaw i kroki odtworzenia. Uruchom `Zbierz-logi.cmd` przed kolejnym startem gry. Zapisz zrzut lub nagranie, jeśli możesz. Klawisze podano dla domyślnych przypisań. [Jak zebrać logi i zrzuty](JAK-GRAC-PC.md#5-logi-dane-i-zrzuty)

1. **Rozpakowanie i start.** Rozpakuj paczkę do osobnego katalogu i uruchom `Kamion-okno.cmd`. Zapisz konfigurację PC, wersję sterownika oraz `gitSha` i `contentHash` z `build-id.json`. W **Informacje → OpenStreetMap** sprawdź dopisek o bazie nawigacji **ODbL 1.0**. Otwórz `kamion-nav-odbl.zip` znajdujący się obok `Kamion.exe`.
2. **Menu i dostępne starty.** Sprawdź uruchomienie Placu testowego oraz startów DW669, S8 i DW671 wskazanych przez lidera. Przy paczce 81 kafli sprawdź też start dla DW678. Zapisz nazwę wybranego startu i miejsce, w którym pojawił się zestaw. Dla Paderewskiego sprawdź stronę jezdni, kierunek i kolizję przy starcie.
   Pierwszy start i zachowanie ustawień po #11 sprawdź na kontach testowych według [arkusza profili Windows](ODBIOR-12-PROFILE.md).
   - **Pierwsza jazda na placu (B-218).** Wykonaj [sześć kroków samouczka](JAK-GRAC-PC.md#pierwsza-jazda-na-placu) na domyślnych przypisaniach, najpierw klawiaturą, potem padem. Przed drugą próbą wróć do menu i ponownie wejdź na plac z tym samym wariantem sprzęgniętego zestawu. Zapisz `OK` albo `BŁĄD` osobno dla każdego kroku i urządzenia. Cała próba jest zaliczona, gdy wszystkie 12 obserwacji ma `OK`.
3. **Przejazdy z naczepą.** Jedź w obu kierunkach na odcinkach z tabeli. Na każdym styku zwróć uwagę na uskoki, skoki naczepy, zapory, chwilowy zanik drogi, opóźnione doczytanie i zacięcie obrazu. Jeśli droga jest zamknięta zgodnie z mapą odbioru, sprawdź oznakowanie i objazd.
4. **Nawigacja ciężarowa.** Wyznacz cel za stykiem kafli, przekrocz styk i sprawdź, czy prowadzenie i głos działają dalej. Zjedź raz z trasy i sprawdź przeliczenie. Przejedź wskazane przez lidera manewry objęte zakazem lub nakazem OSM, również z odcinkiem pośrednim. Sprawdź prowadzenie przez dostępny objazd, ograniczenia HGV i właściwą łącznicę. Przy błędzie zapisz początek, cel, trasę wybraną przez GPS i oznakowanie w miejscu manewru.
5. **Powtórka odbioru #11.** Wykonaj kroki 2–11 poprzedniej listy oraz odsłuch w kabinie. Obejmują zapis sterowania i wyłączenia dolnych lusterek, obraz klasy II i IV w High, kamerę cofania, klakson, las w ruchu, wycieraczki, hamowanie i naczepę. Sprawdź także głos nawigacji na trasie ze skrętami. [Lista odbioru #11](ODBIOR-11.md)
6. **Kadry High.** Otwórz pary PNG sprzed i po zmianach, osobno przy bezchmurnej pogodzie i zachmurzeniu. Zapisz wynik dla każdej kamery z nazwą sceny i pogody. W Starosielcach i na Wiadukcie obejrzyj skarpę, mur i ciągłość asfaltu. Na S8 sprawdź pobocza, bariery, pola i widok kościoła w Radulach. Na styku Dojlidy–Krywlany obejrzyj trawę i pas, a na Putry znaki, wyspy, rampę i styk budynków z gruntem. Powtórz kadry Tykocina, Knyszyna-W i Kozinc z #11.

| Odcinek | Miejsca do sprawdzenia |
|---|---|
| DW669 | Paderewskiego, Bacieczki i styk Starosielce ↔ Wiadukt. Sprawdź przejazd w kierunku Krywlan. |
| S8 | Doczytanie za `s8-05` i łącznice `s8-11` ↔ `s8-12`. Sprawdź prowadzenie bezpośrednio przed rozdziałem pasów. |
| DW671 | Jeżewo ↔ Tykocin. Sprawdź oznakowanie, skrajnię zestawu i przejazd przez styk kolizji. |
| DW678, paczka 81 kafli | Krywlany ↔ Wiadukt ↔ `dw678-01`, przejazd do końca `dw678-13` i powrót. Odbierz wszystkie 14 styków i ograniczenia HGV według arkusza etapu 2 przekazanego przez lidera. |

## Do uzupełnienia przez lidera

| Pozycja | Wynik |
|---|---|
| Wariant, rewizja, hash treści i SHA paczki oraz oferty ODbL | `UNVERIFIED` |
| Komplet scen w logu playera, sucha próba pakowania i próba rozpakowania | `UNVERIFIED` |
| B-218, pierwsza jazda na placu. Wynik sześciu kroków dla klawiatury i sześciu dla pada | `UNVERIFIED` |
| Szwy, ciągłość korytarzy, KRTG i cztery bramki budżetowe na danych końcowych | `UNVERIFIED` |
| High clear/overcast przed i po, lista kamer i oceny | `UNVERIFIED` |
| 34 przebiegi porównawcze #11 i dodatkowe przejazdy #12. Podać sprzęt, klasyfikację i liczbę PASS/FAIL/INVALID. | `UNVERIFIED` |

Procedura integracji, komendy i warunki pomiaru są w [planie buildu #12](BUILD-12.md).

## Próba offline · spójność paczki

Próba używa dwóch syntetycznych buildów Win64 z tą samą rewizją i identycznym `Kamion.exe`. Listy regionów pochodzą z kolejek bazowej, DW669/S8/DW671 i DW678. Plik `Kamion_Data/data.unity3d` zawiera sztuczną treść, a migawka nawigacji po jednej parze KNAV v2 i KRTG v2 na region.

| Pozycja | Wariant 68 kafli | Wariant 81 kafli |
|---|---|---|
| Zakres z plików konfiguracji `scripts/build12-scope.py --mode scope` | `OK`, 68 | `OK`, 81 |
| Sucha próba, pakowanie i rozpakowanie | `OK`, zgodne SHA ZIP, `SHA256SUMS.txt`, manifest paczki i dane na dysku | `OK`, te same kontrole |
| `build.json` → `build-id.json` w ZIP, ponowne liczenie hasha rozpakowanych danych | `OK`, dane `81509d8274c3` | `OK`, dane `dd5941621468` |
| Skróty startowe zgodne z syntetycznym logiem scen | `OK`, 68 skrótów regionów, 272 sceny regionów, odrzucony skrót `dw678-01` | `OK`, 81 skrótów regionów, 324 sceny regionów, odrzucony skrót spoza zakresu |
| Oferta w rozpakowanej paczce, pliki i sumy z manifestu oferty | `OK`, 68 par KNAV/KRTG i wzmianka w notices | `OK`, 81 par KNAV/KRTG i wzmianka w notices |
| Podmiana migawki ODbL i testowe potwierdzenie odbioru z drugiej paczki | `OK`, migawka odrzucona kodem 2, obcy hash treści lub oferty kodem 3 | `OK`, te same kontrole |

Przed poprawką paker akceptował cztery rozbieżności `build.json` lub `build-id.json`. Po poprawce wszystkie cztery próby kończą się kodem 2 bez utworzenia paczki. Argument `--sha` musi się zgadzać z rewizją zapisaną w `build-id.json`, jeśli plik ją podaje.

Polecenie weryfikacji offline z katalogu repozytorium:

```powershell
& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/dist/test_package_windows.py
```

Wyniki odnoszą się do syntetycznej próby. Odbiór rzeczywistego playera i jego oferty ODbL jest `UNVERIFIED`. Dla wybranego wariantu lider sprawdza log scen, zgodność sum po rozpakowaniu, starty i ekran **Informacje → OpenStreetMap**. Pełne hashe z próby są w `artifacts/codex-pack12-s25/pack12-after.xml`.
