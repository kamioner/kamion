"""B-201: keep the GIS regression step explicit and failure-sensitive."""

import shlex
from pathlib import Path

import yaml


def test_gis_worldgen_regressions():
    workflow = Path(__file__).resolve().parents[3] / ".github/workflows/ci.yml"
    gis = yaml.safe_load(workflow.read_text(encoding="utf-8"))["jobs"]["gis"]
    steps = [step for step in gis["steps"] if "tools/worldgen/tests/" in step.get("run", "")]
    assert len(steps) == 1
    step = steps[0]
    for scope in (gis, step):
        assert scope.get("continue-on-error", False) is False
        assert "if" not in scope
    assert shlex.split(step["run"]) == [
        "uv", "run", "--project", "tools/worldgen", "pytest", "-q",
        "tools/worldgen/tests/test_determinism_0173.py",
        "tools/worldgen/tests/test_perf_0281.py",
        "tools/worldgen/tests/test_profile_build_world.py",
    ]
