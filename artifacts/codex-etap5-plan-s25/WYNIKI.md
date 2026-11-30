# Etap 5 DK8 N · wyniki dla właściciela

Gałąź codex-etap5-plan-s25. Od szwu dk8-korycin-01 przez Korycin do rozjazdu DW671 wyznaczono 27,103 km osi OSM. Dłuższy wariant obejmuje most nad Kumiałką oraz obie odnogi DW671.
Definicje nowych kafli 0 → 17, szwy przejazdowe 0 → 17 (w tym wejściowy), wygenerowane sceny 0 → 0. Zmiany obejmują Data/Regions/dk8-korycin-02…18, tools/worldgen/regions.py, Data/build_regions.d67-etap5.json, Data/Plans/d67-etap5, tests/gis/test_d67_etap5.py, STATUS.md oraz dowody w katalogu zadania.
Lista pozyskania obejmuje po 31 brakujących godeł NMT i ORTO oraz BDOT10k, LoD1 i LoD2 dla powiatu 2011. Przeliczono sześć sum SHA-256 plików z cache. Wszystkie rdzenie mieszczą się w oknie ekstrakcji OSM.
W pasie 300 m stwierdzono 43 wpisy HGV. Dwa lokalne skręty mają limity masy 10 i 8 t. Zlecenia zaplanowano dla doków bazy C, magazynu OSM 1246216306 i zaplecza gastronomii OSM 12544025166. Bramy i manewry zestawu wymagają odbioru.
Etap 3 DK65 N leży co najmniej 20,48 km od granic etapu 5. Etap 6 wymaga wyznaczenia łącznika po DW671. Bezpośredniego szwu nie ma.
Testy etapu i cztery wymagane zestawy GIS przeszły razem: 84 zaliczone. Dowód w testy-gis.txt. Szczegóły danych, szwów i punktów zleceń w Data/Plans/d67-etap5/PLAN.md i tabelach CSV.
Bez pobrań, Unity, build_world i renderów High clear/overcast. Wyniki jazdy, FPS i styki po imporcie pozostają UNVERIFIED.
Następny krok lidera po pomiarach #11: zatwierdzić i uzupełnić brakujące dane pilota 02–03 według listy poniżej. Następnie wykonać odbiór obu kierunków na pierwszym szwie.

~~~powershell
Import-Csv Data/Plans/d67-etap5/arkusze.csv | Where-Object { $_.region -in 'dk8-korycin-02','dk8-korycin-03' -and $_.status -eq 'DO_POZYSKANIA' } | Select-Object produkt,godło_1_5000 -Unique
~~~
