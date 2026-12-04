# Dane i atrybucje etapów D67 1–9

Rejestr odtwarzany poleceniem `uv run --no-project python tools/licenses/stage_sources.py`.
Łączy wpisy cache, lokalne paczki powiatowe, manifesty przypięte do kafli offline oraz źródła wspólne i uzupełniające.
Numery etapów oznaczają zakres planowania i przygotowania danych. Skład builda #12 określa [plan builda](owner/BUILD-12.md).
Każdy manifest wskazuje warunki źródła i metadane plików. Godła arkuszy, adresy, daty i SHA-256 są dostępne w podlinkowanych manifestach i tabelach planów.

| Etap | Arkusze według kafla | Pliki przypięte w cache | Paczki według powiatu |
|---:|---|---|---|
| 1 | [arkusze](../Data/Plans/d67-etap1/arkusze.csv) | [cache](../Data/Plans/d67-etap1/cache.csv) | [paczki-powiatowe](../Data/Plans/d67-etap1/paczki-powiatowe.csv) |
| 2 | [arkusze](../Data/Plans/d67-etap2/arkusze.csv) | [cache](../Data/Plans/d67-etap2/cache.csv) | [paczki-powiatowe](../Data/Plans/d67-etap2/paczki-powiatowe.csv) |
| 3 | [arkusze](../Data/Plans/d67-etap3/arkusze.csv) | [cache](../Data/Plans/d67-etap3/cache.csv) | [paczki-powiatowe](../Data/Plans/d67-etap3/paczki-powiatowe.csv) |
| 4 | [arkusze](../Data/Plans/d67-etap4/arkusze.csv) | [cache](../Data/Plans/d67-etap4/cache.csv) | [paczki-powiatowe](../Data/Plans/d67-etap4/paczki-powiatowe.csv) |
| 5 | [arkusze](../Data/Plans/d67-etap5/arkusze.csv) | [cache](../Data/Plans/d67-etap5/cache.csv) | [paczki-powiatowe](../Data/Plans/d67-etap5/paczki-powiatowe.csv) |
| 6 | [arkusze](../Data/Plans/d67-etap6/arkusze.csv) | [cache](../Data/Plans/d67-etap6/cache.csv) | [paczki-powiatowe](../Data/Plans/d67-etap6/paczki-powiatowe.csv) |
| 7 | [arkusze](../Data/Plans/d67-etap7/arkusze.csv) | [cache](../Data/Plans/d67-etap7/cache.csv) | [paczki-powiatowe](../Data/Plans/d67-etap7/paczki-powiatowe.csv) |
| 8 | [arkusze](../Data/Plans/d67-etap8/arkusze.csv) | [cache](../Data/Plans/d67-etap8/cache.csv) | [paczki-powiatowe](../Data/Plans/d67-etap8/paczki-powiatowe.csv) |
| 9 | [arkusze](../Data/Plans/d67-etap9/arkusze.csv) | [cache](../Data/Plans/d67-etap9/cache.csv) | [paczki-powiatowe](../Data/Plans/d67-etap9/paczki-powiatowe.csv) |

| Manifest | Etapy | Produkt | Atrybucja |
|---|---|---|---|
| [`gugik-bdot10k-2001`](../Data/SourceManifests/gugik-bdot10k-2001.json) | 6 | BDOT10k | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-bdot10k-2002`](../Data/SourceManifests/gugik-bdot10k-2002.json) | 1, 2, 4, 5, 7, 8, 9 | BDOT10k | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-bdot10k-2004`](../Data/SourceManifests/gugik-bdot10k-2004.json) | 3, 6 | BDOT10k | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-bdot10k-2007`](../Data/SourceManifests/gugik-bdot10k-2007.json) | 8 | BDOT10k | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-bdot10k-2008`](../Data/SourceManifests/gugik-bdot10k-2008.json) | 1, 3, 5, 6, 7 | BDOT10k | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-bdot10k-2011`](../Data/SourceManifests/gugik-bdot10k-2011.json) | 5, 6, 9 | BDOT10k | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-bdot10k-2013`](../Data/SourceManifests/gugik-bdot10k-2013.json) | 1, 2, 8 | BDOT10k | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-bdot10k-2014`](../Data/SourceManifests/gugik-bdot10k-2014.json) | 8 | BDOT10k | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-bdot10k-2061`](../Data/SourceManifests/gugik-bdot10k-2061.json) | 1, 2, 4, 7, 9 | BDOT10k | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-bdot10k-2805`](../Data/SourceManifests/gugik-bdot10k-2805.json) | 3 | BDOT10k | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-lod1-2024-2001`](../Data/SourceManifests/gugik-lod1-2024-2001.json) | 6 | Budynki3D LoD1 | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl), CC BY 4.0 |
| [`gugik-lod1-2024-2002`](../Data/SourceManifests/gugik-lod1-2024-2002.json) | 1, 2, 4, 5, 7, 8, 9 | Budynki3D LoD1 | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl), CC BY 4.0 |
| [`gugik-lod1-2024-2004`](../Data/SourceManifests/gugik-lod1-2024-2004.json) | 3, 6 | Budynki3D LoD1 | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl), CC BY 4.0 |
| [`gugik-lod1-2024-2007`](../Data/SourceManifests/gugik-lod1-2024-2007.json) | 8 | Budynki3D LoD1 | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl), CC BY 4.0 |
| [`gugik-lod1-2024-2008`](../Data/SourceManifests/gugik-lod1-2024-2008.json) | 1, 3, 5, 6, 7 | Budynki3D LoD1 | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl), CC BY 4.0 |
| [`gugik-lod1-2024-2011`](../Data/SourceManifests/gugik-lod1-2024-2011.json) | 5, 6, 9 | Budynki3D LoD1 | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl), CC BY 4.0 |
| [`gugik-lod1-2024-2013`](../Data/SourceManifests/gugik-lod1-2024-2013.json) | 1, 2, 8 | Budynki3D LoD1 | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl), CC BY 4.0 |
| [`gugik-lod1-2024-2014`](../Data/SourceManifests/gugik-lod1-2024-2014.json) | 8 | Budynki3D LoD1 | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl), CC BY 4.0 |
| [`gugik-lod1-2024-2061`](../Data/SourceManifests/gugik-lod1-2024-2061.json) | 1, 2, 4, 7, 9 | Budynki3D LoD1 | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl), CC BY 4.0 |
| [`gugik-lod1-2024-2805`](../Data/SourceManifests/gugik-lod1-2024-2805.json) | 3 | Budynki3D LoD1 | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl), CC BY 4.0 |
| [`gugik-lod2-2017-2001`](../Data/SourceManifests/gugik-lod2-2017-2001.json) | 6 | Budynki3D LoD2 | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl), CC BY 4.0 |
| [`gugik-lod2-2017-2002`](../Data/SourceManifests/gugik-lod2-2017-2002.json) | 1, 2, 4, 5, 7, 8, 9 | Budynki3D LoD2 | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl), CC BY 4.0 |
| [`gugik-lod2-2017-2004`](../Data/SourceManifests/gugik-lod2-2017-2004.json) | 3, 6 | Budynki3D LoD2 | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl), CC BY 4.0 |
| [`gugik-lod2-2017-2007`](../Data/SourceManifests/gugik-lod2-2017-2007.json) | 8 | Budynki3D LoD2 | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl), CC BY 4.0 |
| [`gugik-lod2-2017-2008`](../Data/SourceManifests/gugik-lod2-2017-2008.json) | 1, 3, 5, 6, 7 | Budynki3D LoD2 | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl), CC BY 4.0 |
| [`gugik-lod2-2017-2011`](../Data/SourceManifests/gugik-lod2-2017-2011.json) | 5, 6, 9 | Budynki3D LoD2 | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl), CC BY 4.0 |
| [`gugik-lod2-2017-2013`](../Data/SourceManifests/gugik-lod2-2017-2013.json) | 1, 2, 8 | Budynki3D LoD2 | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl), CC BY 4.0 |
| [`gugik-lod2-2017-2014`](../Data/SourceManifests/gugik-lod2-2017-2014.json) | 8 | Budynki3D LoD2 | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl), CC BY 4.0 |
| [`gugik-lod2-2017-2061`](../Data/SourceManifests/gugik-lod2-2017-2061.json) | 1, 2, 4, 7, 9 | Budynki3D LoD2 | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl), CC BY 4.0 |
| [`gugik-lod2-2017-2805`](../Data/SourceManifests/gugik-lod2-2017-2805.json) | 3 | Budynki3D LoD2 | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl), CC BY 4.0 |
| [`gugik-nmpt-2025-d67-etap6`](../Data/SourceManifests/gugik-nmpt-2025-d67-etap6.json) | 6 | NMPT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-nmpt-wcs-d67-etap6`](../Data/SourceManifests/gugik-nmpt-wcs-d67-etap6.json) | 6 | NMPT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-nmpt-wcs-kron86-d67-etap6`](../Data/SourceManifests/gugik-nmpt-wcs-kron86-d67-etap6.json) | 6 | NMPT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-nmt-2022-bialystok-porosly`](../Data/SourceManifests/gugik-nmt-2022-bialystok-porosly.json) | 1 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-nmt-2022-d67-etap1`](../Data/SourceManifests/gugik-nmt-2022-d67-etap1.json) | 1, 2 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-nmt-2022-tykocin`](../Data/SourceManifests/gugik-nmt-2022-tykocin.json) | 1 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-nmt-2024-d67-etap2`](../Data/SourceManifests/gugik-nmt-2024-d67-etap2.json) | 2 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-nmt-2024-d67-etap3`](../Data/SourceManifests/gugik-nmt-2024-d67-etap3.json) | 3 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-nmt-2024-d67-etap6`](../Data/SourceManifests/gugik-nmt-2024-d67-etap6.json) | 6 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-nmt-2025-bialystok-bojary`](../Data/SourceManifests/gugik-nmt-2025-bialystok-bojary.json) | 4 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-nmt-2025-bialystok-industrial-c`](../Data/SourceManifests/gugik-nmt-2025-bialystok-industrial-c.json) | 4 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-nmt-2025-bialystok-kleeberga`](../Data/SourceManifests/gugik-nmt-2025-bialystok-kleeberga.json) | 1 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-nmt-2025-bialystok-krywlany`](../Data/SourceManifests/gugik-nmt-2025-bialystok-krywlany.json) | 1, 2 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-nmt-2025-bialystok-wygoda`](../Data/SourceManifests/gugik-nmt-2025-bialystok-wygoda.json) | 4 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-nmt-2025-d67-etap1`](../Data/SourceManifests/gugik-nmt-2025-d67-etap1.json) | 1, 2 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-nmt-2025-d67-etap2`](../Data/SourceManifests/gugik-nmt-2025-d67-etap2.json) | 2 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-nmt-2025-d67-etap3`](../Data/SourceManifests/gugik-nmt-2025-d67-etap3.json) | 3 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-nmt-2025-d67-etap4`](../Data/SourceManifests/gugik-nmt-2025-d67-etap4.json) | 4 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-nmt-2025-d67-etap5`](../Data/SourceManifests/gugik-nmt-2025-d67-etap5.json) | 5 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-nmt-2025-d67-etap6`](../Data/SourceManifests/gugik-nmt-2025-d67-etap6.json) | 6 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-nmt-2025-d67-etap7`](../Data/SourceManifests/gugik-nmt-2025-d67-etap7.json) | 7 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-nmt-2025-d67-etap8`](../Data/SourceManifests/gugik-nmt-2025-d67-etap8.json) | 8 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-nmt-2025-d67-etap9`](../Data/SourceManifests/gugik-nmt-2025-d67-etap9.json) | 9 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-nmt-2025-dk8-korycin-01`](../Data/SourceManifests/gugik-nmt-2025-dk8-korycin-01.json) | 5 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-nmt-2025-s8-04`](../Data/SourceManifests/gugik-nmt-2025-s8-04.json) | 1 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-nmt-2025-s8-05`](../Data/SourceManifests/gugik-nmt-2025-s8-05.json) | 1 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-orto-2022-rgb-0p25-bialystok-porosly`](../Data/SourceManifests/gugik-orto-2022-rgb-0p25-bialystok-porosly.json) | 1 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-orto-2022-rgb-0p25-bialystok-wygoda`](../Data/SourceManifests/gugik-orto-2022-rgb-0p25-bialystok-wygoda.json) | 4 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-orto-2024-rgb-0p25-bialystok-bojary`](../Data/SourceManifests/gugik-orto-2024-rgb-0p25-bialystok-bojary.json) | 4 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-orto-2024-rgb-0p25-bialystok-industrial-c`](../Data/SourceManifests/gugik-orto-2024-rgb-0p25-bialystok-industrial-c.json) | 4 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-orto-2024-rgb-0p25-bialystok-kleeberga`](../Data/SourceManifests/gugik-orto-2024-rgb-0p25-bialystok-kleeberga.json) | 1 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-orto-2024-rgb-0p25-d67-etap1`](../Data/SourceManifests/gugik-orto-2024-rgb-0p25-d67-etap1.json) | 1, 2 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-orto-2024-rgb-0p25-d67-etap2`](../Data/SourceManifests/gugik-orto-2024-rgb-0p25-d67-etap2.json) | 2 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-orto-2024-rgb-0p25-d67-etap3`](../Data/SourceManifests/gugik-orto-2024-rgb-0p25-d67-etap3.json) | 3, 6 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-orto-2024-rgb-0p25-d67-etap4`](../Data/SourceManifests/gugik-orto-2024-rgb-0p25-d67-etap4.json) | 4 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-orto-2024-rgb-0p25-d67-etap5`](../Data/SourceManifests/gugik-orto-2024-rgb-0p25-d67-etap5.json) | 5 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-orto-2024-rgb-0p25-d67-etap6`](../Data/SourceManifests/gugik-orto-2024-rgb-0p25-d67-etap6.json) | 6 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-orto-2024-rgb-0p25-d67-etap7`](../Data/SourceManifests/gugik-orto-2024-rgb-0p25-d67-etap7.json) | 7 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-orto-2024-rgb-0p25-d67-etap8`](../Data/SourceManifests/gugik-orto-2024-rgb-0p25-d67-etap8.json) | 8 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-orto-2024-rgb-0p25-d67-etap9`](../Data/SourceManifests/gugik-orto-2024-rgb-0p25-d67-etap9.json) | 9 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-orto-2024-rgb-0p25-dk8-korycin-01`](../Data/SourceManifests/gugik-orto-2024-rgb-0p25-dk8-korycin-01.json) | 5 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-orto-2024-rgb-0p25-s8-04`](../Data/SourceManifests/gugik-orto-2024-rgb-0p25-s8-04.json) | 1 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-orto-2024-rgb-0p25-s8-05`](../Data/SourceManifests/gugik-orto-2024-rgb-0p25-s8-05.json) | 1 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-orto-2024-rgb-0p25-tykocin`](../Data/SourceManifests/gugik-orto-2024-rgb-0p25-tykocin.json) | 1 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-orto-2025-rgb-0p25-d67-etap3`](../Data/SourceManifests/gugik-orto-2025-rgb-0p25-d67-etap3.json) | 3 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-orto-2025-rgb-0p25-d67-etap5`](../Data/SourceManifests/gugik-orto-2025-rgb-0p25-d67-etap5.json) | 5 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-orto-2025-rgb-0p25-d67-etap6`](../Data/SourceManifests/gugik-orto-2025-rgb-0p25-d67-etap6.json) | 6 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-orto-2025-rgb-0p25-monki`](../Data/SourceManifests/gugik-orto-2025-rgb-0p25-monki.json) | 3 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-prg-d67-etap9`](../Data/SourceManifests/gugik-prg-d67-etap9.json) | 9 | PRG | Źródło danych: Główny Urząd Geodezji i Kartografii |
| [`gugik-prg-grajewo-22-23`](../Data/SourceManifests/gugik-prg-grajewo-22-23.json) | 3 | PRG | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-prg-powiaty`](../Data/SourceManifests/gugik-prg-powiaty.json) | 1, 2, 3, 4, 5, 6, 7, 8, 9 | PRG | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`gugik-prg-powiaty-s8`](../Data/SourceManifests/gugik-prg-powiaty-s8.json) | 8 | PRG | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`osm-geofabrik-podlaskie`](../Data/SourceManifests/osm-geofabrik-podlaskie.json) | 1, 2, 3, 4, 5, 6, 7, 8, 9 | OpenStreetMap | © OpenStreetMap contributors |
| [`wave-offline-nmt-dk19-sokolka-01`](../Data/SourceManifests/wave-offline-nmt-dk19-sokolka-01.json) | 9 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk19-sokolka-02`](../Data/SourceManifests/wave-offline-nmt-dk19-sokolka-02.json) | 9 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk19-sokolka-03`](../Data/SourceManifests/wave-offline-nmt-dk19-sokolka-03.json) | 9 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk19-sokolka-04`](../Data/SourceManifests/wave-offline-nmt-dk19-sokolka-04.json) | 9 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk19-sokolka-05`](../Data/SourceManifests/wave-offline-nmt-dk19-sokolka-05.json) | 9 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk19-sokolka-06`](../Data/SourceManifests/wave-offline-nmt-dk19-sokolka-06.json) | 9 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk19-sokolka-07`](../Data/SourceManifests/wave-offline-nmt-dk19-sokolka-07.json) | 9 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk19-sokolka-08`](../Data/SourceManifests/wave-offline-nmt-dk19-sokolka-08.json) | 9 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk19-sokolka-09`](../Data/SourceManifests/wave-offline-nmt-dk19-sokolka-09.json) | 9 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk19-sokolka-10`](../Data/SourceManifests/wave-offline-nmt-dk19-sokolka-10.json) | 9 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk19-sokolka-11`](../Data/SourceManifests/wave-offline-nmt-dk19-sokolka-11.json) | 9 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk19-sokolka-12`](../Data/SourceManifests/wave-offline-nmt-dk19-sokolka-12.json) | 9 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk19-sokolka-13`](../Data/SourceManifests/wave-offline-nmt-dk19-sokolka-13.json) | 9 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk19-sokolka-14`](../Data/SourceManifests/wave-offline-nmt-dk19-sokolka-14.json) | 9 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk19-sokolka-15`](../Data/SourceManifests/wave-offline-nmt-dk19-sokolka-15.json) | 9 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk19-sokolka-16`](../Data/SourceManifests/wave-offline-nmt-dk19-sokolka-16.json) | 9 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk19-sokolka-17`](../Data/SourceManifests/wave-offline-nmt-dk19-sokolka-17.json) | 9 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk19-sokolka-18`](../Data/SourceManifests/wave-offline-nmt-dk19-sokolka-18.json) | 9 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk19-sokolka-19`](../Data/SourceManifests/wave-offline-nmt-dk19-sokolka-19.json) | 9 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk19-sokolka-20`](../Data/SourceManifests/wave-offline-nmt-dk19-sokolka-20.json) | 9 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk19-sokolka-21`](../Data/SourceManifests/wave-offline-nmt-dk19-sokolka-21.json) | 9 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk65-grajewo-01`](../Data/SourceManifests/wave-offline-nmt-dk65-grajewo-01.json) | 3 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk65-grajewo-02`](../Data/SourceManifests/wave-offline-nmt-dk65-grajewo-02.json) | 3 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk65-grajewo-03`](../Data/SourceManifests/wave-offline-nmt-dk65-grajewo-03.json) | 3 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk65-grajewo-04`](../Data/SourceManifests/wave-offline-nmt-dk65-grajewo-04.json) | 3 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk65-grajewo-05`](../Data/SourceManifests/wave-offline-nmt-dk65-grajewo-05.json) | 3 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk65-grajewo-06`](../Data/SourceManifests/wave-offline-nmt-dk65-grajewo-06.json) | 3 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk65-grajewo-07`](../Data/SourceManifests/wave-offline-nmt-dk65-grajewo-07.json) | 3 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk65-grajewo-08`](../Data/SourceManifests/wave-offline-nmt-dk65-grajewo-08.json) | 3 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk65-grajewo-09`](../Data/SourceManifests/wave-offline-nmt-dk65-grajewo-09.json) | 3 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk65-grajewo-10`](../Data/SourceManifests/wave-offline-nmt-dk65-grajewo-10.json) | 3 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk65-grajewo-11`](../Data/SourceManifests/wave-offline-nmt-dk65-grajewo-11.json) | 3 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk65-grajewo-12`](../Data/SourceManifests/wave-offline-nmt-dk65-grajewo-12.json) | 3 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk65-grajewo-13`](../Data/SourceManifests/wave-offline-nmt-dk65-grajewo-13.json) | 3 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk65-grajewo-14`](../Data/SourceManifests/wave-offline-nmt-dk65-grajewo-14.json) | 3 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk65-grajewo-15`](../Data/SourceManifests/wave-offline-nmt-dk65-grajewo-15.json) | 3 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk65-grajewo-16`](../Data/SourceManifests/wave-offline-nmt-dk65-grajewo-16.json) | 3 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk65-grajewo-17`](../Data/SourceManifests/wave-offline-nmt-dk65-grajewo-17.json) | 3 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk65-grajewo-18`](../Data/SourceManifests/wave-offline-nmt-dk65-grajewo-18.json) | 3 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk65-grajewo-19`](../Data/SourceManifests/wave-offline-nmt-dk65-grajewo-19.json) | 3 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk65-grajewo-20`](../Data/SourceManifests/wave-offline-nmt-dk65-grajewo-20.json) | 3 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk65-grajewo-21`](../Data/SourceManifests/wave-offline-nmt-dk65-grajewo-21.json) | 3 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk65-grajewo-22`](../Data/SourceManifests/wave-offline-nmt-dk65-grajewo-22.json) | 3 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dk65-grajewo-23`](../Data/SourceManifests/wave-offline-nmt-dk65-grajewo-23.json) | 3 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dw669-bacieczki`](../Data/SourceManifests/wave-offline-nmt-dw669-bacieczki.json) | 1 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dw669-paderewskiego`](../Data/SourceManifests/wave-offline-nmt-dw669-paderewskiego.json) | 1 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dw669-starosielce`](../Data/SourceManifests/wave-offline-nmt-dw669-starosielce.json) | 1 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dw669-wiadukt`](../Data/SourceManifests/wave-offline-nmt-dw669-wiadukt.json) | 1 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dw671-jezewo-01`](../Data/SourceManifests/wave-offline-nmt-dw671-jezewo-01.json) | 1 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dw671-jezewo-02`](../Data/SourceManifests/wave-offline-nmt-dw671-jezewo-02.json) | 1 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dw671-jezewo-03`](../Data/SourceManifests/wave-offline-nmt-dw671-jezewo-03.json) | 1 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dw678-01`](../Data/SourceManifests/wave-offline-nmt-dw678-01.json) | 2 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dw678-02`](../Data/SourceManifests/wave-offline-nmt-dw678-02.json) | 2 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dw678-03`](../Data/SourceManifests/wave-offline-nmt-dw678-03.json) | 2 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dw678-04`](../Data/SourceManifests/wave-offline-nmt-dw678-04.json) | 2 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dw678-05`](../Data/SourceManifests/wave-offline-nmt-dw678-05.json) | 2 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dw678-06`](../Data/SourceManifests/wave-offline-nmt-dw678-06.json) | 2 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dw678-07`](../Data/SourceManifests/wave-offline-nmt-dw678-07.json) | 2 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dw678-08`](../Data/SourceManifests/wave-offline-nmt-dw678-08.json) | 2 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dw678-09`](../Data/SourceManifests/wave-offline-nmt-dw678-09.json) | 2 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dw678-10`](../Data/SourceManifests/wave-offline-nmt-dw678-10.json) | 2 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dw678-11`](../Data/SourceManifests/wave-offline-nmt-dw678-11.json) | 2 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dw678-12`](../Data/SourceManifests/wave-offline-nmt-dw678-12.json) | 2 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-dw678-13`](../Data/SourceManifests/wave-offline-nmt-dw678-13.json) | 2 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s19-krynice-01`](../Data/SourceManifests/wave-offline-nmt-s19-krynice-01.json) | 7 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s19-krynice-02`](../Data/SourceManifests/wave-offline-nmt-s19-krynice-02.json) | 7 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-06`](../Data/SourceManifests/wave-offline-nmt-s8-06.json) | 1 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-07`](../Data/SourceManifests/wave-offline-nmt-s8-07.json) | 1 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-08`](../Data/SourceManifests/wave-offline-nmt-s8-08.json) | 1 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-09`](../Data/SourceManifests/wave-offline-nmt-s8-09.json) | 1 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-10`](../Data/SourceManifests/wave-offline-nmt-s8-10.json) | 1 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-11`](../Data/SourceManifests/wave-offline-nmt-s8-11.json) | 1 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-12`](../Data/SourceManifests/wave-offline-nmt-s8-12.json) | 1 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-zambrow-01`](../Data/SourceManifests/wave-offline-nmt-s8-zambrow-01.json) | 8 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-zambrow-02`](../Data/SourceManifests/wave-offline-nmt-s8-zambrow-02.json) | 8 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-zambrow-03`](../Data/SourceManifests/wave-offline-nmt-s8-zambrow-03.json) | 8 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-zambrow-04`](../Data/SourceManifests/wave-offline-nmt-s8-zambrow-04.json) | 8 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-zambrow-05`](../Data/SourceManifests/wave-offline-nmt-s8-zambrow-05.json) | 8 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-zambrow-06`](../Data/SourceManifests/wave-offline-nmt-s8-zambrow-06.json) | 8 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-zambrow-07`](../Data/SourceManifests/wave-offline-nmt-s8-zambrow-07.json) | 8 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-zambrow-08`](../Data/SourceManifests/wave-offline-nmt-s8-zambrow-08.json) | 8 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-zambrow-09`](../Data/SourceManifests/wave-offline-nmt-s8-zambrow-09.json) | 8 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-zambrow-10`](../Data/SourceManifests/wave-offline-nmt-s8-zambrow-10.json) | 8 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-zambrow-11`](../Data/SourceManifests/wave-offline-nmt-s8-zambrow-11.json) | 8 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-zambrow-12`](../Data/SourceManifests/wave-offline-nmt-s8-zambrow-12.json) | 8 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-zambrow-13`](../Data/SourceManifests/wave-offline-nmt-s8-zambrow-13.json) | 8 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-zambrow-14`](../Data/SourceManifests/wave-offline-nmt-s8-zambrow-14.json) | 8 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-zambrow-15`](../Data/SourceManifests/wave-offline-nmt-s8-zambrow-15.json) | 8 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-zambrow-16`](../Data/SourceManifests/wave-offline-nmt-s8-zambrow-16.json) | 8 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-zambrow-17`](../Data/SourceManifests/wave-offline-nmt-s8-zambrow-17.json) | 8 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-zambrow-18`](../Data/SourceManifests/wave-offline-nmt-s8-zambrow-18.json) | 8 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-zambrow-19`](../Data/SourceManifests/wave-offline-nmt-s8-zambrow-19.json) | 8 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-zambrow-20`](../Data/SourceManifests/wave-offline-nmt-s8-zambrow-20.json) | 8 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-zambrow-21`](../Data/SourceManifests/wave-offline-nmt-s8-zambrow-21.json) | 8 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-zambrow-22`](../Data/SourceManifests/wave-offline-nmt-s8-zambrow-22.json) | 8 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-nmt-s8-zambrow-23`](../Data/SourceManifests/wave-offline-nmt-s8-zambrow-23.json) | 8 | NMT | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk19-sokolka-01`](../Data/SourceManifests/wave-offline-orto-dk19-sokolka-01.json) | 9 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk19-sokolka-02`](../Data/SourceManifests/wave-offline-orto-dk19-sokolka-02.json) | 9 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk19-sokolka-03`](../Data/SourceManifests/wave-offline-orto-dk19-sokolka-03.json) | 9 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk19-sokolka-04`](../Data/SourceManifests/wave-offline-orto-dk19-sokolka-04.json) | 9 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk19-sokolka-05`](../Data/SourceManifests/wave-offline-orto-dk19-sokolka-05.json) | 9 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk19-sokolka-06`](../Data/SourceManifests/wave-offline-orto-dk19-sokolka-06.json) | 9 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk19-sokolka-07`](../Data/SourceManifests/wave-offline-orto-dk19-sokolka-07.json) | 9 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk19-sokolka-08`](../Data/SourceManifests/wave-offline-orto-dk19-sokolka-08.json) | 9 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk19-sokolka-09`](../Data/SourceManifests/wave-offline-orto-dk19-sokolka-09.json) | 9 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk19-sokolka-10`](../Data/SourceManifests/wave-offline-orto-dk19-sokolka-10.json) | 9 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk19-sokolka-11`](../Data/SourceManifests/wave-offline-orto-dk19-sokolka-11.json) | 9 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk19-sokolka-12`](../Data/SourceManifests/wave-offline-orto-dk19-sokolka-12.json) | 9 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk19-sokolka-13`](../Data/SourceManifests/wave-offline-orto-dk19-sokolka-13.json) | 9 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk19-sokolka-14`](../Data/SourceManifests/wave-offline-orto-dk19-sokolka-14.json) | 9 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk19-sokolka-15`](../Data/SourceManifests/wave-offline-orto-dk19-sokolka-15.json) | 9 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk19-sokolka-16`](../Data/SourceManifests/wave-offline-orto-dk19-sokolka-16.json) | 9 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk19-sokolka-17`](../Data/SourceManifests/wave-offline-orto-dk19-sokolka-17.json) | 9 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk19-sokolka-18`](../Data/SourceManifests/wave-offline-orto-dk19-sokolka-18.json) | 9 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk19-sokolka-19`](../Data/SourceManifests/wave-offline-orto-dk19-sokolka-19.json) | 9 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk19-sokolka-20`](../Data/SourceManifests/wave-offline-orto-dk19-sokolka-20.json) | 9 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk19-sokolka-21`](../Data/SourceManifests/wave-offline-orto-dk19-sokolka-21.json) | 9 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk65-grajewo-01`](../Data/SourceManifests/wave-offline-orto-dk65-grajewo-01.json) | 3 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk65-grajewo-02`](../Data/SourceManifests/wave-offline-orto-dk65-grajewo-02.json) | 3 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk65-grajewo-03`](../Data/SourceManifests/wave-offline-orto-dk65-grajewo-03.json) | 3 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk65-grajewo-04`](../Data/SourceManifests/wave-offline-orto-dk65-grajewo-04.json) | 3 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk65-grajewo-05`](../Data/SourceManifests/wave-offline-orto-dk65-grajewo-05.json) | 3 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk65-grajewo-06`](../Data/SourceManifests/wave-offline-orto-dk65-grajewo-06.json) | 3 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk65-grajewo-07`](../Data/SourceManifests/wave-offline-orto-dk65-grajewo-07.json) | 3 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk65-grajewo-08`](../Data/SourceManifests/wave-offline-orto-dk65-grajewo-08.json) | 3 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk65-grajewo-09`](../Data/SourceManifests/wave-offline-orto-dk65-grajewo-09.json) | 3 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk65-grajewo-10`](../Data/SourceManifests/wave-offline-orto-dk65-grajewo-10.json) | 3 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk65-grajewo-11`](../Data/SourceManifests/wave-offline-orto-dk65-grajewo-11.json) | 3 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk65-grajewo-12`](../Data/SourceManifests/wave-offline-orto-dk65-grajewo-12.json) | 3 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk65-grajewo-13`](../Data/SourceManifests/wave-offline-orto-dk65-grajewo-13.json) | 3 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk65-grajewo-14`](../Data/SourceManifests/wave-offline-orto-dk65-grajewo-14.json) | 3 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk65-grajewo-15`](../Data/SourceManifests/wave-offline-orto-dk65-grajewo-15.json) | 3 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk65-grajewo-16`](../Data/SourceManifests/wave-offline-orto-dk65-grajewo-16.json) | 3 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk65-grajewo-17`](../Data/SourceManifests/wave-offline-orto-dk65-grajewo-17.json) | 3 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk65-grajewo-18`](../Data/SourceManifests/wave-offline-orto-dk65-grajewo-18.json) | 3 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk65-grajewo-19`](../Data/SourceManifests/wave-offline-orto-dk65-grajewo-19.json) | 3 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk65-grajewo-20`](../Data/SourceManifests/wave-offline-orto-dk65-grajewo-20.json) | 3 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk65-grajewo-21`](../Data/SourceManifests/wave-offline-orto-dk65-grajewo-21.json) | 3 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk65-grajewo-22`](../Data/SourceManifests/wave-offline-orto-dk65-grajewo-22.json) | 3 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dk65-grajewo-23`](../Data/SourceManifests/wave-offline-orto-dk65-grajewo-23.json) | 3 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dw669-bacieczki`](../Data/SourceManifests/wave-offline-orto-dw669-bacieczki.json) | 1 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dw669-paderewskiego`](../Data/SourceManifests/wave-offline-orto-dw669-paderewskiego.json) | 1 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dw669-starosielce`](../Data/SourceManifests/wave-offline-orto-dw669-starosielce.json) | 1 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dw669-wiadukt`](../Data/SourceManifests/wave-offline-orto-dw669-wiadukt.json) | 1 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dw671-jezewo-01`](../Data/SourceManifests/wave-offline-orto-dw671-jezewo-01.json) | 1 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dw671-jezewo-02`](../Data/SourceManifests/wave-offline-orto-dw671-jezewo-02.json) | 1 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dw671-jezewo-03`](../Data/SourceManifests/wave-offline-orto-dw671-jezewo-03.json) | 1 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dw678-01`](../Data/SourceManifests/wave-offline-orto-dw678-01.json) | 2 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dw678-02`](../Data/SourceManifests/wave-offline-orto-dw678-02.json) | 2 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dw678-03`](../Data/SourceManifests/wave-offline-orto-dw678-03.json) | 2 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dw678-04`](../Data/SourceManifests/wave-offline-orto-dw678-04.json) | 2 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dw678-05`](../Data/SourceManifests/wave-offline-orto-dw678-05.json) | 2 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dw678-06`](../Data/SourceManifests/wave-offline-orto-dw678-06.json) | 2 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dw678-07`](../Data/SourceManifests/wave-offline-orto-dw678-07.json) | 2 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dw678-08`](../Data/SourceManifests/wave-offline-orto-dw678-08.json) | 2 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dw678-09`](../Data/SourceManifests/wave-offline-orto-dw678-09.json) | 2 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dw678-10`](../Data/SourceManifests/wave-offline-orto-dw678-10.json) | 2 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dw678-11`](../Data/SourceManifests/wave-offline-orto-dw678-11.json) | 2 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dw678-12`](../Data/SourceManifests/wave-offline-orto-dw678-12.json) | 2 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-dw678-13`](../Data/SourceManifests/wave-offline-orto-dw678-13.json) | 2 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s19-krynice-01`](../Data/SourceManifests/wave-offline-orto-s19-krynice-01.json) | 7 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s19-krynice-02`](../Data/SourceManifests/wave-offline-orto-s19-krynice-02.json) | 7 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-06`](../Data/SourceManifests/wave-offline-orto-s8-06.json) | 1 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-07`](../Data/SourceManifests/wave-offline-orto-s8-07.json) | 1 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-08`](../Data/SourceManifests/wave-offline-orto-s8-08.json) | 1 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-09`](../Data/SourceManifests/wave-offline-orto-s8-09.json) | 1 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-10`](../Data/SourceManifests/wave-offline-orto-s8-10.json) | 1 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-11`](../Data/SourceManifests/wave-offline-orto-s8-11.json) | 1 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-12`](../Data/SourceManifests/wave-offline-orto-s8-12.json) | 1 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-zambrow-01`](../Data/SourceManifests/wave-offline-orto-s8-zambrow-01.json) | 8 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-zambrow-02`](../Data/SourceManifests/wave-offline-orto-s8-zambrow-02.json) | 8 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-zambrow-03`](../Data/SourceManifests/wave-offline-orto-s8-zambrow-03.json) | 8 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-zambrow-04`](../Data/SourceManifests/wave-offline-orto-s8-zambrow-04.json) | 8 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-zambrow-05`](../Data/SourceManifests/wave-offline-orto-s8-zambrow-05.json) | 8 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-zambrow-06`](../Data/SourceManifests/wave-offline-orto-s8-zambrow-06.json) | 8 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-zambrow-07`](../Data/SourceManifests/wave-offline-orto-s8-zambrow-07.json) | 8 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-zambrow-08`](../Data/SourceManifests/wave-offline-orto-s8-zambrow-08.json) | 8 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-zambrow-09`](../Data/SourceManifests/wave-offline-orto-s8-zambrow-09.json) | 8 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-zambrow-10`](../Data/SourceManifests/wave-offline-orto-s8-zambrow-10.json) | 8 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-zambrow-11`](../Data/SourceManifests/wave-offline-orto-s8-zambrow-11.json) | 8 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-zambrow-12`](../Data/SourceManifests/wave-offline-orto-s8-zambrow-12.json) | 8 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-zambrow-13`](../Data/SourceManifests/wave-offline-orto-s8-zambrow-13.json) | 8 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-zambrow-14`](../Data/SourceManifests/wave-offline-orto-s8-zambrow-14.json) | 8 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-zambrow-15`](../Data/SourceManifests/wave-offline-orto-s8-zambrow-15.json) | 8 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-zambrow-16`](../Data/SourceManifests/wave-offline-orto-s8-zambrow-16.json) | 8 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-zambrow-17`](../Data/SourceManifests/wave-offline-orto-s8-zambrow-17.json) | 8 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-zambrow-18`](../Data/SourceManifests/wave-offline-orto-s8-zambrow-18.json) | 8 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-zambrow-19`](../Data/SourceManifests/wave-offline-orto-s8-zambrow-19.json) | 8 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-zambrow-20`](../Data/SourceManifests/wave-offline-orto-s8-zambrow-20.json) | 8 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-zambrow-21`](../Data/SourceManifests/wave-offline-orto-s8-zambrow-21.json) | 8 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-zambrow-22`](../Data/SourceManifests/wave-offline-orto-s8-zambrow-22.json) | 8 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
| [`wave-offline-orto-s8-zambrow-23`](../Data/SourceManifests/wave-offline-orto-s8-zambrow-23.json) | 8 | ORTO | Źródło danych: Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl) |
