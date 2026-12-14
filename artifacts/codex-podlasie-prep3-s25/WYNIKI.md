# Podlasie 81–160 • codex-podlasie-prep3-s25

**77/80 dopuszczonych do stagingu offline po zwolnieniu miejsca.** Numeracja z katalogu zadań karty3, bbox z plan.csv po ID. Rezerwacja ADR poniżej, bez tworzenia pustych dokumentów.

## Stan i dowody

- Rejestr całej serii 80 → 160. Dla tej partii 0 → 80 indeksów, 160 manifestów rastrów, 80 sources.authored.json. PRG obejmuje 30 powiatów, dla 17 użytych zweryfikowano BDOT10k GPKG i LoD1/LoD2. Na 107 i 110 dodatkowy 2805, na 136 dodatkowy 1426. OSM Geofabrik Podlaskie, © OpenStreetMap contributors, ODbL. Kompletność OSM poza województwem UNVERIFIED. Dane GUGiK, atrybucje i status licencji w manifestach.
- NMT PL-EVRF2007-NH 1 m z buforem 32 m, 4 464 769 węzłów na kartę, 78/80 pełnych. Rocznik 2025 z wyjątkami 124–125 (2024), 126 (2018, XYZ do ASC bez interpolacji), 137 (2022). Orto RGB 2024 0,25 m, 67 108 864 piksele na kartę, 80/80 pełnych według masek.
- coverage.csv zawiera wszystkie pomiary. W surowym audit.log odziedziczony licznik prep2 był przesunięty o 60 kart i ADR. Skorygowano w CSV po weryfikacji wszystkich ID z cards.csv i w audit.py. stage.csv zawiera 77 pozytywnych kontroli -CheckOnly. pytest.log obejmuje 82 zaliczone testy z czterech zestawów budżetowych i rejestru.
- 510 plików wejściowych i 4 konwersje, 19 277 267 938 B. Kontrola C: przed każdym plikiem w download.log, minimum 97 599 307 776 B podczas pobierania. Po audycie poniżej 40 GiB, ostatni odczyt przed raportem 9 229 135 872 B. Wstrzymano pobieranie i kopiowanie pakietów. Cache tylko w worktree, zachować do przekazania:
  
  C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-podlasie-prep3-s25\artifacts\codex-podlasie-prep3-s25\cache

## Dalsze kroki

Po zapewnieniu 40 GiB zapasu ponad rozmiar stagingu uruchomić w docelowym wtórnym worktree z tymi commitami:

    pwsh scripts/stage-podlasie.ps1 -Region podlaskie-065-099 -CacheRoot "C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-podlasie-prep3-s25\artifacts\codex-podlasie-prep3-s25\cache" -DetachDerived

86 i 87 wymagają uzupełnienia z GRID1 EVRF i ponownego audytu. Na 142 kontrola PRG/BDOT zgłasza 7435 m² poza obrysem, zweryfikować granicę przed przypięciem OSM. Po kontroli przenieść zatwierdzone wiersze z blocked81-160.csv do coverage.csv i odświeżyć sources.authored.json. Nie wykonano stagingu fizycznego, ingestu, build_world, Unity ani visual-qa/PNG. Nie zmieniano wspólnych danych.

Zmiany w tools/worldgen/regions.py, tests/gis/test_podlasie_registry.py, Data/Admin, Data/Plans/podlasie-s25, Data/Regions, Data/SourceManifests, scripts/stage-podlasie.ps1 i STATUS.md. Commity 4e48d9cd5, a25d314b2, 427bbe0c9.

## Rezerwacja ADR i gotowość po zwolnieniu miejsca

|Karta|ADR|Region|Powiaty|NMT / orto (pliki)|Status|
|---:|---:|---|---|---:|---|
|81|0466|podlaskie-065-099|2062 2007|4 / 4|Gotowy offline|
|82|0467|podlaskie-064-099|2062|4 / 4|Gotowy offline|
|83|0468|podlaskie-064-098|2062 2007|4 / 4|Gotowy offline|
|84|0469|podlaskie-064-100|2062 2007|4 / 4|Gotowy offline|
|85|0470|podlaskie-065-100|2007 2062|4 / 4|Gotowy offline|
|86|0471|podlaskie-090-151|2063|4 / 4|Braki NMT (1)|
|87|0472|podlaskie-090-150|2063|4 / 4|Braki NMT (19)|
|88|0473|podlaskie-089-151|2063|4 / 4|Gotowy offline|
|89|0474|podlaskie-089-150|2063|4 / 4|Gotowy offline|
|90|0475|podlaskie-090-152|2063|4 / 4|Gotowy offline|
|91|0476|podlaskie-092-137|2001|4 / 4|Gotowy offline|
|92|0477|podlaskie-092-136|2001|4 / 4|Gotowy offline|
|93|0478|podlaskie-093-137|2001|4 / 4|Gotowy offline|
|94|0479|podlaskie-091-137|2001|4 / 4|Gotowy offline|
|95|0480|podlaskie-093-136|2001|4 / 4|Gotowy offline|
|96|0481|podlaskie-102-079|2003|4 / 4|Gotowy offline|
|97|0482|podlaskie-102-078|2003|4 / 4|Gotowy offline|
|98|0483|podlaskie-103-079|2003|4 / 4|Gotowy offline|
|99|0484|podlaskie-103-078|2003|4 / 4|Gotowy offline|
|100|0485|podlaskie-115-078|2005|4 / 4|Gotowy offline|
|101|0486|podlaskie-115-079|2005|4 / 4|Gotowy offline|
|102|0487|podlaskie-115-077|2005|4 / 3|Gotowy offline|
|103|0488|podlaskie-116-079|2005|4 / 4|Gotowy offline|
|104|0489|podlaskie-071-089|2014|4 / 4|Gotowy offline|
|105|0490|podlaskie-071-088|2014|4 / 4|Gotowy offline|
|106|0491|podlaskie-070-088|2014|4 / 4|Gotowy offline|
|107|0492|podlaskie-076-126|2004 2805|4 / 4|Gotowy offline|
|108|0493|podlaskie-075-125|2004|4 / 4|Gotowy offline|
|109|0494|podlaskie-076-124|2004|4 / 4|Gotowy offline|
|110|0495|podlaskie-075-126|2004 2805|4 / 4|Gotowy offline|
|111|0496|podlaskie-111-114|2011|4 / 4|Gotowy offline|
|112|0497|podlaskie-111-113|2011|3 / 2|Gotowy offline|
|113|0498|podlaskie-110-113|2011|3 / 3|Gotowy offline|
|114|0499|podlaskie-111-115|2011|4 / 4|Gotowy offline|
|115|0500|podlaskie-092-059|2010|4 / 4|Gotowy offline|
|116|0501|podlaskie-093-061|2010|4 / 4|Gotowy offline|
|117|0502|podlaskie-091-060|2010|4 / 4|Gotowy offline|
|118|0503|podlaskie-087-112|2008|4 / 4|Gotowy offline|
|119|0504|podlaskie-089-112|2008|4 / 4|Gotowy offline|
|120|0505|podlaskie-089-113|2008|4 / 4|Gotowy offline|
|121|0506|podlaskie-059-112|2006|4 / 4|Gotowy offline|
|122|0507|podlaskie-060-112|2006|4 / 4|Gotowy offline|
|123|0508|podlaskie-059-111|2006|4 / 4|Gotowy offline|
|124|0509|podlaskie-103-152|2009|4 / 4|Gotowy offline|
|125|0510|podlaskie-102-152|2009|4 / 4|Gotowy offline|
|126|0511|podlaskie-103-151|2009|4 / 4|Gotowy offline|
|127|0512|podlaskie-079-086|2013|4 / 4|Gotowy offline|
|128|0513|podlaskie-080-086|2013|4 / 4|Gotowy offline|
|129|0514|podlaskie-080-085|2013|4 / 4|Gotowy offline|
|130|0515|podlaskie-091-077|2003|4 / 4|Gotowy offline|
|131|0516|podlaskie-094-099|2002|4 / 4|Gotowy offline|
|132|0517|podlaskie-094-098|2002|4 / 4|Gotowy offline|
|133|0518|podlaskie-080-073|2013|4 / 4|Gotowy offline|
|134|0519|podlaskie-103-108|2002|3 / 3|Gotowy offline|
|135|0520|podlaskie-104-127|2011|4 / 4|Gotowy offline|
|136|0521|podlaskie-086-058|2010 1426|4 / 4|Gotowy offline|
|137|0522|podlaskie-085-118|2008|4 / 4|Gotowy offline|
|138|0523|podlaskie-101-117|2011|4 / 3|Gotowy offline|
|139|0524|podlaskie-072-105|2007|4 / 4|Gotowy offline|
|140|0525|podlaskie-107-069|2005|4 / 4|Gotowy offline|
|141|0526|podlaskie-098-115|2011|4 / 4|Gotowy offline|
|142|0527|podlaskie-120-107|2011|4 / 4|Blokada PRG|
|143|0528|podlaskie-091-091|2002|4 / 4|Gotowy offline|
|144|0529|podlaskie-091-090|2002|4 / 4|Gotowy offline|
|145|0530|podlaskie-106-132|2001|2 / 2|Gotowy offline|
|146|0531|podlaskie-115-094|2002|2 / 2|Gotowy offline|
|147|0532|podlaskie-113-087|2005|3 / 3|Gotowy offline|
|148|0533|podlaskie-058-102|2007|4 / 4|Gotowy offline|
|149|0534|podlaskie-083-130|2004|4 / 4|Gotowy offline|
|150|0535|podlaskie-067-110|2006|4 / 4|Gotowy offline|
|151|0536|podlaskie-097-122|2011|4 / 4|Gotowy offline|
|152|0537|podlaskie-106-104|2002|4 / 4|Gotowy offline|
|153|0538|podlaskie-070-120|2004|4 / 4|Gotowy offline|
|154|0539|podlaskie-096-128|2001 2011|2 / 2|Gotowy offline|
|155|0540|podlaskie-101-102|2002|4 / 4|Gotowy offline|
|156|0541|podlaskie-107-093|2002|4 / 4|Gotowy offline|
|157|0542|podlaskie-107-094|2002|4 / 4|Gotowy offline|
|158|0543|podlaskie-065-101|2007 2062|4 / 4|Gotowy offline|
|159|0544|podlaskie-075-101|2007|4 / 4|Gotowy offline|
|160|0545|podlaskie-084-099|2002|2 / 2|Gotowy offline|
