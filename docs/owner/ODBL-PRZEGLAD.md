# Przegląd ODbL przed wydaniem Windows

Wariant B decyzji właściciela z 29.11.2026 umieszcza `kamion-nav-odbl.zip` obok EXE. Każdy build przechodzi osobny odbiór. Dla #12 sprawdź wersję obejmującą bazę `d67-full` i etapy 1–2. [Zakres #12](BUILD-12.md) · [Manifesty i atrybucje etapów](../LICENSES-ETAPY.md)

- Wydanie __________
- Osoba odbierająca __________
- Data __________
- Decyzja __________
- Dowody i uzasadnienie __________

## Przygotowanie

Uruchom poniższe polecenia w PowerShellu z katalogu roboczego tej gałęzi. Wybierz nowy katalog wynikowy. Skrypt publikuje go po zapisaniu wszystkich pięciu plików. Po usunięciu przyczyny błędu zapisu możesz ponowić polecenie z tą samą ścieżką. Skrypt sprawdza, czy pliki gotowej gry odpowiadają zapisanej kopii zasobów (`Assets`), i odtwarza ofertę udostępnienia danych tym samym kodem, który przygotowuje paczkę Windows.

Zachowaj oryginalny log Unity wskazany w polu `log` pliku `build.json`. Paker wyznacza zestaw ID regionów z końcowej listy scen Windows, uwzględniając sceny samodzielne i addytywne w obu wariantach jakości. Wymaga jednej pary KNAV/KRTG na każde ID. Przy odmowie podaje brakujące i nadmiarowe ID lub powód, dla którego nie da się ustalić zestawu scen. Po przeniesieniu logu wskaż jego nową lokalizację w `build.json`.

```powershell
$b = '<katalog bieżącego buildu z Kamion.exe i odbl-assets>'
$d = 'artifacts/build12-s25/odbl-odbior'
$py = 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
& $py scripts/package-windows.py $b --dry-run
& $py scripts/prepare-odbl-review.py $b $d
```

## Co sprawdzić

- [ ] Otwórz końcową paczkę Windows. W katalogu obok gry znajdź `kamion-nav-odbl.zip` i `THIRD_PARTY_NOTICES.txt`. Porównaj oba pliki z kopiami z katalogu odbioru (PowerShell: `Get-FileHash <plik>`). Pole `odblZipSha256` zawiera sumę kontrolną archiwum nawigacji. Pole `contentSha256` zawiera sumę kontrolną danych gry zapisaną w `build-id.json`.
- [ ] Otwórz archiwum nawigacji. Sprawdź manifest, opis formatów, tekst licencji ODbL i wykaz plików. Dla regionów tego wydania sprawdź drogi, obrysy OSM, trasę startową, grafy KRTG i JSON. Oceń też zależności grafów, pozostałe warstwy świata i trasę zapisaną w scenie (`WorldRoute`). Zapisz, dlaczego oferta obejmuje cały wymagany zakres. To podstawa pola `derivativeScopeReviewed`.
- [ ] Otwórz plik `THIRD_PARTY_NOTICES.txt` oraz ekran **Informacje** w uruchomionej grze. Zapisz identyfikator wersji i zrób zrzut ekranu. W obu miejscach odszukaj „© OpenStreetMap contributors”, ODbL 1.0, źródło wycinka, odsyłacz do licencji i nazwę dołączonego archiwum. Sprawdź czytelność i możliwość odnalezienia pliku według tej informacji.
- [ ] W obu miejscach sprawdź pełną nazwę Głównego Urzędu Geodezji i Kartografii, Geoportal oraz wskazanie NMT, ortofotomapy, BDOT10k i PRG. Przy modelach LoD1/LoD2 sprawdź CC BY 4.0, adres licencji i opis przetworzenia.
- [ ] **R-P1-1**. W manifeście KNAV sprawdź źródła rekordów. Eksport zachowuje rekordy OSM i rekordy mieszane, a pomija obrysy pochodzące wyłącznie z BDOT10k. Ustal i zapisz podstawę udostępnienia mieszanych danych OSM/GUGiK w tej bazie oraz wnioski dla KRTG, scen i LoD. Samo bezpłatne pobranie danych GUGiK nie rozstrzyga warunków dalszego udostępnienia. Dopóki ocena jest otwarta, pozostaw `mixedDataReviewed` na `false`.
- [ ] Sprawdź z perspektywy odbiorcy, czy może bezpłatnie i bez ograniczeń pobrać dokładnie to archiwum. Jeśli dostęp do paczki jest ograniczony, sprawdź osobną możliwość bezpłatnego pobrania, sumę kontrolną pobranego pliku i odsyłacz w informacjach o wydaniu. Zapisz sposób dostępu jako podstawę `freeUnrestrictedAccess`.

## Zapis decyzji

§5 dokumentu dystrybucji i funkcja `verify_release_review` nie wskazują osoby, która musi podpisać odbiór. Jako właściciel wpisz powyżej, kto faktycznie odebrał wydanie i na jakich dowodach oparł decyzję. Skrypt pakujący nie sprawdza tożsamości osoby odbierającej ani jej podpisu.

Po odbiorze skopiuj `odbl-review.draft.json` do `odbl-review.json`. Zapisz plik jako obiekt JSON w kodowaniu UTF-8 (dopuszczalny jest znacznik BOM). Użyj obu sum SHA-256 ze szkicu i zachowaj trzy pola o wartościach logicznych. Ustaw każde pole na `true` dopiero po potwierdzeniu odpowiedniego punktu. Tekst `"true"` ani liczba `1` nie przejdą kontroli. Zmiana którejkolwiek sumy kontrolnej wymaga ponownego odbioru. Na koniec uruchom lokalne sprawdzenie przygotowania paczki.

```powershell
& $py scripts/package-windows.py $b --release --odbl-review "$d/odbl-review.json" --dry-run
```

[Licencje w wydaniu PC (§5)](../12_DYSTRYBUCJA_PC.md#5-licencje-zasobów-w-buildzie) · [Decyzja o KNAV i BDOT10k](../adr/0356-knav-zrodla-osm-bdot10k.md) · [Rejestr licencji](../LICENSES.md)
