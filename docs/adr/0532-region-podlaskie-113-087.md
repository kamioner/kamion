# ADR 0532 — Narew, podlaskie-113-087

Status proponowany. Etap 2, karta 147, plan 658. Kontynuacja ADR 0166 i 0203.

## Decyzja do zatwierdzenia

Proponowany przejazd kontrolny DW685 od S do W, z kontrolą powrotną. Wlot wybiera lider. Punkty na granicy wyznacza przecięcie osi OSM z bbox EPSG:2180 [803595,568575,805643,570623]. S (805608.053,568575) way 704932331 do 113-086, W (803595,569580.843) way 26970194 do 112-087. Brak DW685 na E (114-087) i N (113-088). Końce trasy przypiąć po weryfikacji grafu.

W podlaskie-261108 dziesięć odcinków secondary tworzy linię 2316,978 m. W obu kierunkach brak jawnego zakazu HGV i jednokierunkowości na tych odcinkach. OSM podaje na krańcach maxspeed:hgv=70, na środkowych odcinkach maxspeed=50. Budowa 796286392 oddalona od osi o 53,298 m. Nie prowadzić przez nią trasy. Znaki, ograniczenia relacyjne po odświeżeniu i przejezdność w grze UNVERIFIED.

## Punkty odbioru

Kotwica (804619,569599,138.29), PL-EVRF2007-NH. NMT 2025 i orto 2024 z przypiętych manifestów. BDOT10k 2005 oznacza powiat. Na orto w centrum widać skwer przy skręcie z Bielskiej i zróżnicowaną odległość domów od jezdni. Nie przenosić tej zabudowy na całą DW685. Na terenie przemysłowym obrysy hal otaczają otwarty plac składowy, zachować go bez dodatkowej pierzei. Bez ręcznej zmiany obrysów. Sprawdzić Żeromskiego i Białowieską z obu stron po generacji.

Źródła: GUGiK BDOT10k, NMT i ORTO, Geofabrik © OpenStreetMap contributors ODbL. Dowody w artifacts/tile-podlaskie-113-087-s25.

## Kontrola po generacji 18.12

Trasa S→W służy wyłącznie do QA do czasu uzgodnienia wlotu. Obie orientacje mają po 37 węzłów, odświeżony PBF zwrócił 0 relacji zakazu. Nie potwierdza to stanu oznakowania w terenie.

Odbiór przejazdu zablokowany. W High na S→W brak powierzchni w 9 próbkach, na osobno wyeksportowanym W→S w 14 (w tym 2 za bbox), kontakt z collision_curb na 1772–1774 m W→S. Orto pokazuje ciągłą jezdnię. Węzły 11466980349, 11466980351 i 11877515027 tworzą jeden obrys z samoprzecięciem. Łącznik residential ma 14,902 m, poniżej progu 15 m dla cluster: separate. Próby lokalne curb_radius 3–10 oraz 12 m (WORKING_VALUE) nie dały poprawnego wielokąta. Zachować geometrię źródłową. Lider powinien sprawdzić rozdzielenie bocznego węzła w generatorze i powtórzyć test obu pasów przed integracją. Dowody cross.png, fit.log, split.log, sweep.log i return_sweep.log.
