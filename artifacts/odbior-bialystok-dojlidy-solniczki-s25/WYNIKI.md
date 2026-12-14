# Dojlidy – Solniczki • DO POPRAWY

**Wstrzymać otwarcie szwu z Dojlidami Górnymi.** W stanie po scaleniu main (dcad19f88) brakuje grafu sąsiada. W [rejestrze](links.txt) jedyny kandydat ma status UNVERIFIED. YAML oraz JSON gry nie zawierają połączenia. Na [północy](edge-north-O01.jpg) zapora zamyka oba pasy. Na [zachodzie](edge-west-O22.jpg) widać też zakaz ruchu. Przejazd w obu kierunkach pozostaje niewykonany. Widok drogi za granicą nie potwierdza ciągłości kolizji.

## Wyniki

| Kontrola | Przed | Po |
|---|---|---|
| Prywatny katalog world | brak | 130 GLB, [build_world](world2.log) 812,2 s |
| Trasa | zapisana w Git | [1043 punkty, 2085 m](export.log), bez różnicy w Git |
| [Import Win64](import.log) | brak Library | 64 chunki, 31 w korytarzu, Low 91,0 MB, High 205,2 MB |
| High PC w edytorze | brak renderów w katalogu zadania | [clear](clear.jpg) 53 PNG i [overcast](overcast.jpg) 53 PNG |
| Aktywne połączenia | 0 | 0 |

[GIS po scaleniu](offline.log) — 95 zaliczonych, 2 pominięte, 1 porażka test_city_membership_and_seams. Pierwsza różnica w CSV dotyczy Antoniuka i Bema. [Cztery zestawy budżetowe po generacji](budgets.log) — 75 zaliczonych, 0 porażek, 2 pominięcia przez brak instancji i chunków wymaganych przez testy world_v31 i hero_bridge. Typologia 0238 przeszła.

[Granice](boundary.csv) — 26 rekordów. Oś tertiary ma na obu końcach dwa pasy i oneway=no. EPSG:2180 na północy (781711,546 / 587007), na południu (782071,371 / 584959). Zgodność z osią OSM w pakiecie refs do 0,01 m po zaokrągleniu. Nie zmierzono różnicy wysokości między kaflami. Generator wykrył 0 ścian terenu powyżej 0,15 m i 12 lane_blind_end. Jedno oznaczone on_route dotyczy krawężnika na bocznym przejeździe 462223342 → 1553164315 przy n14130870258 (ADR 0380). Sprawdzić obrys zestawu przed dopuszczeniem HGV.

## Przegląd obrazów

Od lewej najbliższa przestrzennie ortofotomapa GUGiK 2024, High clear i High overcast. Kolejno 149, 447, 745, 1042, 1340, 1638, 1936 m, wschód, północ, południe i zachód. Kamery perspektywiczne patrzą poza punkt zdjęcia. Materiał porównuje otoczenie, bez rejestracji pikselowej.

![Porównania szlaku i granic](pairs.jpg)

- 447 m / O04 — luźna zabudowa czytelna, brakuje części żywopłotów przy posesjach.
- 745 m / O05 i 1340 m / O10 — sprawdzić ciągłość pasa drzew po wschodniej stronie. Na ujęciach ku południu lewa strona jest znacznie bardziej otwarta. Zweryfikować granice zieleni na aktualnej ortofotomapie przed korektą authored.
- 1638 m / O12 — widoczna wiata, z tej kamery nie da się potwierdzić zebry i obu przesuniętych wlotów. Potrzebny kadr przy samym przejściu.
- W obu pogodach powtarza się jednolity pas kostki. Generator pominął asphalt_detail_photo z powodu braku fotografii. Nie zmieniano wspólnych materiałów.

![Zdjęcie M01 i okolica 1042 m w dwóch pogodach](M01.jpg)

M01 © zsolt, [Mapillary](https://www.mapillary.com/app/?pKey=1180776272371300), 16.07.2017, [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/). Zdjęcie zmniejszone i zestawione z renderami. Kierunek i data różnią się od symulacji. Historyczna jezdnia bez linii nie uzasadnia usuwania oznakowania. Źródła i współrzędne w research/refs-bialystok-dojlidy-solniczki/manifest.csv.

## Przekazanie do codex-bialystok-integ2-s25

1. Dostarczyć graf i scenę Dojlid Górnych, odświeżyć miejski CSV z kompletnym zestawem grafów. Zweryfikować zgodność pasów, niwelety, poboczy, zapór i kolizji na obu scenach w integracji.
2. Przetestować przejazdy N→S i S→N w playerze. Dopiero po odbiorze opublikować route_links YAML/JSON i zsynchronizować katalog oraz menu. Dostawę pozostawić wyłączoną.
3. Po korektach powtórzyć High w obu pogodach na scenie World_bialystok-dojlidy-solniczki_High. Obecne rendery stanowią bazę. Nie było zmiany wizualnej ani drugiej serii po poprawkach. Brak pomiaru gracza Win64.

W Git dodano 10 JSON regionu w generated, STATUS.md oraz dowody. Pełne PNG są w clear/ i overcast/ w katalogu dowodów poza Git. GLB pozostały w prywatnym stagingu. Wspólnych danych nie publikowano.
