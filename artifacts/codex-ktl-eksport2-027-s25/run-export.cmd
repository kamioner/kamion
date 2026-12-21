@echo off
cd /d C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-ktl-eksport2-027-s25
C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd "C:\Users\matma\Documents\Claude\kamion\artifacts\codex-etap3-dane-s25\retry.py" --list-file "C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-eksport2-027-s25\tiles.txt" --out F:\kamion-archiwum\ktl-podlasie > "C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-eksport2-027-s25\export.log" 2>&1
echo EXITCODE=%ERRORLEVEL% >> "C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-eksport2-027-s25\export.log"
