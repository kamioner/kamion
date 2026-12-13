"""B-237: synthetic photometric trends must follow camera identity."""
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools/refs"))
from sbs_report import trend_between


def _sample(camera, pose, distance, luma, contrast):
    size = dict(source_size_px=[1280, 960], analysis_size_px=[1280, 960], gradient_width_px=640)
    return dict(
        camera=camera, pose_confidence="A", pose_signature=pose * 64,
        comparison_sha256="a" * 64, mask_signature="b" * 64,
        metric_definition="v2", tier="High", lighting="clear",
        photometric_use=True, photometry={"status": "REVIEWED_SAMPLES"},
        histogram_l1_distance=distance,
        photo=dict(size, asphalt_luma_mean_srgb_estimate=70, rms_contrast_srgb=0.5),
        render=dict(size, asphalt_luma_mean_srgb_estimate=luma, rms_contrast_srgb=contrast),
    )


def test_trend_matches_only_unchanged_pose_in_reversed_order():
    stable = _sample("sbs-stable", "c", 0.5, 90, 0.8)
    moved = _sample("sbs-moved", "d", 0.1, 70, 0.5)
    updated = _sample("sbs-stable", "c", 0.3, 75, 0.6)
    displaced = _sample("sbs-moved", "e", 0.9, 150, 0.9)

    trend = trend_between([stable, moved], [displaced, updated])
    assert trend == trend_between([stable, moved], [updated, displaced])
    assert trend["status"] == "COMPARABLE_SAMPLES"
    assert trend["pairs"] == 1
    assert trend["camera_ids"] == ["sbs-stable"]
    assert trend["skipped"] == {"POSE_CHANGED": 1}
    assert trend["median_changes"] == {
        "histogram_l1_change": -0.2,
        "asphalt_luma_error_change": -15,
        "contrast_error_change": -0.2,
    }


def test_trend_without_comparable_pairs_has_no_medians():
    before = _sample("sbs-moved", "d", 0.1, 70, 0.5)
    after = _sample("sbs-moved", "e", 0.9, 150, 0.9)

    trend = trend_between([before], [after])
    assert trend["status"] == "NO_COMPARABLE_SAMPLES"
    assert trend["pairs"] == 0
    assert trend["camera_ids"] == []
    assert trend["skipped"] == {"POSE_CHANGED": 1}
    assert trend["median_changes"] == {}
