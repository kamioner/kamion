# Instalacja Mistral Vibe CLI i Grok Build CLI (oficjalne instalatory). Logowanie robi właściciel.
Write-Host "== Mistral Vibe CLI ==" -ForegroundColor Cyan
if (-not (Get-Command uv -ErrorAction SilentlyContinue)) {
    powershell -ExecutionPolicy ByPass -c "irm https://astral.sh/uv/install.ps1 | iex"
}
uv tool install --python 3.14 mistral-vibe
Write-Host "== Grok Build CLI ==" -ForegroundColor Cyan
irm https://x.ai/cli/unified/install.ps1 | iex
$env:Path = [Environment]::GetEnvironmentVariable('Path','User') + ';' + [Environment]::GetEnvironmentVariable('Path','Machine')
Write-Host "== Wersje ==" -ForegroundColor Cyan
vibe --version
grok --version
Write-Host ""
Write-Host "GOTOWE. Teraz zaloguj sie:" -ForegroundColor Green
Write-Host "  1) wpisz: vibe   -> Launch browser -> zaloguj konto Mistral (potem /exit lub Ctrl+C)"
Write-Host "  2) wpisz: grok   -> otworzy przegladarke -> zaloguj konto (potem Ctrl+C)"
