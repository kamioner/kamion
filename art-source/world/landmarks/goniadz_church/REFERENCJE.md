# Kościół św. Agnieszki w Goniądzu

Kafel `dw670-02`, etap 6. Obrys BDOT10k `2002917F-A879-5C99-E053-CC2BA8C01CFC`, warstwa `OT_BUBD_A`, powiat 2008 (874,3 m²). OSM `w301589039`; oś DW670 z migawki 2026-11-08, © OpenStreetMap contributors (ODbL 1.0). Kotwica to 747739 E, 631109 N w EPSG:2180. Lokalna oś nawy wynika z dłuższego boku prostokąta obwiedni BDOT.

Źródło danych wysokościowych i ortofotomapy: GUGiK (geoportal.gov.pl). LoD1 2024 i LoD2 2017 na CC BY 4.0, obrys BDOT, ortofotomapa, NMT i NMPT to dane udostępniane nieodpłatnie. Względem podstawy LoD2 kalenica ma 22,66 m, najwyższy punkt hełmów 33,26 m. Krzyże na 35,9 m to `WORKING_VALUE` z maksimum NMPT pomniejszonego o wysokość NMT. Przekroje hełmów, elementy elewacji i głębokość podstawy to `WORKING_VALUE`. Wymiary i ich status zapisano w `dims.json`.

| Referencja Commons | Autor | Licencja | Użycie |
|---|---|---|---|
| [Goniądz001xx.jpg](https://commons.wikimedia.org/wiki/File:Goni%C4%85dz001xx.jpg) | Dixi | [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/) | Sylweta ze strony doliny |
| [Kościół w Goniądzu – panoramio](https://commons.wikimedia.org/wiki/File:Ko%C5%9Bci%C3%B3%C5%82_w_Goni%C4%85dzu_-_panoramio.jpg) | 7alaskan | [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/) | Hełmy, południowa elewacja i kaplica |
| [Przed kościołem Św. Agnieszki – panoramio](https://commons.wikimedia.org/wiki/File:Przed_ko%C5%9Bcio%C5%82em_%C5%9Aw._Agnieszki_-_panoramio.jpg) | geo573 | [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/) | Fasada, kondygnacje wież |
| [Goniądz kościół 1.JPG](https://commons.wikimedia.org/wiki/File:Goni%C4%85dz_ko%C5%9Bci%C3%B3%C5%82_1.JPG) | Danuta Rauminowicz | [CC BY-SA 3.0 PL](https://creativecommons.org/licenses/by-sa/3.0/pl/deed.en) | Sygnaturka, okulusy i dach kaplicy |

Model zawiera autorską geometrię i istniejące materiały świata. Fotografie wykorzystano do porównania kształtu i tworzą część arkusza dowodowego poza buildem.

## Odtworzenie

Z katalogu worktree, z lokalnymi danymi GUGiK i migawką OSM:

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/blender/world/landmarks/survey_goniadz.py
blender -b --factory-startup --python-exit-code 1 -P tools/blender/world/landmarks/make_goniadz.py
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/blender/world/landmarks/preview_goniadz.py
pwsh -File tools/blender/world/landmarks/preview-goniadz-unity.ps1
```

Skrypt Unity wykonuje pod slotem `heavy` porównanie czterech kamer w High clear/overcast oraz test importera Win64 EditMode. Podgląd używa terenu NMT i regułowych brył budynków BDOT.
