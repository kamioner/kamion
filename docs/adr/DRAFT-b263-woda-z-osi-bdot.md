# ADR (projekt) — obrys wody z osi BDOT10k, B-263

Status: do przyjęcia po publikacji buildu #12. Rozszerza ADR 0210 i zachowuje profilowanie oraz reguły szwu z ADR 0213.

## Decyzja

- Dla włączonego etapu wody Plan korzysta z istniejących danych `OT_SWRS_L`. Po odjęciu zaakceptowanych obrysów BDOT/OSM i korytarzy OSM bierze ciągłe fragmenty osi o długości co najmniej 3 m, jak przy dotychczasowym fallbacku OSM. Buforuje je po obu stronach o połowę `SZEROKOSC` z płaskimi końcami. Od bufora odejmuje istniejącą reprezentację. Każdą oś porównuje z tym samym pokryciem, co pozwala łączyć buforowane odcinki BDOT na styku i w ujściu.
- Obrys zastępczy wymaga liczbowej szerokości z przedziału 0,3–200 m, stosowanego już dla OSM. Przy braku lub niepoprawnej szerokości oraz jawnym położeniu pozapowierzchniowym Plan zachowuje oś do profilowania. Brak pola `polozenie` w starszych danych dopuszcza fallback.
- OSM `intermittent=yes` na osi lub obszarze wyklucza taflę z tej reprezentacji i blokuje fallback BDOT w jej zasięgu. Oś OSM okresowa zostaje pominięta także przy wyznaczaniu poziomu. W sprawdzonych paczkach SWRS pole `PRZEBIEG` oznacza główny ciek lub boczne ramię. Trwałość przepływu dla osi dostępnych wyłącznie w BDOT pozostaje `UNVERIFIED`.
- `water_qa.json` zapisuje dla obrysu pochodzenie `bdot10k:OT_SWRS_L:<id>`, `representation: centerline_buffer`, `width_m`, długość użytej osi i pole obrysu w obrębie kafla. Geometria przechodzi przez istniejące maski terenu, drogi, triangulację i ustawienia importu. Obrys z szerokości jest przybliżeniem położenia brzegów.

## Odbiór

Porównać obrys i siatkę przed oraz po na próbie 12 × 4 m. W odbiorze w Unity obejrzeć styki z istniejącą wodą, miejsca pod mostami i brzegi nowych wąskich odcinków na tym samym kadrze High w `clear` i `overcast`. Dopasowanie osi odbywa się przez pokrycie geometryczne. Tam, gdzie dwie osie przedstawiają jeden ciek i dzieli je więcej niż zasięg korytarza, możliwy jest równoległy obrys wymagający kontroli na ortofoto GUGiK.
