# codex-seam-service-road-s25

- Fale 15/16 zgłaszają koniec łańcucha w Knyszyńskiej. Porosły wykluczają ten way filtrem autorskim z powodu konfliktu zapór opisanego w ADR 0292.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m tools.worldgen.qa.seams --tiles bialystok-knyszynska,bialystok-porosly`

- OSM przecina szew E 771895,712 / N 595199,000. Zmierzone odcinki N/S to 4,122 / 29,913 m. Przywrócenie wyłącznie tego way i przesunięcie jego zapory z 23,930 do 16 m daje w modelu odstęp 7,789 m od najbliższej zapory (wcześniej 0 m).
- Zapisano nadpisanie ADR 0295, zdjęto wykluczenie ADR 0292 dla dojazdu i dodano test regresji na geometrii OSM. Grafy oraz kafle nadal z ostatniej fali.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_seam_service_road_s25.py`

- Audyt zapisanych grafów dał 27 dróg, 0 FAIL, 1 UWAGA i 9 PRZEJŚCIE. Obejrzano plan PNG na ortofoto GUGiK z zapisanym wariantem oraz proponowanym położeniem zapory. Uzupełniono ADR 0292.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-seam-service-road-s25/audit-candidate.py`

- OSM potwierdza wspólny węzeł 10743238068. Przywrócenie dojazdu dzieli drogę 245695246 w Porosłach i zmienia położenie jej zapory. Skorygowano reprodukcję, która pierwotnie używała niedzielonej drogi. Poprawiony test regresji przeszedł (1 passed).
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-seam-service-road-s25/audit-candidate.py`

- Bramki 0221 / 0238 / world v31 / hero bridge: 7 / 27 / 21 / 7 zaliczonych. Dotychczasowe testy szwów: 157 zaliczonych, 2 pominięte (starsze GLB dk65-10 i dk65-11). Skorygowana regresja: 1 zaliczony w osobnym przebiegu.
- Następny krok: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-seam-service-road-s25/audit-candidate.py`

- Audyt zapisanych grafów / kandydacki: 27 / 27 dróg, 0 / 0 FAIL, 1 / 0 UWAGA, 9 / 10 PRZEJŚCIE. Przejście osi dojazdu obejmuje po 4,1 m w każdym kaflu. Raport i dowody w katalogu artifacts/codex-seam-service-road-s25.
- Następny krok lidera (po zajęciu slotu heavy): `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/build_region.py --region bialystok-porosly`, następnie przebudowa świata, import obu kafli i kontrola High clear/overcast.
