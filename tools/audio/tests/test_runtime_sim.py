import numpy as np
import pytest

from runtime_sim import LoopVoice
from synth_helpers import FS


@pytest.mark.parametrize("start_with_audio", [False, True], ids=["fresh", "playing"])
def test_loop_voice_empty_block_preserves_state_and_next_samples(start_with_audio):
    clip = np.array([1.0, -0.5, 0.25, 0.75])
    voice = LoopVoice(clip)
    control = LoopVoice(clip)
    if start_with_audio:
        voice.render(3, pitch=1.25, gain=0.4, fs=FS)
        control.render(3, pitch=1.25, gain=0.4, fs=FS)

    before = (voice.pos, voice.gain)
    empty = voice.render(0, pitch=2.0, gain=1.0, fs=FS)

    assert empty.shape == (0,)
    assert empty.dtype == np.float64
    assert (voice.pos, voice.gain) == before
    actual = voice.render(6, pitch=0.75, gain=0.7, fs=FS)
    expected = control.render(6, pitch=0.75, gain=0.7, fs=FS)
    np.testing.assert_array_equal(actual, expected)
    assert (voice.pos, voice.gain) == (control.pos, control.gain)
