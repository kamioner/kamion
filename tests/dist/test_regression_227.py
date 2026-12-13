"""B-227: both recorded sessions predate the collector update."""

from pathlib import Path

import pytest

from test_collect_logs import SHELLS, boot_line, collect
from test_postbuild_windows import make_build, pb


@pytest.mark.parametrize("shell", SHELLS, ids=lambda shell: Path(shell).stem)
@pytest.mark.parametrize("truncated", [False, True], ids=["complete", "previous-without-boot"])
def test_log_builds_after_collector_update(tmp_path, shell, truncated):
    previous_sha, previous_hash = "1111111111", "a" * 12
    current_sha, current_hash = "2222222222", "b" * 12
    previous_boot = boot_line({"gitSha": previous_sha, "contentHash": previous_hash})
    current_boot = boot_line({"gitSha": current_sha, "contentHash": current_hash})
    collector = make_build(tmp_path / "collector", {"Kamion_Data/level0": b"collector update"})
    manifest = pb.data_manifest(collector)
    collector_sha = "abc123def0"
    pb.write_build_id(collector, manifest, collector_sha)
    collector_hash = pb.build_id(manifest, collector_sha)["contentHash"]
    assert len({collector_hash, current_hash, previous_hash}) == 3

    previous = previous_boot + "previous session ended\n"
    expected_previous = f"git {previous_sha} content {previous_hash} (differs from collector)"
    if truncated:
        previous = previous.removeprefix(previous_boot)
        expected_previous = "unknown (no [BOOT] identity)"

    report = collect(tmp_path / "session", shell, collector, current_boot, previous)
    prefixes = ("COLLECTOR_BUILD", "FILE_BUILD logs/Player")
    assert [line for line in report.splitlines() if line.startswith(prefixes)] == [
        f"COLLECTOR_BUILD git {collector_sha} content {collector_hash}",
        f"FILE_BUILD logs/Player.log : git {current_sha} content {current_hash} (differs from collector)",
        f"FILE_BUILD logs/Player-prev.log : {expected_previous}",
    ]

