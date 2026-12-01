# Przegląd właściciela przed wydaniem buildu #11

Build: `kamion-0.1.0-11a8220e84-regions`. Osoba odbierająca: __________  Data: __________  Decyzja: __________  Dowody / uzasadnienie: __________

## Przygotowanie

W PowerShellu, z katalogu tego worktree, wykonaj poniższe polecenia. Wybierz nowy katalog na każdy przebieg. Generator odczytuje player i migawkę Assets, sprawdza ich powiązanie i odtwarza ofertę tym samym kodem co pakowarka.

```powershell
$b = '../regen-wave-18-s25/artifacts/win/kamion-0.1.0-11a8220e84-regions'
$d = 'artifacts/codex-odbl-review-prep-s25/odbior'
$py = 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
& $py scripts/prepare-odbl-review.py $b $d
```

## Co sprawdzić

- [ ] Otwórz końcową paczkę Windows. W katalogu obok gry znajdź `kamion-nav-odbl.zip` i `THIRD_PARTY_NOTICES.txt`. Porównaj oba pliki z kopiami z katalogu odbioru (PowerShell: `Get-FileHash <plik>`). Pole `odblZipSha256` dotyczy wewnętrznego ZIP-a nawigacji. Pole `contentSha256` dotyczy danych playera z `build-id.json`.
- [ ] Otwórz ZIP nawigacji. Sprawdź manifest, opis formatów, tekst ODbL i wykaz plików. Dla regionów tego wydania sprawdź drogi, obrysy OSM, trasę startową, grafy KRTG i JSON. Oceń też zależności grafów, pozostałe warstwy świata i trasę zapisaną w scenie (`WorldRoute`). Zapisz, dlaczego oferta obejmuje cały wymagany zakres. To podstawa pola `derivativeScopeReviewed`.
- [ ] Otwórz notices i ekran „Informacje” w uruchomionym playerze #11. Zapisz identyfikator buildu i zrzut ekranu. W obu miejscach odszukaj „© OpenStreetMap contributors”, ODbL 1.0, odsyłacz do licencji i nazwę dołączonego ZIP-a. Sprawdź czytelność i możliwość odnalezienia pliku według tej informacji.
- [ ] W obu miejscach sprawdź pełną nazwę Głównego Urzędu Geodezji i Kartografii, Geoportal oraz wskazanie NMT, ortofotomapy i BDOT10k. Przy modelach LoD1/LoD2 sprawdź CC BY 4.0, adres licencji i opis przetworzenia.
- [ ] **R-P1-1**. W manifeście KNAV sprawdź źródła rekordów: eksport zachowuje OSM i rekordy mieszane, pomija samodzielne obrysy BDOT10k. Ustal i zapisz podstawę udostępnienia mieszanych danych OSM/GUGiK w tej bazie oraz wnioski dla KRTG, scen i LoD. Samo bezpłatne pobranie danych GUGiK nie rozstrzyga warunków dalszego udostępnienia. Dopóki ocena jest otwarta, pozostaw `mixedDataReviewed` na `false`.
- [ ] Sprawdź z perspektywy odbiorcy, czy może bezpłatnie i bez ograniczeń dostać dokładnie ten ZIP. Przy ograniczonym kanale sprawdź osobny bezpłatny dostęp, hash pobranego pliku i odnośnik w notach wydania. Zapisz sposób dostępu jako podstawę `freeUnrestrictedAccess`.

## Zapis decyzji

§5 dokumentu dystrybucji i funkcja `verify_release_review` nie wskazują obowiązkowego sygnatariusza. Jako właściciel wpisz powyżej, kto faktycznie odebrał wydanie i na jakich dowodach oparł decyzję. Pakowarka nie uwierzytelnia osoby ani podpisu.

Po odbiorze skopiuj `odbl-review.draft.json` do `odbl-review.json`. Format to obiekt JSON w UTF-8 (BOM dopuszczalny), z dwoma identycznymi jak w szkicu ciągami SHA-256 i trzema wartościami logicznymi. Ustaw każde pole na `true` dopiero po potwierdzeniu odpowiedniego punktu. Tekst `"true"` ani liczba `1` nie przejdą kontroli. Zmiana któregokolwiek hasha wymaga ponownego odbioru. Ostatnie sprawdzenie lokalne:

```powershell
& $py scripts/package-windows.py $b --release --odbl-review "$d/odbl-review.json" --dry-run
```

Źródła projektu: [dystrybucja PC §5](../12_DYSTRYBUCJA_PC.md), [decyzja o KNAV i BDOT10k](../adr/0356-knav-zrodla-osm-bdot10k.md), [rejestr licencji](../LICENSES.md).
