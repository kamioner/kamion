B-234 | HEAD = main 37ae4ff0594c. Obejrzano v34. Foto biegnie wzdłuż drogi wewnętrznej, High wzdłuż DK8. Poza UNVERIFIED. Brak prefabu Tractor4x2_TRAKT.
Następny krok: Get-ChildItem Data/raw/derived/bialystok-industrial-c/world -Filter *.json
Przekrój N=596435.667, orto SHA zgodne. Obejrzano plan.png. Ekran / serwisówka / pień 6.20 / 11.67 / 32.05 m na zachód. Kamera kontrolna S.
Następny krok: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_dk8_service_section.py
Zakres i cztery bramki 81 passed. Brak WorldC_High.unity i Tractor4x2_TRAKT.prefab.
Następny krok po imporcie i zajęciu slotu: pwsh scripts/visual-qa.ps1 -Scene WorldC_High -Tier High -Gate3 artifacts/codex-g6-serwisowka-s25/camera.json -Cameras b234-south -Lighting clear
