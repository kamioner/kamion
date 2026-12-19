from pathlib import Path
import shutil
import subprocess

import pytest


@pytest.mark.parametrize("exit_code", [1, 0])
def test_launcher_stops_on_failed_creation_or_empty_directory(tmp_path, exit_code):
    scripts = tmp_path / "scripts"
    jobs = scripts / "cli-jobs"
    jobs.mkdir(parents=True)
    for name in ("start-job.ps1", "assert-job-worktree.ps1"):
        shutil.copy(Path(__file__).parents[2] / "scripts/cli-jobs" / name, jobs)
    (scripts / "new-agent-worktree.ps1").write_text(
        "New-Item -ItemType Directory .claude/worktrees/test-job -Force\n"
        f"exit {exit_code}\n"
    )
    result = subprocess.run(
        ["pwsh", "-NoProfile", "-Command",
         "function Start-Process { throw 'unexpected launch' }; "
         "& ./scripts/cli-jobs/start-job.ps1 -Name test-job"],
        cwd=tmp_path, capture_output=True, text=True, errors="replace",
    )
    assert result.returncode != 0
    expected = "Worktree test-job failed" if exit_code else "Missing linked worktree"
    assert expected in result.stderr, result.stderr
    assert not (tmp_path / "artifacts/test-job/run.ps1").exists()
