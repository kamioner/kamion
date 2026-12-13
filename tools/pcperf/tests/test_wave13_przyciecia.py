"""B-252: background CPU can disappear and recover within one run."""
import json
import sys
from pathlib import Path

import pytest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import pacing_attribution as pa  # noqa: E402


@pytest.mark.parametrize("middle_gpu,contended,unsampled", [
    ("P0", {}, {"cpu_other_unavailable": 1}),
    ("P8", {"gpu_P8": 1}, {}),
])
def test_other_cpu_recovers_at_zero(tmp_path, middle_gpu, contended, unsampled):
    (tmp_path / "frametimes.csv").write_text(
        "t_s,frame_ms\n10.2,50\n11.2,55\n12.2,60\n", encoding="utf-8",
    )
    (tmp_path / "sysload.csv").write_text(
        "t_game_s,cpu_other_pct,gpu_pstate\n"
        "10.5,4,P0\n"
        f"11.5,,{middle_gpu}\n"
        "12.5,0,P0\n",
        encoding="utf-8",
    )
    output = tmp_path / "pacing.json"
    assert pa.main([str(tmp_path), "--offset-s", "0", "--json", str(output)]) == 0
    report = json.loads(output.read_text(encoding="utf-8"))

    assert report["slow"] == 3
    assert report["slow_clean"] == 2
    assert report["clean_slow"] == [[10.2, 50, 4], [12.2, 60, 0]]
    assert report["slow_contended"] == sum(contended.values())
    assert report["slow_unsampled"] == sum(unsampled.values())
    assert report["reasons"] == contended
    assert report["unsampled_reasons"] == unsampled
