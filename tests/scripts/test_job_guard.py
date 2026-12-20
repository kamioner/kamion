from pathlib import Path
import shutil
import subprocess

import pytest


@pytest.fixture
def scripts(tmp_path):
    subprocess.run(["git", "init", "-q", str(tmp_path)], check=True)
    scripts = tmp_path / "scripts"
    jobs = scripts / "cli-jobs"
    jobs.mkdir(parents=True)
    for name in ("start-job.ps1", "assert-job-worktree.ps1"):
        shutil.copy(Path(__file__).parents[2] / "scripts/cli-jobs" / name, jobs)
    return scripts


@pytest.mark.parametrize("exit_code", [1, 0])
def test_launcher_stops_on_failed_creation_or_empty_directory(tmp_path, scripts, exit_code):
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


@pytest.mark.parametrize("tool", ["neon", "mistral", "codex", "grok"])
def test_generated_runner_rechecks_before_cli(tmp_path, scripts, tool):
    jobs = scripts / "cli-jobs"
    (jobs / "RULES.md").write_text("rules")
    output = tmp_path / "artifacts/test-job"
    output.mkdir(parents=True)
    (output / "task.md").write_text("task")
    work = tmp_path / ".claude/worktrees/test-job"
    work.mkdir(parents=True)
    # Synthetic Git metadata. No extra checkout or CLI process.
    subprocess.run(["git", "symbolic-ref", "HEAD", "refs/heads/test-job"], cwd=tmp_path, check=True)
    (work / ".git").write_text("gitdir: ../../../.git\n")
    subprocess.run(
        ["pwsh", "-NoProfile", "-Command",
         "function Start-Process { [pscustomobject]@{Id=0} }; "
         f"& ./scripts/cli-jobs/start-job.ps1 -Name test-job -Tool {tool}"],
        cwd=tmp_path, check=True,
    )
    runner = (output / "run.ps1").read_text(encoding="utf-8")
    prefix, separator, _ = runner.partition("Set-Location -LiteralPath")
    assert separator and "assert-job-worktree.ps1" in prefix
    (work / ".git").rename(work / "detached")
    result = subprocess.run(
        ["pwsh", "-NoProfile", "-Command", prefix], cwd=tmp_path,
        capture_output=True, text=True, errors="replace",
    )
    assert result.returncode != 0
    assert "Missing linked worktree" in result.stderr
