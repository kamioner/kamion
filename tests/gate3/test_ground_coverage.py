"""Ground-probe coverage and object placement are independent Gate 3 checks."""
import importlib.util
from pathlib import Path

import pytest

pytest.importorskip("PIL.Image")
REPO = Path(__file__).resolve().parents[2]
spec = importlib.util.spec_from_file_location("gate3_evidence", REPO / "scripts" / "gate3_evidence.py")
ge = importlib.util.module_from_spec(spec)
spec.loader.exec_module(ge)


@pytest.fixture
def audit():
    return {
        "ground_check": {
            "renderers_checked": 0, "renderers_no_ground": 0,
            "renderers_floating": 0, "renderers_sunk": 0,
            "instances_probed": 0, "instances_no_ground": 0,
            "instances_floating": 0, "instances_sunk": 0,
        },
        "offenders": [],
    }


@pytest.mark.parametrize(("probed", "missed", "hits", "verdict"), [
    (0, 0, 0, "PASS"),
    (5, 5, 0, "FAIL"),
    (5, 0, 5, "PASS"),
    (5, 4, 1, "PASS"),
])
def test_instance_coverage(audit, probed, missed, hits, verdict):
    audit["ground_check"].update(instances_probed=probed, instances_no_ground=missed)
    result = ge.check_ground(audit)
    assert result["verdict"] == verdict
    assert result["instances_probed"] == probed
    assert result["instances_no_ground"] == missed
    assert result["instances_ground_hits"] == hits
    assert result["failing_prototypes"] == []


@pytest.mark.parametrize(("renderer_misses", "instance_misses"), [(5, 0), (0, 5)])
def test_zero_coverage_fails_even_with_hits_in_other_group(audit, renderer_misses, instance_misses):
    audit["ground_check"].update(
        renderers_checked=5, renderers_no_ground=renderer_misses,
        instances_probed=5, instances_no_ground=instance_misses,
    )
    assert ge.check_ground(audit)["verdict"] == "FAIL"


@pytest.mark.parametrize(("name", "floating", "sunk", "above", "depth", "verdict"), [
    ("bollard", 1, 0, 0.4, 0.0, "FAIL"),
    ("bollard", 0, 1, 0.0, 0.8, "FAIL"),
    ("signal_head", 1, 0, 0.4, 0.0, "PASS"),
    ("tree_oak", 0, 1, 0.0, 0.8, "PASS"),
])
def test_placement_and_exemptions_with_ground_hits(audit, name, floating, sunk, above, depth, verdict):
    audit["ground_check"].update(instances_probed=5, instances_floating=floating, instances_sunk=sunk)
    audit["prototype_ground"] = [{
        "name": name, "floating": floating, "sunk": sunk,
        "max_bottom_above_ground_m": above, "max_sunk_depth_m": depth,
    }]
    result = ge.check_ground(audit)
    assert result["instances_ground_hits"] == 5
    assert result["verdict"] == verdict
    placement = "failing_prototypes" if verdict == "FAIL" else "exempt_prototypes"
    assert [row["name"] for row in result[placement]] == [name]


@pytest.mark.parametrize("kind", ["floating", "sunk"])
@pytest.mark.parametrize("example_retained", [True, False])
def test_renderer_counts_fail_independently_of_examples(audit, kind, example_retained):
    audit["ground_check"].update(renderers_checked=2)
    audit["ground_check"][f"renderers_{kind}"] = 1
    example = {"kind": f"renderer_{kind}", "name": "fixture/renderer"}
    audit["offenders"] = [example] if example_retained else []

    result = ge.check_ground(audit)

    assert result["verdict"] == "FAIL"
    assert result[f"renderers_{kind}"] == 1
    assert result["failing_renderers"] == audit["offenders"]
