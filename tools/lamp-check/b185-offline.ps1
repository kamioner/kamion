# Runs the production selector and optics in a synthetic street, without Unity.
param([string]$OutputDir = 'artifacts/s25-g2-nocna-pula-low/probe')
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path "$PSScriptRoot/../..").Path
$output = (New-Item -ItemType Directory -Force $OutputDir).FullName
$sky = "$repo/game/Assets/_Project/Rendering/Runtime/Sky"
$lamps = (Get-Content "$sky/StreetLamps.cs" -Raw).Replace("`r`n", "`n")
$optics = (Get-Content "$sky/StreetLampOptics.cs" -Raw).Replace("`r`n", "`n")

function Extract($source, $pattern) {
    $match = [regex]::Match($source, $pattern)
    if (!$match.Success) { throw "Production source changed: $pattern" }
    $match.Groups[1].Value
}

$constants = foreach ($name in 'MaxPools','PoolFocusAheadM','DownIntensityCd','NightFloorLux','NightFloorReachM','NightFloorFarClearLux') {
    Extract $lamps "(public const (?:int|float) $name\b[^;]+;)"
}
$focus = Extract $lamps '(public static float PoolFocusAhead\(int pools\)[^;]+;)'
$interval = Extract $lamps 'm_NextPick = Time.unscaledTime \+ ([^;]+);'
$refresh = Extract $lamps '(Vector3 fwd = cam.transform.forward;[\s\S]+?PoolCount = used;)'
$limit = Extract $lamps '(Mathf.Min\(QualityProfileApplier.Current.lampPools, MaxPools\))'
$pick = Extract $lamps '(void EnsurePick\(int n\)\n        \{[\s\S]+?\n        \})'
$nearest = Extract $lamps '(void PickNearest\(Vector3 p, int n\)[\s\S]+?float\[\] m_Dist = new float\[0\];)'
$ground = Extract $optics '(public const float AlongRadiusH[\s\S]+?return i0Cd \* RelativeIntensity[^;]+;\n        \})'
$shader = Get-Content "$repo/game/Assets/_Project/Rendering/Shaders/KamionLampPools.hlsl" -Raw
$floor = Extract $shader '(float fade = saturate\(1\.0 - near2 / max\(_KamionLampFloor\.w \* _KamionLampFloor\.w, 1\.0\)\);)'
if (!$shader.Contains('near2 = min(near2, dot(hz, hz));') -or !$shader.Contains('lerp(_KamionLampColor.w, 1.0, fade * fade)')) {
    throw 'Night floor changed. Review the offline ground calculation.'
}
$floor = $floor.Replace('1.0','1f').Replace('saturate','Mathf.Clamp01').Replace('max(','Mathf.Max(').Replace('_KamionLampFloor.w','Selection.NightFloorReachM')
$source = (Get-Content "$PSScriptRoot/b185-probe.cs.txt" -Raw).
    Replace('s_Axes = [];', 's_Axes = new Vector4[heads.Length];').
    Replace('/* CONSTANTS */', ($constants -join "`n")).
    Replace('/* FOCUS */', $focus).
    Replace('/* INTERVAL */', $interval).
    Replace('/* REFRESH */', $refresh).
    Replace('/* LIMIT */', $limit.Replace('QualityProfileApplier.Current.lampPools', 'request')).
    Replace('/* PICK */', "$pick`n$nearest").
    Replace('/* OPTICS */', $ground).
    Replace('/* FLOOR */', $floor)

$probe = Join-Path $output 'b185-probe.cs'
Set-Content -LiteralPath $probe -Value $source -Encoding utf8
dotnet run --file $probe -- $output
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
