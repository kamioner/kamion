import csv

import pytest

from tyre_slip_scan import scan


@pytest.mark.parametrize(
    ("wheel_data", "coupled", "expected"),
    [
        pytest.param({"rear": (7, 0, 0), "T_a": (0, 1000, 1)}, None, 0, id="straight-trailer"),
        pytest.param({"rear": (3, 1000, 1)}, None, 0.5, id="solo-contact"),
        pytest.param({"rear": (10, 1000, 1), "T_a": (-3, 1000, 1)}, 1, 0.5, id="trailer-slip"),
        pytest.param({"rear": (7, 1000, 1), "T_a": (10, 1000, 0)}, 1, 0, id="trailer-airborne"),
        pytest.param({"rear": (7, 1000, 0)}, None, 0, id="solo-airborne"),
        pytest.param({"rear": (7, 0, 1)}, None, 0, id="solo-unloaded"),
        pytest.param({"front": (7, 1000, 1)}, None, 0, id="no-rear-wheels"),
        pytest.param({"rear": (3, 1000, None)}, None, 0.5, id="legacy-no-contact-column"),
        pytest.param({"rear": (3, 1000, 1), "T_a": (7, 1000, 1)}, 0, 0.5, id="uncoupled"),
    ],
)
def test_scrub_uses_loaded_wheels_from_selected_vehicle(tmp_path, wheel_data, coupled, expected):
    row = {"v_fwd": 2, "articulation_deg": 0}
    if coupled is not None:
        row["coupled"] = coupled
    for name, (angle, load, contact) in wheel_data.items():
        row.update({f"{name}_alpha_deg": angle, f"{name}_fz": load, f"{name}_slip": 0})
        if contact is not None:
            row[f"{name}_contact"] = contact
    trace = tmp_path / "trace.csv"
    with trace.open("w", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=list(row))
        writer.writeheader()
        writer.writerow(row)

    assert scan(trace)["scrub_v2"] == expected
