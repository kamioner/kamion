# Run from worktree root in PowerShell 7. Only local scratch, no assembly changes.
$ErrorActionPreference='Stop'
$r='C:\Users\matma\Documents\Claude\kamion'
$w="$r\scripts\cli-jobs\wgpy.cmd"
$a=$PSScriptRoot
$g='game/Assets/_Project'
$d=Join-Path $a ('offline-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path "$d/replay","$d/sim" | Out-Null
Copy-Item "$r/artifacts/codex-ktl-q5-07-s25/candidate/*.ktl" $d
Copy-Item "$r/artifacts/codex-ktl-q4-05-s25/deps/lz4" $d -Recurse
Copy-Item "$g/World/Runtime/Streaming/KtlReader.cs","$a/Replay.cs","$a/SceneContact.cs" "$d/replay"
Copy-Item "$g/Vehicle/Physics" "$d/sim" -Recurse
Copy-Item 'tools/physics-runner/Sim/DefinitionLoader.cs','tools/physics-runner/Sim/RigidBody6Dof.cs',"$a/Drive.cs" "$d/sim"
foreach ($target in 'sim','replay') {
    '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework><OutputType>Exe</OutputType></PropertyGroup></Project>' |
        Set-Content "$d/$target/$target.csproj" -Encoding ascii
}
$old=$env:PYTHONPATH
try {
    $env:PYTHONPATH="$d;tools/worldgen"
    foreach ($phase in 'before','after') {
        $flags=if ($phase -eq 'after') {'--fit'} else {''}
        cmd /c $w "$a/probe.py" $d $flags | Tee-Object "$a/$phase.log"
        if ($LASTEXITCODE) {throw "probe $phase"}
        Push-Location $d
        try {
            if ($phase -eq 'before') {
                dotnet run --project replay -- podlaskie-090-108.ktl podlaskie-092-092.ktl | Tee-Object "$a/replay.log"
                if ($LASTEXITCODE) {throw 'reader'}
            }
            dotnet run --project sim | Tee-Object "$a/drive-$phase.log"
            $code=$LASTEXITCODE
            if ($code -ne 0 -and ($phase -eq 'after' -or $code -ne 1)) {throw "drive $phase exit $code"}
        } finally {Pop-Location}
    }
} finally {$env:PYTHONPATH=$old}
