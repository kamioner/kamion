# Drugie konto Antigravity: token w pliku w osobnym katalogu (pierwsze konto zostaje w Menedżerze poświadczeń Windows).
$env:AGY_CLI_FORCE_FILE_TOKEN_STORAGE = '1'
$env:ANTIGRAVITY_GEMINI_DIR = 'C:\Users\matma\.gemini-2'
New-Item -ItemType Directory -Force $env:ANTIGRAVITY_GEMINI_DIR | Out-Null
Write-Host "Logowanie DRUGIEGO konta Antigravity (inne konto Google niz matmaxalez94)." -ForegroundColor Cyan
& 'C:\Users\matma\AppData\Local\agy\bin\agy.exe' login
Write-Host ""
& 'C:\Users\matma\AppData\Local\agy\bin\agy.exe' login --status
Write-Host "Gotowe. Mozesz zamknac ta karte." -ForegroundColor Green
