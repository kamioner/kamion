@echo off
rem s25: Smart App Control blokuje vibe.exe i vibe-app-server.exe (shimy uv tool). Obejscie jak wgpy.cmd:
rem bazowy CPython 3.14 uv + site-packages narzedzia mistral-vibe; app-server uruchamiany tym samym interpreterem.
set "PYTHONPATH=C:\Users\matma\AppData\Roaming\uv\tools\mistral-vibe\Lib\site-packages;%PYTHONPATH%"
set "VIBE_PY=C:\Users\matma\AppData\Roaming\uv\python\cpython-3.14.10-windows-x86_64-none\python.exe"
"%VIBE_PY%" -c "import sys; from vibe.cli.launcher import exec_rust_cli; exec_rust_cli(sys.argv[1:], app_server_cmd=[r'%VIBE_PY%', '-c', 'from vibe.app_server.stdio import main; main()'])" %*
