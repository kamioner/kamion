# B-193 · Odbiór częściowy

Gałąź codex-g2-glify-nawigacji-s25. Baza c7ffdd4826ddc5b4e5b09bd65ab3626302a5ba0d, pomiar 5fdf050bb, kod a3172d6ee, GIS f44f2b8db.

W game/Assets/_Project zmieniono UI/Navigation/NavText.cs i UI/CabDisplays/CabDisplayText.cs. Dodano Tests/PlayMode/NavGlyphCoverageTests.cs oraz .meta. Pozostałe pliki to STATUS.md, WYNIKI.md i dowody w artifacts/s25-g2-glify-nawigacji.

## Pomiar

Data/Regions/*/roads.graph.json, edges[].attrs.name.v. 81 plików, 7506 niepustych wystąpień, 861 różnych nazw, 73 znaki. Wszystkie nazwy już w NFC. before.txt i after.txt zawierają zbiory i przykłady. Zmiana liczby brakujących znaków w każdym zestawie wynosi 3 → 0 dla grafu i 3 → 0 dla dodatkowej próbki NFC.

- U+0022 w Kapitana Kazimierza Kamieńskiego "Huzar", U+0027 w Generała George'a Smitha Pattona, U+00FC w Rondo kapitana Kazimierza Wünschego.
- W próbce z interpunkcją dodano U+201E, U+201D oraz U+2019. Zachowano oryginalną pisownię.
- Surowe NFD polskiego alfabetu 3 → 3 braki (U+0301, U+0307, U+0328). Po złożeniu do NFC 0 → 0. Normalizacja tylko w teście. Dla przyszłych danych NFD lider powinien dopuścić Normalize(FormC) przy dekodowaniu tabel Names w game/Assets/_Project/Core/Navigation/RouteGraph.cs i game/Assets/_Project/UI/CabDisplays/NavMapData.cs. DisplayCanvas.cs rysuje kolejne znaki oddzielnie.

## Weryfikacja

GIS 77/77 w 116,20 s (gis.txt). PlayMode Win64 6/6 (playmode.txt, cases.txt, źródło artifacts/tests/playmode-20261212-022329.xml). Kontrola ujemna wypisała U+0141 in Łódź. Test eksportu sprawdza zamówienia dla całej próbki. Osobny test UiFonts.Default po RequestCharactersInTexture potwierdził GetCharacterInfo dla polskiego alfabetu i próbki problematycznych nazw przy 22, 19 i 32 px (WORKING_VALUE, po jednym rozmiarze z FullMapView, MiniMapView i NavLayout). Brak pomiaru atlasu przed zmianą. Slot zwolniony, brak zmian ustawień.

UNVERIFIED — widoczność na trzech ekranach, PNG przed i po High clear/overcast oraz samodzielny player Win64. Brak Tractor4x2_TRAKT.prefab i lokalnego Kamion.exe. Test atlasu w edytorze nie sprawdza kadrowania tekstu.

## Następny krok lidera

W pełnym projekcie po sprawdzeniu PHONE_RUN wykonać poniższą komendę, a po próbach zwolnić slot w finally.

    pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g2-glify-nawigacji

Na bazie i po zmianie przy identycznej kamerze, FOV i rozdzielczości wykonać dla obu pogód z osobnymi katalogami wyjściowymi, obejrzeć PNG i sprawdzić w playerze trzy nazwy z pomiaru na mapie, minimapie i w kabinie.

    pwsh scripts/visual-qa.ps1 -Scene WorldC -Pc -BuildTarget Win64 -Tier High -Lighting clear -OutputDir artifacts/s25-g2-glify-nawigacji/after-clear
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner s25-g2-glify-nawigacji
