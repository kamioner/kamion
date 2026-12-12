# B-093 · PC High · odbiór częściowy
Gałąź codex-g4-ziarno-high-s25, start 3d783ddad, kod 441ed1a1c. W obu plikach zakresu przed pracą brak różnic względem 1a6bc9c24.
ADR 0299 już zawęża wyjątek do High FSR. Nie zmieniono parametrów, _Tint ani polityki wyboru etapu. Źródło ziarna PC pozostaje UNVERIFIED.
QualityProfileApplier.cs wydziela ApplyCameraAndSky i rozszerza QUALITY_STATE o requestedMsaa, postAA, filter i scale. To ustawienia profilu, bez potwierdzenia próbek GPU.
LightPostPolicyTests.cs sprawdza na dwóch kamerach niezależne zmiany Msaa, Dither, SkyDither i powrót do domyślnych wartości. Test wywołuje część Apply, nie automatyczne wykrywanie zmiany kamery.
Stan wg kodu przed → po, wartości po potwierdzone testem kamery i globalnego parametru shadera, bez logu QUALITY_STATE z playera
- PC High Auto 1× MSAA 4, postAA None, cameraDither=True skyDitherOff=1 → bez zmian. Przy MSAA 1 dither pozostaje aktywny.
- PC Low True/1 → True/1, telefon Low False/0 → False/0, telefon High FSR False/1 → False/1.
EditMode Win64 LightPostPolicyTests 12/13 zaliczone, 0 błędów, pominięty ImportedGlassSemanticIsRestrictedAndStillReceivesShadows. Regresja dwóch kamer PASS (editmode.xml).
Cztery bramki GIS 77/77 w 62,04 s (pytest.txt). git diff --check PASS. Aktualizowano też STATUS.md i raport.
VQA High clear i overcast, PNG, RMS przed → po i ocena pasów UNVERIFIED. Brak WorldC_High.unity i Tractor4x2_TRAKT.prefab. Historyczny wynik RCAS telefonu nie mierzy PC.
Lider po imporcie i pod slotem heavy — pwsh scripts/visual-qa.ps1 -Scene WorldC_High -Tier High -Pc -BuildTarget Win64 -Lighting clear -Cameras stretch-05-docks -Width 1920 -Height 1080 -OutputDir artifacts/B093/clear/base
Powtórzyć dla overcast oraz oddzielnych katalogów z -Rq rq_dither=0, rq_skydither=1 i parą rq_msaa=1,rq_a2c=0 / rq_msaa=4,rq_a2c=0. Zachować QUALITY_STATE i ekspozycję. Porównać RMS reszt luminancji po odjęciu płaszczyzny w jednym zapisanym prostokącie bez chmur i obejrzeć pasy 1:1 przed decyzją o zmianie.
