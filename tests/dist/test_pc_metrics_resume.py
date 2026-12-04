"""Build #11 uses the shared Windows identity before matching its saved report."""
import json
import shutil
import subprocess
from pathlib import Path

import pytest

from test_build_hygiene import SHA, make_build, pb

REPO = Path(__file__).resolve().parents[2]
PWSH = shutil.which("pwsh")


@pytest.mark.skipif(not PWSH, reason="PowerShell 7 required")
def test_build11_does_not_reuse_pass_after_player_data_change(tmp_path):
    build = make_build(tmp_path, "")
    assert pb.main([str(build), "--git-sha", SHA]) == 0
    script = tmp_path / "check-resume.ps1"
    script.write_text(r"""
param($Repo, $Exe, $RunDir)
$ErrorActionPreference = 'Stop'
. (Join-Path $Repo 'scripts/pc-metrics-run.ps1')
$ast = [System.Management.Automation.Language.Parser]::ParseFile(
    (Join-Path $Repo 'artifacts/build11-s25/measure.ps1'), [ref]$null, [ref]$null)
$read = $ast.Find({ param($node)
    $node -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -eq 'Read-Measurement'
}, $true)
. ([scriptblock]::Create($read.Extent.Text))
$WarmupSeconds = 5
$job = @{id='probe'; scene='knyszyn'; tier='High'; fps=60; dur=45; cls='zalecany'; extra=@()}
$identity = Get-PcMetricsBuildIdentity $Exe
$arguments = @(Get-PcMetricsLaunchArguments -OutDir $RunDir -Scene $job.scene -Tier $job.tier -Fps $job.fps `
    -DurationSeconds $job.dur -WarmupSeconds $WarmupSeconds -VSync 0 -Label "b11-$($job.id)" -Extra $job.extra)
New-Item -ItemType Directory -Path $RunDir | Out-Null
@{contentHash=$identity.contentHash; buildGitSha=$identity.buildGitSha; exeSha256=$identity.exeSha256;
    class=$job.cls; arguments=$arguments} | ConvertTo-Json | Set-Content (Join-Path $RunDir 'pc-metrics-meta.json')
$hashes = @{'Player.log'=$null; 'process.csv'=$null}
foreach ($name in 'run.json','frames.csv','memory.csv','pc-metrics-meta.json') {
    $path = Join-Path $RunDir $name
    if ($name -ne 'pc-metrics-meta.json') { Set-Content -LiteralPath $path -Value "header`nsample" }
    $hashes[$name] = (Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant()
}
@{verdict='PASS'; inputs_sha256=$hashes} | ConvertTo-Json | Set-Content (Join-Path $RunDir 'pc-report.json')
$before = (Read-Measurement $job $RunDir $identity).verdict
$frames = Join-Path $RunDir 'frames.csv'
$original = [IO.File]::ReadAllBytes($frames)
Set-Content -LiteralPath $frames -Value 'header'
$truncated = (Read-Measurement $job $RunDir $identity).verdict
[IO.File]::WriteAllBytes($frames, $original)
[IO.File]::WriteAllText((Join-Path (Split-Path $Exe -Parent) 'Kamion_Data/level0'), 'changed data')
try {
    $after = (Read-Measurement $job $RunDir (Get-PcMetricsBuildIdentity $Exe)).verdict
} catch {
    if ($_ -notmatch 'Kamion_Data') { throw }
    $after = 'REJECTED'
}
@{before=$before; truncated=$truncated; after=$after} | ConvertTo-Json -Compress
""", encoding="utf-8")
    result = subprocess.run(
        [PWSH, "-NoProfile", "-File", str(script), str(REPO), str(build / "Kamion.exe"), str(tmp_path / "run")],
        capture_output=True, timeout=60,
    )
    assert result.returncode == 0, result.stderr
    assert json.loads(result.stdout) == {"before": "PASS", "truncated": "UNVERIFIED_INPUTS", "after": "REJECTED"}
