# Etap 3 DK65 N · wynik dla właściciela

Gałąź `codex-etap3-plan-s25`, wersja sprawdzona testami `3d540182c`. Plan obejmuje 34,665 km od zachodniego szwu Moniek przez zjazd na Goniądz (DW670) do Ełckiej w Grajewie. Pilot do końca kafla za Kanałem Rudzkim obejmuje 12,73 km i 9 kafli.

| Miara | Przed | Po |
|---|---:|---:|
| Definicje regionów w repozytorium | 68 | 91 |
| Kafle / szwy osi rozpisane w etapie 3 | 0 / 0 | 23 / 23 |
| Arkusze NMT / ortofoto do pozyskania (unikalne) | bez wykazu etapu | 42 / 42 |

[Plan i kolejność odbioru](../../Data/Plans/d67-etap3/PLAN.md) obejmują arkusze, pokrycie, paczki powiatowe, szwy, kolejkę i HGV. Pozostałe zmiany to 23 pary region.yaml/route_endpoints.json, rejestr regions.py, zestaw build_regions.d67-etap3.json, test_d67_etap3.py, STATUS.md oraz skrypty i logi dowodowe.
Na 414 odcinkach osi OSM podaje 10 t/oś. W polach maxweight/maxheight/hgv brak wpisów. Trzy propozycje zleceń wymagają sprawdzenia bram, oznakowania i nawrotu zestawu.
**81 testów przeszło**, w tym etapy 1 i 3 oraz wszystkie cztery wskazane zestawy budżetowe. [Log pytest](testy.txt)
**Przed generacją** rozszerzyć PRG (14 rdzeni i 17 pierścieni poza wycinkiem), przeliczyć TERYT, rozszerzyć okno ekstrakcji OSM i zweryfikować arkusze oraz paczki 2004. Obecny wycinek uniemożliwia spełnienie globalnej bramki pokrycia ADR 0219. [Pomiar PRG](prg.txt)
Praca była offline. Pobieranie, Unity, build_world, import i oględziny PNG High clear/overcast pozostają do fazy wykonawczej po pomiarach #11. FPS, rzędne szwów i przejezdność pozostają UNVERIFIED.
Następny krok lidera po udzieleniu zgody na pobranie danych: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/powiaty.py --fetch --aoi 724643 575000 800000 651623` (uwzględnić także zasięg pozostałych etapów przed wspólną aktualizacją). Do przeglądu zmian: `git diff 60e780789^..codex-etap3-plan-s25 --stat`.
