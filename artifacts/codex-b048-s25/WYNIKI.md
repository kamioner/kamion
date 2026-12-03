# B-048 · Dojlidy i rejon Putry

**Wynik.** B-048 jest już wdrożone. Gałąź `codex-b048-s25`, baza audytu `5df6d5e67`. Wiersz 254 `docs/owner/BACKLOG-S21.md` i `HANDOVER.md:171` wskazują scalenie ADR 0188 (`5a5ee9166`) oraz regenerację Dojlid i regionu C (`80345541c`). Poprawka obrzeży DDR `0d53b08e3` także jest w historii gałęzi. Źródła terenowe to recenzje `REVIEW-2026-11-13-s19-0179.md` oraz `REVIEW-2026-11-14-s20-cloud-m65.md` w `docs/reports/`.

**Kod i kryterium M65.** `tools/worldgen/streetscape/cycleways.py` używa ciepłoszarego asfaltu DDR w Dojlidach i wskazuje 11 zweryfikowanych czerwonych odcinków OSM w rejonie Putry i Andersa. `tools/worldgen/roads/markings.py` emituje białe oznakowanie P-11 i przydziela osobny czerwony podkład zweryfikowanym węzłom. Przy Kuronia 3 (P11-001) szara DDR styka się ze zjazdem z kostki. Przy Dywizjonu 303 (P11-056, węzeł `5825973689`) czerwony podkład odpowiada M65. Przy Mickiewicza/Kuronia (P11-063) obowiązuje białe oznakowanie bez czerwonego pola. `artifacts/codex-ddr-edge-fix-s25/WYNIKI.md` dokumentuje domknięcie szczeliny obrzeża 0,160 → 0,000 m w reprodukcji.

**Liczby z wersjonowanych `roads_qa.json` i `streetscape_qa.json`.** Kolejność to stan przed scaleniem ADR 0188 (`5a5ee9166^1`) → regen4 (`80345541c`) → baza audytu (`5df6d5e67`).

| Kafel | Licznik P-11 | Licznik czerwonych pól P-11 | Szary asfalt DDR (m²) | Czerwonobrązowy asfalt DDR (m²) |
| --- | ---: | ---: | ---: | ---: |
| `bialystok-dojlidy` | 6 → 18 → 20 | brak pola licznika → 9 → 8 | brak pola licznika → 16 230 → 15 037 | brak wpisu we wszystkich trzech eksportach |
| `bialystok-industrial-c` | 6 → 24 → 24 | brak pola licznika → 13 → 13 | brak pola licznika → 7 546 → 7 250 | brak pola licznika → 4 253 → 4 095 |

**Dowody wizualne.** Obejrzane PNG pochodzą z archiwum `codex-redo-runner-s25/runs/build12-redo/vqa`. W planszach lewa kolumna pokazuje stan przed redo #12, prawa po redo. Górny rząd to High clear, dolny High overcast. Oba stany zawierają ADR 0188. Starsze zestawienia pochodzą z `dojbld-0185/cmp` i pokazują wcześniejsze wersje bez wydzielonej szarej DDR w P11-001 i bez widocznego czerwonego pola w P11-056. Oryginalny lokalny katalog renderów r4 wskazany w ADR 0188 był niedostępny.

| Kadr | Starsze wersje przed ADR 0188 | High clear i overcast, przed i po redo #12 |
| --- | --- | --- |
| Kuronia 3 | [PNG](P11-001-przed-0188.png) | [PNG](photo-P11-001.png) |
| Dywizjonu 303 | [PNG](P11-056-przed-0188.png) | [PNG](photo-P11-056.png) · [detal pola P-11](P11-056-detal.png) |
| Mickiewicza/Kuronia | — | [PNG](photo-P11-063.png) |
| Rondo Putry | — | [PNG](putry-above.png) |

**Testy.** 170 zaliczonych w 72,95 s przez `wgpy.cmd`. Zestaw obejmuje ADR 0188, oznakowanie PL, nawierzchnie 0237 i wszystkie cztery wskazane bramki budżetowe. [Log](pytest.log)

**Zmienione pliki.** `STATUS.md` i `artifacts/codex-b048-s25/WYNIKI.md`. Plansze PNG i log są dowodami lokalnymi oraz w centralnym katalogu zadania. Audyt odbył się bez uruchamiania Unity, importu, przebudowy kafli i tworzenia zasobów. Odbiór w opublikowanym playerze #12 pozostaje `UNVERIFIED`.

**Dla lidera.** Lista dodatkowych kafli do odświeżenia jest pusta. Przy odbiorze #12 porównać `bialystok-dojlidy` (P11-001, 056, 063) i `bialystok-industrial-c` (`putry-above` oraz zbliżenie P-11 na rondzie) w High clear i overcast. Jeżeli potrzebny jest powtórny render, w projekcie integracji zająć slot poleceniem `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b048-review`, uruchomić `pwsh scripts/visual-qa.ps1 -Scene World_bialystok-dojlidy -Tier High -Lighting clear`, powtórzyć dla `overcast` i `World_bialystok-industrial-c`, a po zakończeniu zwolnić slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner b048-review`.
