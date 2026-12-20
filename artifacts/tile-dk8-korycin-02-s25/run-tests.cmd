@echo off
cd /d C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dk8-korycin-02-s25
C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests\gis\test_budget_0221.py tests\gis\test_typology_0238.py tests\gis\test_world_v31.py tests\gis\test_hero_bridge.py > artifacts\tile-dk8-korycin-02-s25\tests.log 2>&1
echo EXIT=%ERRORLEVEL% >> artifacts\tile-dk8-korycin-02-s25\tests.log
