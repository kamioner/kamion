import numpy as np
import pytest

from tools.telemetry import plot


@pytest.mark.parametrize(
    ("middle", "field"),
    [("1", "missing field 'speed_kmh'"), ("1,4,9", "unexpected field #3")],
)
def test_invalid_row_width_reports_line_and_field(tmp_path, capsys, middle, field):
    path = tmp_path / "trace.csv"
    path.write_text(f"t,speed_kmh\n0,1\n{middle}\n2,7\n", encoding="utf-8")
    out = tmp_path / "plots"

    with pytest.raises(plot.TelemetryFormatError) as error:
        plot.load(path)
    assert f"{path}: line 3: {field}" in str(error.value)
    assert plot.main([str(path), "--out", str(out)]) == 2
    assert capsys.readouterr().err.strip() == str(error.value)
    assert not out.exists()


def test_full_trace_retains_samples_and_literal_metadata(tmp_path):
    path = tmp_path / "trace.csv"
    path.write_text(
        't,speed_kmh,config_id,commit,trailer_a_lat\n'
        '0,1,"tractor, trailer",0012345,0.2\n'
        '1,4,"tractor, trailer",0012345,0.3\n'
        '2,7,"tractor, trailer",0012345,0.1\n',
        encoding="utf-8",
    )

    cols, meta = plot.load(path)

    np.testing.assert_array_equal(cols["t"], [0, 1, 2])
    np.testing.assert_array_equal(cols["speed_kmh"], [1, 4, 7])
    np.testing.assert_array_equal(cols["trailer_a_lat"], [0.2, 0.3, 0.1])
    assert meta == {"config_id": "tractor, trailer", "commit": "0012345"}
    for name in plot.RUNNER_ONLY_COLUMNS:
        assert len(cols[name]) == 3
        if name != "trailer_a_lat":
            assert np.isnan(cols[name]).all()
