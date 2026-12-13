"""B-227: both recorded sessions predate the collector update."""

from pathlib import Path

import pytest

from test_collect_logs import SHELLS, build_pair, collect
from test_postbuild_windows import SHA, make_build, pb


@pytest.mark.parametrize("shell", SHELLS, ids=lambda shell: Path(shell).stem)
@pytest.mark.parametrize("truncated", [False, True], ids=["complete", "previous-without-boot"])
def test_log_builds_after_collector_update(tmp_path, shell, truncated):
    _, _, previous_boot, current_boot = build_pair(tmp_path)
    collector = make_build(tmp_path / "collector", {"Kamion_Data/level0": b"collector update"})
    manifest = pb.data_manifest(collector)
    collector_sha = "abc123def0"
    pb.write_build_id(collector, manifest, collector_sha)
    collector_hash = pb.build_id(manifest, collector_sha)["contentHash"]
    current_hash = current_boot.split("content=")[1].split()[0]
    previous_hash = previous_boot.split("content=")[1].split()[0]
    assert len({collector_hash, current_hash, previous_hash}) == 3

    previous = previous_boot + "previous session ended\n"
    expected_previous = f"git {SHA} content {previous_hash} (differs from collector)"
    if truncated:
        previous = previous.removeprefix(previous_boot)
        expected_previous = "unknown (no [BOOT] identity)"

    report = collect(tmp_path / "session", shell, collector, current_boot, previous)
    prefixes = ("COLLECTOR_BUILD", "FILE_BUILD logs/Player")
    assert [line for line in report.splitlines() if line.startswith(prefixes)] == [
        f"COLLECTOR_BUILD git {collector_sha} content {collector_hash}",
        f"FILE_BUILD logs/Player.log : git {SHA}-dirty content {current_hash} (differs from collector)",
        f"FILE_BUILD logs/Player-prev.log : {expected_previous}",
    ]
