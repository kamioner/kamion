param($d='artifacts/codex-ktl-q5-12-s25')
$ErrorActionPreference='Stop'
$dir=(Get-ChildItem $d -Directory -Filter 'check-*' | Sort-Object LastWriteTime -Descending | Select-Object -First 1).FullName
$r='game/Assets/_Project/World/Runtime'
$dest="$dir/compile"
New-Item -ItemType Directory -Force $dest | Out-Null
Copy-Item "$d/Dependencies.txt" "$dest/Dependencies.cs"
Copy-Item "$dir/source/$r/Procedural/*.cs","$dir/new/*/*.cs","$r/Streaming/KtlReader.cs","$r/WorldInstanceSet.cs" $dest
git show "764a752299:$r/MiniJson.cs" | Set-Content "$dest/MiniJson.cs"
$project=(Get-Content "$d/check.csproj" -Raw).Replace('Exe','Library').Replace('*.cs;new/KtlWater.cs;new/*/*.cs','*.cs')
$ref=($project -split "`n" | Select-String 'UnityEngine.CoreModule').Line
$project.Replace('</ItemGroup>',$ref.Replace('CoreModule','ImageConversionModule')+'</ItemGroup>') | Set-Content "$dest/full.csproj"
dotnet build $dest -c Release
if ($LASTEXITCODE) {throw 'compile'}
