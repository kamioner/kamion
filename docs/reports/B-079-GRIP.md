# B-079 — przyczepność i hamowanie na mokrym

## Nastawy i źródła

`sμ` i `sRR` to mnożniki szczytowej przyczepności opony i oporu toczenia względem suchego asfaltu. Kolumny μ i Crr są iloczynami nastaw DrivingLab i wartości nominalnych opony ciągnika 315/80 R22.5 (0,80 i 0,0055). Stanowią parametry wejściowe modelu przed korektą obciążenia i obliczeniem sił podczas poślizgu.

| Nawierzchnia | Runner sμ / sRR | DrivingLab sμ / sRR | DrivingLab μ / Crr | Status nastawy i źródło porównawcze |
|---|---:|---:|---:|---|
| Asfalt suchy | 1,00 / 1,00 | 1,00 / 1,00 | 0,800 / 0,00550 | Punkt odniesienia modelu, `WORKING_VALUE`. |
| Asfalt mokry | 0,625 / 1,05 | 0,625 / 1,05 | 0,500 / 0,005775 | `WORKING_VALUE`, dane projektu i scenariusz mokry. |
| Kostka | 0,90 / 1,20 | 0,85 / 1,30 | 0,680 / 0,00715 | `WORKING_VALUE`, kalibracja ciężarowa `UNVERIFIED`. Próby granitu po polerowaniu używają m.in. wahadła brytyjskiego. Kostka, spoiny i stan powierzchni wymagają własnej próby pełnowymiarowej. [Badanie mikrotekstury i poślizgu granitu](https://www.sciencedirect.com/science/article/pii/S0043164814001926) |
| Żwir | 0,75 / 1,60 | 0,70 / 3,00 | 0,560 / 0,01650 | `WORKING_VALUE`, kalibracja ciężarowa `UNVERIFIED`. Raport hamowania pojazdów kopalnianych podaje 0,60–0,67 g po korekcie spadku w wybranych próbach poślizgu na suchym, zagęszczonym kruszywie. [Pomiary archiwalne CDC, s. 123 raportu](https://stacks.cdc.gov/view/cdc/234446/cdc_234446_DS1.pdf#page=126) |
| Trawa | 0,60 / 2,20 | 0,55 / 5,00 | 0,440 / 0,02750 | `WORKING_VALUE`, kalibracja ciężarowa `UNVERIFIED`. Dla auta osobowego w próbie z zablokowanymi kołami od 40 km/h zmierzono 0,21–0,38 na sucho i 0,17–0,24 na mokro, zależnie od roślinności. [Cenek, Jamieson i McLarin, tab. 4](https://saferroadsconference.com/wp-content/uploads/2016/05/Peter-Cenek-Frictional-Characteristics-Roadside-Grass-Types.pdf#page=6) |
| Żwir luzem na wyspie | Próba `lab_grass` jako zastępnik | 0,55 / 5,00 przez `Grass` | 0,440 / 0,02750 | Klasa zastępcza wg ADR 0082, `WORKING_VALUE`. Własna para dla płytkiej warstwy żwiru oraz opór toczenia w tej lokalizacji `UNVERIFIED`. [Próby Jehu i Lakera, RRL LR 264](https://trid.trb.org/View/108974) |

### Żwir luzem

`ring-centre` w `bialystok-industrial-c` ma `fill: gravel`. `plantings.py` eksportuje kolizję jako `collision_grass`, a importer przypisuje klasę `Grass`. Próba `grass_lab` reprezentuje ten sam zestaw współczynników na płaskiej płycie. Geometria kopca i obrzeża wyspy wymaga osobnego przejazdu. Zagęszczona droga żwirowa i cienka warstwa luźnego kruszywa mają różne warunki kontaktu. Głębokie łoża ratunkowe z LR 264 (45,7 cm, 0,45–0,60 g bez hamulca przy 48 km/h dla badanych kruszyw) pokazują wpływ składu i kształtu ziarna. Do wyznaczenia Crr wyspy potrzebny jest osobny wybieg z udokumentowaną grubością i zagęszczeniem oraz korektą nachylenia. Pomiary wybiegu i hamowania opony ciężarowej są `UNVERIFIED`. [Próby Jehu i Lakera, RRL LR 264](https://trid.trb.org/View/108974)

## Próby offline

Punkt wyjścia to `brake_80_0_wet_noabs_comb.json`: płasko, 80 km/h w chwili inicjalizacji, bieg 11, 0,5 s wybiegu, pełny hamulec, dt 0,01 s i 4 podkroki. Kierowca testowy wykonuje skrypt `timeline` ze stałym położeniem kierownicy. Drugi przebieg w tej samej konfiguracji uruchamia fazę hamowania `StraightRunPilot` po wybiegu, z jego korektą toru. Próby powtórzono dla solo, pustego zestawu i 40 t, z ABS wyłączonym lub włączonym jednocześnie w ciągniku i naczepie. MFDD policzono między pierwszymi próbkami przy 0,8 i 0,1 prędkości wejściowej. Droga kończy się przy |v| < 0,05 m/s. Poślizg to maksimum |κ| po wszystkich końcach osi od pierwszego kroku hamowania do zatrzymania, z końcowym pikiem przy małej prędkości.

| 40 t, ABS włączony | Droga runner → DrivingLab [m] | MFDD runner → DrivingLab [m/s²] | Maks. \|κ\| runner → DrivingLab |
|---|---:|---:|---:|
| Kostka | 42,71 → 44,19 | 6,57 → 6,30 | 0,257 → 0,343 |
| Żwir | 48,72 → 51,52 | 5,56 → 5,15 | 0,347 → 0,385 |
| Trawa | 58,72 → 62,63 | 4,47 → 4,10 | 0,404 → 0,396 |

Porównanie korzysta z jednego solvera. Profil DrivingLab pochodzi bezpośrednio z `SurfaceTable`, a wynik pokazuje łączny efekt zmiany obu mnożników. Prędkość przy rozpoczęciu hamowania dla tych sześciu przebiegów wyniosła 79,46–79,79 km/h. Dla kontroli na suchym asfalcie z ABS zestaw 40 t uzyskał 41,38 m i 6,88 m/s².

| Mokry, 40 t | Wejście [km/h] | Droga kierowca / pilot [m] | MFDD kierowca / pilot [m/s²] | Maks. \|κ\| kierowca / pilot |
|---|---:|---:|---:|---:|
| ABS wyłączony | 79,81 | 82,00 / 82,00 | 3,03 / 3,03 | 1,000 / 1,000 |
| ABS włączony | 79,81 | 56,83 / 56,83 | 4,66 / 4,66 | 0,397 / 0,398 |

Bez ABS pomiary obu sterowań są równe w rozdzielczości zapisu CSV we wszystkich trzech wariantach masy. Z ABS największa różnica w drodze wyniosła 0,0001 m w eksporcie, przy 40 t. Włączenie ABS skróciło drogę zestawu 40 t o 25,16 m w tej próbie mokrej. Pasma z pierwotnego scenariusza mokrego bez ABS zachowano. Pomiary pozostałych podłoży są diagnostyczne, a ich terenowe pasma akceptacji pozostają `UNVERIFIED`.

## Odtworzenie i odbiór Win64

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tests/physics/b079_grip.py artifacts/codex-b079-grip-s25
```

Wyniki są w `pomiary.csv`, surowe prędkości, pozycje i poślizgi poszczególnych kół w `raw/*.csv`. Plansze `przed.png` i `po.png` pokazują przejście z historycznych parametrów runnera na wartości używane przez DrivingLab w tym samym runnerze. `mokry-noabs.png` i `mokry-abs.png` nakładają przebiegi obu sterowań.

Po przebudowie #12 lider zajmuje slot heavy. W Win64 uruchamia `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter StraightRunAutopilotTests`. Następnie odtwarza próbę wg wzorca `Brake_80_0_Dry_Abs` z `CombinationLabTests` na długiej płaskiej kolizji z `GroundSurface.kind = WetAsphalt` i świeżą instancją dla każdego pomiaru. Ustawia 80 km/h oraz bieg 11, zostawia 0,5 s wybiegu, w próbie pary bez ABS wyłącza `AbsEnabled` w obu członach, zachowuje EBS. Porównuje bezpośrednią komendę z `StraightRunPilot.BeginBraking` i `Step` przy dt 0,01 s, zapisując telemetrię do zatrzymania. Ten sam przebieg z ABS i klasami `Cobbles`, `Gravel`, `Grass` pozwala porównać adapter z kolumnami DrivingLab. Wygenerowane pola na placu służą do kontroli wizualnej, a pomiar wymaga jednolitej nawierzchni na całej drodze zestawu.

Pod tym samym slotem lider zachowuje kadry przed scaleniem i powtarza po scaleniu dla `clear` i `overcast`: `pwsh scripts/visual-qa.ps1 -Scene DrivingLab -BuildTarget Win64 -Pc -Tier High -Lighting <pogoda> -Cameras 'lab-surfaces,lab-straight' -OutputDir <katalog>`. Następnie ogląda PNG i zwalnia slot. Odbiór Unity `UNVERIFIED`. Lista kafli do redo z B-079 jest pusta. Przy kolejnej zmianie klasy wyspy do punktowej kontroli służy `bialystok-industrial-c` (Rondo Bieżeństwa, override `ring-centre`).
