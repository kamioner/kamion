"""Ground-probe coverage and object placement are independent Gate 3 checks."""
import importlib.util
import json
from pathlib import Path
import subprocess
import sys

import pytest

Image = pytest.importorskip("PIL.Image")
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


@pytest.mark.parametrize(("kind", "total", "names", "code", "difference"), [
    ("floating", 1, [], 1, -1),
    ("sunk", 1, [], 1, -1),
    ("floating", 1, None, 1, -1),
    ("floating", 0, ["signal_head"], 1, 1),
    ("floating", 2, ["signal_head"], 1, -1),
    ("floating", 2, ["signal_head", "bollard"], 1, 0),
    ("sunk", 1, ["bollard"], 1, 0),
    ("floating", 1, ["signal_head"], 0, 0),
    ("sunk", 1, ["tree_oak"], 0, 0),
    ("floating", 0, None, 0, 0),
])
def test_instance_defect_totals_in_cli(run_ground_cli, valid_audit, kind, total, names, code, difference):
    audit = json.loads(valid_audit.read_text(encoding="utf-8"))
    counter = f"instances_{kind}"
    audit["ground_check"].update(instances_probed=2 if total or names else 0)
    audit["ground_check"][counter] = total
    if names is not None:
        audit["prototype_ground"] = [
            {"name": name, "floating": int(kind == "floating"), "sunk": int(kind == "sunk"),
             "max_bottom_above_ground_m": 0.4 if kind == "floating" else 0.0,
             "max_sunk_depth_m": 0.8 if kind == "sunk" else 0.0}
            for name in names
        ]
    ground, markdown = run_ground_cli(audit, code)
    assert ground["instances_ground_hits"] == audit["ground_check"]["instances_probed"]
    if difference:
        assert ground["instance_count_mismatches"] == {
            counter: {"audit_total": total, "prototype_sum": total + difference, "difference": difference},
        }
        assert f"`{counter}`: audit total {total}, `prototype_ground` sum {total + difference}" in markdown
        assert f"difference (prototype sum − audit total) {difference:+d}" in markdown
        assert ground["exempt_prototypes"] == []
    else:
        assert ground["instance_count_mismatches"] == {}
        assert "FAIL instance count mismatch" not in markdown


@pytest.mark.parametrize(("probed", "missed", "floating", "sunk", "code", "exempt"), [
    (3, 1, 1, 1, 0, ["signal_head", "tree_oak"]),
    (3, 2, 1, 1, 1, []),
    (0, 0, 1, 1, 1, []),
    (3, 2, 2, 0, 1, []),
    (3, 2, 0, 2, 1, []),
    (0, 0, 0, 0, 0, []),
])
def test_instance_defects_fit_ground_hits(
    run_ground_cli, valid_audit, probed, missed, floating, sunk, code, exempt,
):
    audit = json.loads(valid_audit.read_text(encoding="utf-8"))
    audit["ground_check"].update(
        instances_probed=probed, instances_no_ground=missed,
        instances_floating=floating, instances_sunk=sunk,
    )
    audit["prototype_ground"] = []
    if floating:
        audit["prototype_ground"].append({
            "name": "signal_head", "floating": floating, "sunk": 0,
            "max_bottom_above_ground_m": 0.4,
        })
    if sunk:
        audit["prototype_ground"].append({
            "name": "tree_oak", "floating": 0, "sunk": sunk,
            "max_bottom_above_ground_m": 0, "max_sunk_depth_m": 0.8,
        })

    ground, markdown = run_ground_cli(audit, code)
    hits = probed - missed
    assert ground["instances_ground_hits"] == hits
    assert ground["probe_count_errors"] == ground["instance_count_mismatches"] == {}
    assert ground["uncovered_groups"] == []
    assert [row["name"] for row in ground["exempt_prototypes"]] == exempt
    if code:
        assert ground["instance_defect_count_error"] == {
            "instances_floating": floating, "instances_sunk": sunk,
            "instances_probed": probed, "instances_no_ground": missed,
            "instances_ground_hits": hits,
        }
        assert (f"FAIL instance defect counts: {floating} floating + {sunk} sunk "
                f"exceed {hits} ground hits ({probed} attempts, {missed} misses).") in markdown
    else:
        assert ground.get("instance_defect_count_error") is None
        assert "FAIL instance defect counts" not in markdown


@pytest.fixture
def run_ground_cli(tmp_path, valid_audit):
    region = tmp_path / "Data/Regions/test"
    region.mkdir(parents=True)
    (region / "gate3_cameras.json").write_text('{"cameras": [{"id": "eye"}]}', encoding="utf-8")
    frames = {}
    for light, colour in (("clear", "gray"), ("overcast", "silver")):
        render = tmp_path / "renders" / f"High-{light}" / "eye.png"
        render.parent.mkdir(parents=True)
        Image.new("RGB", (4, 4), colour).save(render)
        frames[render] = render.read_bytes()

    def run(audit, code):
        valid_audit.write_text(json.dumps(audit), encoding="utf-8")
        report_path = tmp_path / "gate3-evidence.json"
        markdown_path = tmp_path / "gate3-evidence.md"
        report_path.write_text('{"overall": "PASS"}', encoding="utf-8")
        markdown_path.write_text("stale PASS", encoding="utf-8")
        cli = subprocess.run(
            [sys.executable, "-B", str(REPO / "scripts/gate3_evidence.py"), "--repo", str(tmp_path),
             "--out", str(tmp_path), "--phone-dir", str(tmp_path / "phone"), "--region", "test",
             "--tiers", "High", "--lightings", "clear,overcast"],
            capture_output=True, text=True, check=False,
        )
        assert cli.returncode == code, cli.stderr
        result = json.loads(report_path.read_text(encoding="utf-8"))
        markdown = markdown_path.read_text(encoding="utf-8")
        assert "stale PASS" not in markdown
        assert result["checks"]["editor_renders_complete"]["rendered"] == len(frames)
        assert {path: path.read_bytes() for path in frames} == frames
        ground = result["checks"]["objects_vs_terrain"]
        assert result["overall"] == ground["verdict"] == ("FAIL" if code else "PASS")
        assert all(verdict == "PASS" for key, verdict in result["verdicts"].items() if key != "objects_vs_terrain")
        return ground, markdown

    return run


MISSING = object()


@pytest.mark.parametrize(("section", "field"), [
    ("ground_check", "renderers_floating"),
    ("ground_check", "renderers_sunk"),
    ("ground_check", "instances_floating"),
    ("ground_check", "instances_sunk"),
    ("prototype_ground[0]", "floating"),
    ("prototype_ground[0]", "sunk"),
])
@pytest.mark.parametrize("value", [-1, False, True, "1", 0.5, 1.0, None, MISSING])
def test_invalid_defect_counts(audit, section, field, value):
    row = {"name": "signal_head", "floating": 0, "sunk": 0, "max_bottom_above_ground_m": 0.4}
    audit["prototype_ground"] = [row]
    counts = audit["ground_check"] if section == "ground_check" else row
    expected = {"prototype": row["name"]} if counts is row else {}
    if value is MISSING:
        del counts[field]
    else:
        counts[field] = value
        expected["value"] = value

    ground = ge.check_ground(audit)

    assert ground["verdict"] == "FAIL"
    assert json.dumps(ground["defect_count_errors"], sort_keys=True) == json.dumps(
        {f"{section}.{field}": expected}, sort_keys=True,
    )
    assert ground["exempt_prototypes"] == []


@pytest.mark.parametrize("case", ["negative_renderer", "boolean_renderer", "cancelled_instance"])
def test_invalid_defect_counts_replace_cli_reports(run_ground_cli, valid_audit, case):
    audit = json.loads(valid_audit.read_text(encoding="utf-8"))
    counts = audit["ground_check"]
    counts.update(renderers_checked=2, renderers_no_ground=1, instances_probed=2, instances_no_ground=1)
    if case == "cancelled_instance":
        counts.update(instances_floating=1, instances_sunk=-1)
        audit["prototype_ground"] = [{"name": "bollard", "floating": 1, "sunk": -1,
                                      "max_bottom_above_ground_m": 0.4}]
        diagnostics = [("ground_check.instances_sunk", "", -1),
                       ("prototype_ground[0].sunk", " (prototype `bollard`)", -1)]
    else:
        value = -1 if case == "negative_renderer" else False
        counts["renderers_floating"] = value
        if case == "negative_renderer":
            audit["offenders"] = [{"kind": "renderer_floating", "name": "fixture/renderer", "detail": "0.4 m"}]
        diagnostics = [("ground_check.renderers_floating", "", value)]

    ground, markdown = run_ground_cli(audit, 1)

    assert ground["instances_ground_hits"] == 1
    assert ground["instance_count_mismatches"] == {}
    assert ground["instance_defect_count_error"] is None
    for field, prototype, value in diagnostics:
        assert f"- FAIL placement count `{field}`{prototype}: raw value `{json.dumps(value)}`" in markdown


@pytest.mark.parametrize(("group", "attempts_field", "misses_field"), [
    ("renderers", "renderers_checked", "renderers_no_ground"),
    ("instances", "instances_probed", "instances_no_ground"),
])
@pytest.mark.parametrize(("counter", "value"), [
    ("misses", 3), ("misses", -1), ("misses", False), ("misses", "1"),
    ("misses", MISSING), ("attempts", MISSING), ("attempts", -1),
    ("attempts", True), ("attempts", 2.0), ("attempts", None),
])
def test_invalid_probe_counts_in_cli(run_ground_cli, valid_audit, group, attempts_field, misses_field, counter, value):
    audit = json.loads(valid_audit.read_text(encoding="utf-8"))
    counts = audit["ground_check"]
    counts.update(renderers_checked=2, renderers_no_ground=1, instances_probed=2, instances_no_ground=1)
    field = attempts_field if counter == "attempts" else misses_field
    if value is MISSING:
        del counts[field]
    else:
        counts[field] = value
    expected_counts = {key: counts[key] for key in (attempts_field, misses_field) if key in counts}
    ground, markdown = run_ground_cli(audit, 1)

    assert set(ground["probe_count_errors"]) == {group}
    error = ground["probe_count_errors"][group]
    assert json.dumps(error["counts"]) == json.dumps(expected_counts)
    assert field in error["reason"]
    assert f"- FAIL {group} probe counts:" in markdown
    assert f"Raw counts: `{json.dumps(expected_counts)}`" in markdown
    assert ground["uncovered_groups"] == []
    if group == "instances":
        assert ground["instances_ground_hits"] is None
        assert "Instances: coverage unavailable" in markdown
        assert "Renderers: 2 checked, 1 without ground" in markdown
    else:
        assert ground["instances_ground_hits"] == 1
        assert "Renderers: coverage unavailable" in markdown
        assert "Instances: 1/2 ground hits" in markdown


def test_instance_defect_totals_use_rows_beyond_report_cap(audit):
    audit["ground_check"].update(instances_probed=41, instances_floating=41)
    audit["prototype_ground"] = [
        {"name": f"signal_head_{index}", "floating": 1, "sunk": 0, "max_bottom_above_ground_m": 0.4}
        for index in range(41)
    ]

    result = ge.check_ground(audit)

    assert result["verdict"] == "PASS"
    assert result["instance_count_mismatches"] == {}
    assert len(result["exempt_prototypes"]) == 40
