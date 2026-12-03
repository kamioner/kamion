import numpy as np
import pytest

from wiper_timing import Event, friction, friction_marks, load_cycles, measure


def test_friction_marks_follow_high_frequency_bursts():
    rate = 8000
    t = np.arange(rate) / rate
    motor = np.sin(2 * np.pi * 120 * t)
    bursts = sum(np.exp(-((t - center) / 0.045) ** 2) for center in (0.25, 0.75))
    samples = motor + bursts * np.sin(2 * np.pi * 1500 * t)

    envelope = friction(samples, rate)
    outbound, trough, returning = np.array(friction_marks(envelope)) / rate

    assert outbound == pytest.approx(0.25, abs=0.005)
    assert returning == pytest.approx(0.75, abs=0.005)
    assert 0.45 <= trough <= 0.55
    assert envelope[rate // 2] < envelope[rate // 4] / 100


@pytest.mark.parametrize("cycle_ms", (1200, 800))
def test_pitch_scales_sweep_cues_and_park_click_uses_park_event(cycle_ms):
    start = Event("start", 1200, 0, cycle_ms)
    reverse = Event("reverse", start.ms + cycle_ms / 2 + 1, 0.501, cycle_ms)
    park = Event("park", start.ms + cycle_ms + 1, 0, cycle_ms)
    envelope = np.full(1200, 0.5)
    envelope[[300, 600, 900]] = [1, 0.1, 1]
    click = np.zeros(100)
    click[3] = -1

    result = measure((start, reverse, park), (1000, envelope), (1000, click))

    assert result["pitch"] == pytest.approx(1200 / cycle_ms)
    assert result["out_after_start_ms"] == pytest.approx(cycle_ms / 4)
    assert result["trough_from_reverse_ms"] == pytest.approx(-1)
    assert result["return_from_reverse_ms"] == pytest.approx(cycle_ms / 4 - 1)
    assert result["return_from_park_ms"] == pytest.approx(-cycle_ms / 4 - 1)
    assert result["click_after_park_ms"] == 3


def test_off_rejects_audio_triggers(tmp_path):
    trace = tmp_path / "events.csv"
    trace.write_text("scenario,event,t_ms,phase,cycle_ms\nOff,start,0,0,1200\n", encoding="utf-8")
    with pytest.raises(ValueError, match="Off emitted events"):
        load_cycles(trace)
