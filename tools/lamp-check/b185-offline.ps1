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
$update = 'near2 = min(near2, KamionFloorDistance2(dot(hz, hz), _KamionLampPos[li].w));'
$body = Extract $shader 'float KamionFloorDistance2\(float distance2, float weight\)\s*(\{[^}]+\})'
$body = $body.Replace('1.0','1f').Replace('max(','Mathf.Max(').Replace('_KamionLampFloor.w','Selection.NightFloorReachM')
if ([regex]::Matches($shader, [regex]::Escape($update)).Count -ne 2 -or !$shader.Contains('lerp(_KamionLampColor.w, 1.0, fade * fade)')) {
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

$original = 'near2 = MathF.Min(near2, dx * dx + dz * dz);'
if (!$source.Contains($original)) { throw 'Review Ground in b185-probe.cs.txt' }
$source = $source.Replace($original, 'near2 = MathF.Min(near2, Distance2(dx * dx + dz * dz, weight));')
$checks = @"
static float Distance2(float distance2, float weight) $body
foreach (float far in new[] { Selection.NightFloorFarClearLux, Selection.NightFloorFarOvercastLux })
foreach (float d in new[] { 0f, Selection.NightFloorReachM / 2, Selection.NightFloorReachM, Selection.NightFloorReachM * 2 })
{
    Require(Floor(Distance2(d*d, 0f), far) == Floor(1e8f, far), "absent", "floor", 0, 0);
    Require(Floor(Distance2(d*d, 1f), far) == Floor(d*d, far), "full", "floor", 0, 1);
}
"@
$source = $source.Replace('var heads =', "$checks`nvar heads =")
$probe = Join-Path $output 'b185-probe.cs'
Set-Content -LiteralPath $probe -Value $source -Encoding utf8
dotnet run --file $probe -- $output
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
$boundary = @(Import-Csv (Join-Path $output 'pule.csv') | Where-Object {
    $_.trace -eq 'granica' -and $_.sample -eq '1' -and $_.request -in '4','16'
})
if (($boundary.request -join ',') -ne '4,16') { throw 'Missing Low or High boundary sample' }
foreach ($row in $boundary) {
    if ($row.entries -ne '1' -or $row.exits -ne '1' -or
        $row.max_clear_floor_delta_lx -ne '0' -or $row.max_overcast_floor_delta_lx -ne '0') {
        throw "Night floor regression at pool limit $($row.request)"
    }
}
$boundary | Format-List
