1. A potwierdza +8,409/+8,002 dB. Dalej & $wg "$a/select_phase.py"
2. B 0,050/0,057 dB. Dalej & $wg -m pytest -q tools/audio/tests/test_compressor_seam.py
3. Audio 1 passed. Dalej & $wg -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
4. GIS 77 passed przed korektą fazy. Szew 11744 zamiast 11740, HF kabiny 6,080 → 5,990 dB, audio ponownie 1 passed. Dalej git diff --check 5f2bc53ad HEAD
5. Raport i dowody A/B. Dalej Start-Process ./A-ext.wav (lider w katalogu dowodów).
