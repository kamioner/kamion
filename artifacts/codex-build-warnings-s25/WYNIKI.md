# Build Windows #11 — audyt ostrzeżeń

Log build-win-20261201-001603.log, build 11a8220e84. Wiersz 68464 podaje Succeeded, 0 błędów i 9 ostrzeżeń. Poniżej osiem jawnych diagnostyk kompilatora D3D11 i jedno ostrzeżenie PhysX ze stosu BuildPlayer. Log nie wypisuje osobnej listy komunikatów BuildReport dla udanego buildu. Brak diagnostyk warning CS.

| Wiersz logu | Kategoria i miejsce | Ocena i wynik |
|---:|---|---|
| 15651 | PhysX, DrivingLab, HillRamp | Co najmniej jedna krawędź trójkąta przekracza 500 jednostek. Ryzyko stabilności symulacji i zapytań. Siatkę generuje DrivingLabSceneBuilder.cs:471. Podział kolidera wymaga sprawdzenia kontaktu kół na rampie. Pozostawiono. |
| 21478 | World PlotKit, WorldPlotKit.shader:84, KitSample | Potencjalnie niezainicjalizowany wynik. Oba warianty makra zwracają próbkę tekstury lub interpolację próbek. Pozostawiono, by zachować warunkowy odczyt atlasu. |
| 21504 | Display Canvas, DisplayCanvas.shader:41, pow | Zabezpieczono podstawę przez abs. Każda składowa korzysta z wyniku pow tylko dla c > 0,04045, gdzie podstawa już była dodatnia. |
| 21530 | Truck Glass, KamionVehicleEnv.hlsl:36 | Potencjalnie niezainicjalizowany wynik. Ścieżki zwracają próbkę cubemapy, odbicie URP lub interpolację. Pozostawiono. |
| 21535 | Truck Glass, TruckGlass.shader:265, WindscreenWater | Potencjalnie niezainicjalizowany wynik. Funkcja zwraca jawne zero albo obliczony wektor wody. Pozostawiono. |
| 21540 | Truck Glass, TruckGlass.shader:358, FragFast | Potencjalnie niezainicjalizowany wynik. Gałęzie diagnostyczne zwracają kolor, a ścieżka główna zwraca pane. Pozostawiono. |
| 21705 | Truck Exterior, KamionVehicleEnv.hlsl:36 | Osobne wystąpienie tej samej diagnostyki we współdzielonej funkcji odbić. Pozostawiono. |
| 21968 | World PBR, KamionFieldMosaic.hlsl:119, KFUse | Potencjalnie niezainicjalizowany wynik. Obie grupy progów mają wynik domyślny (KF_FALLOW lub KF_UNCUT). Pozostawiono. |
| 22412 | World Water, KamionWorldGI.hlsl:28 | Dzielenie przez zero przy pionowej normalnej. Ograniczono mianownik istniejącym progiem 1e-3. Powyżej progu dzielnik jest identyczny, poniżej i na progu przesunięcie nadal wynosi zero. |

Import dodatkowo wypisuje „All subshaders removed” dla Furniture Sign (104 wystąpienia) i World FenceMesh (4), z sugestiami dotyczącymi only_renderers i Fallback. Oba shadery później trafiają do kompilacji playera (21848 i 22328). Wygląd znaków i ogrodzeń w playerze pozostaje UNVERIFIED. Pełne komunikaty z numerami wierszy zawiera diagnostyka.txt.

Przed zmianą 9 ostrzeżeń. Poprawiono źródła 2 diagnostyk. Wynik kompilacji po zmianie, testy Unity i porównanie obrazów High clear/overcast są UNVERIFIED zgodnie z zakresem statycznym. Lider: przy następnym buildzie tych samych regionów porównać BUILD_RESULT i komunikaty D3D11 z diagnostyka.txt.

Cztery wskazane moduły pytest przez wgpy.cmd: 63 passed in 97.19s (pytest.txt). Zmienione pliki: DisplayCanvas.shader, KamionWorldGI.hlsl, STATUS.md i trzy pliki dowodowe w katalogu zadania.
