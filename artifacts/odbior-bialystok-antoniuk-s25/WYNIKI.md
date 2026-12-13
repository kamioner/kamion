# Antoniuk · DO POPRAWY

Stan wejściowy 1c61679c0, ADR 0363. Prywatny staging zweryfikował 15 plików (614 182 637 B). Brak zgody na odbiór przejazdu Win64.

## Granice i integracja

[Kontrola geometryczna](seams.md) · [Dane](seams.json). Względem [wcześniejszego odbioru](../bialystok-antoniuk/WYNIKI.md) zakres wzrósł z 2 do 4 szwów i z 38 do 77 dróg. Nadal 0 FAIL i 2 UWAGA. JSON zawiera 29 wpisów PRZEJŚCIE. Po zapisie obu plików drukowanie Δ w CP1250 zakończyło się błędem. Do powtórki ustawić PYTHONIOENCODING=utf-8.

| Sąsiad | Drogi | Na trasie | UWAGA | PRZEJŚCIE |
|---|---:|---:|---:|---:|
| Bema | 24 | 0 | 0 | 10 |
| Maczka | 23 | 0 | 2 | 6 |
| Sienkiewicza | 15 | 1 | 0 | 7 |
| DW669 Bacieczki | 15 | 0 | 0 | 6 |

Na w25899430 przy Maczka różnice osi 0,101 i 0,144 m na krótkim odcinku 5,1 m wymagają kontroli w grze. Start na Hetmańskiej leży już za granicą Bema. Sama trasa kontrolna nie sprawdza wjazdu od południa.

Dla codex-bialystok-integ2-s25. Menu i region_catalog zawierają kafel. Odświeżyć route_links.bialystok-candidates.csv (4 nieaktualne wpisy missing_graphs), połączyć kierunki jezdni w route_links.yaml i wyeksportować runtime route_links.json. Oba pliki połączeń mają 0 wpisów Antoniuka. Przejazd przez streaming pozostaje UNVERIFIED. Sprawdzić zwłaszcza wjazd od Bema oraz wyjazd w623784294 na wschodzie. Bez zmian plików wspólnych.

## Porównanie GIS

Po lewej ortofoto GUGiK z 27.05.2024, po prawej ten sam wycinek 120 × 120 m z grafem dróg (błękit) i trasą (pomarańcz). [Źródła](../../research/refs-bialystok-antoniuk/README.md) · © OpenStreetMap contributors, ODbL 1.0 · [generator](pairs.py). Obejrzano 12 par. Na 0 i 3 trasa biegnie wschodnią jezdnią Hetmańskiej. Na 4 pokrywa się w planie z wiaduktem, bez potwierdzenia prześwitu. Na 1 brakuje części alejek między garażami. W 11 dojazd przy torach nie daje podstaw do otwarcia zleceń HGV.

![Okna 0–2](gis-0.png)
![Okna 3–5](gis-1.png)
![Okna 6–8](gis-2.png)
![Okna 9–11](gis-3.png)
