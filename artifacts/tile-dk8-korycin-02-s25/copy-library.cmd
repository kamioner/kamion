@echo off
robocopy "C:\Users\matma\Documents\Claude\kamion\game\Library" "C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dk8-korycin-02-s25\game\Library" /E /MT:16
echo ROBOCOPY_EXIT=%ERRORLEVEL%
