# Run from the worktree root. No checkout or modification of game files.
$ErrorActionPreference='Stop'
$dir='artifacts/codex-ktl-q5-13-s25'
$run="$dir/run-$([guid]::NewGuid().ToString('N').Substring(0,8))"
$p='game/Assets/_Project/World/Runtime/Procedural'
New-Item -ItemType Directory -Force "$run/$p" | Out-Null
$base=git show "764a752299:$p/KtlCover.cs"
if ($LASTEXITCODE) {throw 'Missing Q5-05'}
[IO.File]::WriteAllText((Join-Path (Get-Location) "$run/$p/KtlCover.cs"),($base -join "`n")+"`n")
git apply --directory="$run" "$dir/fields.patch"
if ($LASTEXITCODE) {throw 'Cannot apply fields.patch'}
($base -join "`n").Replace('namespace TileLab','namespace Before').Replace('static void Rasterize','public static void Rasterize') | Set-Content "$run/Before.cs"
Copy-Item "$dir/Partial.cs","$dir/Probe.cs","game/Assets/_Project/World/Runtime/Streaming/KtlReader.cs" $run
(Get-Content "$dir/Partial.cs" -Raw).Replace('namespace TileLab','namespace Before') | Set-Content "$run/OldPartial.cs"
Copy-Item "$dir/probe.csproj.txt" "$run/probe.csproj"
dotnet build $run -v:q
if ($LASTEXITCODE) {throw 'Roslyn'}
dotnet run --no-build --project $run
if ($LASTEXITCODE) {throw 'Mask mismatch'}
