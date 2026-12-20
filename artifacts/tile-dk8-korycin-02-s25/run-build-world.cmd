@echo off
cd /d C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dk8-korycin-02-s25
C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools\worldgen\roads\build_world.py --region dk8-korycin-02 --context --refresh-restrictions > artifacts\tile-dk8-korycin-02-s25\build_world.log 2>&1
echo EXIT_BUILD_WORLD=%ERRORLEVEL% >> artifacts\tile-dk8-korycin-02-s25\build_world.log
C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools\worldgen\roads\build_world.py --region dk8-korycin-02 --check-route > artifacts\tile-dk8-korycin-02-s25\check-route.log 2>&1
echo EXIT_CHECK_ROUTE=%ERRORLEVEL% >> artifacts\tile-dk8-korycin-02-s25\check-route.log
C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd scripts\export-route.py --region dk8-korycin-02 > artifacts\tile-dk8-korycin-02-s25\export-route.log 2>&1
echo EXIT_EXPORT_ROUTE=%ERRORLEVEL% >> artifacts\tile-dk8-korycin-02-s25\export-route.log
