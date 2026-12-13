Sprawdzono rejestr 2048 × 2048 m i źródła. Brak pliku ADR 0362 w tej gałęzi, obowiązuje karta.
Następnie: Get-Content Data/SourceManifests/wave-offline-orto-bialystok-dojlidy-kolonia.json
OSM 888 rekordów, mozaika GUGiK 8192² lokalnie.
Następnie: & 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' research/refs-bialystok-dojlidy-kolonia/photos.py
Obejrzano 34 zdjęcia i 9 wycinków ORTO. KartaView i Panoramax bez trafień w trzech próbach.
Następnie: Import-Csv research/refs-bialystok-dojlidy-kolonia/manifest.csv | Group-Object okolica
Porównano 7 osi, 3 bramy, 77 testów zielonych.
Następnie: & 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B research/refs-bialystok-dojlidy-kolonia/check.py
Raport i 18 kamer gotowe. 34 unikalne sumy sprawdzone.
Następnie: Get-Content artifacts/research-bialystok-dojlidy-kolonia-s25/WYNIKI.md
