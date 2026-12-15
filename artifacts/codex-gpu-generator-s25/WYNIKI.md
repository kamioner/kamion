# codex-gpu-generator-s25 • pomiary bead05479
**Zostawić CPU.** CuPy tylko w profilerze (argument gpu, awaria lub różnica → CPU). Bez zmian produkcji, sterownika i Unity.
| Etap i typ | Bojary CPU s / RSS MiB | DK65-01 CPU s / RSS MiB |
|---|---:|---:|
| Start / I/O | 0,009 / 130 | 0,011 / 128 |
| OSM + BDOT / I/O i wektory | 25,21 / 1165 | 26,69 / 1166 |
| Graf / wektory | 6,83 / 840 | 0,81 / 841 |
| NMT + wysokości węzłów / raster i I/O | 15,47 / 1070 | 5,38 / 1057 |
| Budynki / geometria i I/O | 33,92 / 882 | 10,56 / 883 |
| Orto + metadane / raster i I/O | 16,38 / 1585 | 3,24 / 1607 |
| Kolej / wektory | — | 6,46 / 1085 |
| Zakończenie / I/O | 0,30 / 862 | 0,32 / 867 |
build_region, cProfile, granice komunikatów [build], szczyt RSS procesu próbkowany co 25 ms. Po jednym przebiegu, współdzielony host, różny stan cache. CPU → GPU z kontrolą CPU w sekundach **98,13 → 114,39** i **53,47 → 29,62**. Samo kodowanie 0,104 → 41,252 i 0,078 → 1,848. Zmiany czasu pozostałych etapów uniemożliwiają przypisanie zysku DK karcie.
warm.txt • odtworzone z R16 wysokości 2049², wspólne offset i skala, mediana 10 po rozgrzaniu, z transferami bez kontroli CPU w czasie pomiaru. Bojary 129,72 → 14,62 ms, DK 127,51 → 13,33 ms. Orto wymaga rozdzielenia dekodowania, mozaiki i zapisu. Roślinność poza build_region.
dmon • GTX 1070, SM całej karty średnia/maks. CPU → GPU w % 1,29/17 → 2,12/22 i 0,35/2 → 1,14/18. Maks. FB 5280 MB. Próbki sekundowe mogą pomijać krótkie skoki.
JSON • [SHA przebiegu, SHA magazynu]. CPU = GPU 10/10 i 11/11, w tym R16, PNG i TIFF zgodne z magazynem. Już CPU różni się od magazynu w ortho_0p25m.src, build_manifest.json, region.yaml, roads.graph.json, na DK też buildings.geojson i rail_sources.json. Nie publikować. Pierwszy zapis kolei poza stagingiem cofnięty, dodano przekierowanie i blokadę, powtórzono pomiary.
80 PASS (cztery wymagane pliki + test_gpu_height). Obejrzano r16.png (CPU lewo, GPU prawo). Brak visual-qa High clear/overcast — prywatne build_region nie zawierają scen ani produktów build_world, import magazynu nie testowałby tych przebiegów. Bez trzeciego kafla.
Odtworzenie pod heavy w świeżym worktree przez wgpy.cmd, PYTHONPATH z .gpu/lib i tools/worldgen, CUDA_PATH=.gpu/lib/nvidia/cuda_runtime (pełne ścieżki). uv pip install --target .gpu/lib --python 3.12 --no-deps cupy-cuda12x==13.6.0 fastrlock==0.8.4 nvidia-cuda-runtime-cu12==12.9.79 nvidia-cuda-nvrtc-cu12==12.9.86 psutil==7.2.2. tools/worldgen/qa/profile_region_gpu.py <bialystok-bojary|dk65-01> <cpu|gpu>, potem bench_r16.py. KAMION_GPU=1 dla testu sprzętowego.
Karty • Unity — profil kompresji tekstur przy zimnym imporcie i kontrola jakości. KTL D104 — prototyp compute shaderów, GPU time i VRAM względem CPU. Lider najpierw sprawdza dryf SHA, potem serię kafli w jednym procesie CUDA.
