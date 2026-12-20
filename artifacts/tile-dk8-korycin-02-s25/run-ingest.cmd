@echo off
cd /d C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dk8-korycin-02-s25
C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools\worldgen\ingest.py --region dk8-korycin-02 > artifacts\tile-dk8-korycin-02-s25\ingest.log 2>&1
echo EXIT=%ERRORLEVEL% >> artifacts\tile-dk8-korycin-02-s25\ingest.log
