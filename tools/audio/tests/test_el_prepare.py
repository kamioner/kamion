"""GR-O (mistral-naprawy-audio-narzedzia-s25): el_prepare must keep the "<ID> REGEN-02" prompt keys
of the fx entries when it reruns and preserves the fx group written by el_fx.py (ADR 0142).
Without the fix only the exact source_prompt_id key is copied and the REGEN-02 provenance is lost.
"""

import json

from el_prepare import keep_fx_prompts


def test_keep_fx_prompts_copies_regen02_keys():
    old = {
        "sfx": [
            {"name": "el_engine_stop_cab", "source_prompt_id": "ENG_STOP_CAB", "group": "fx"},
            {"name": "el_turbo_whine_loop", "source_prompt_id": "TURBO_WHISTLE_LOOP", "group": "fx"},
            {"name": "el_engine_ext_0600", "source_prompt_id": "ENG_EXT_OFF_600", "group": None},
        ],
        "prompts": {
            "ENG_STOP_CAB": {"id": "ENG_STOP_CAB", "batch": "REGEN-01"},
            "ENG_STOP_CAB REGEN-02": {"id": "ENG_STOP_CAB", "batch": "REGEN-02"},
            "TURBO_WHISTLE_LOOP REGEN-02": {"id": "TURBO_WHISTLE_LOOP", "batch": "REGEN-02"},
            "ENG_EXT_OFF_600": {"id": "ENG_EXT_OFF_600", "batch": "REGEN-01"},
            "UNRELATED REGEN-02": {"id": "UNRELATED", "batch": "REGEN-02"},
        },
    }
    man = {"prompts": {"ENG_STOP_CAB": {"id": "ENG_STOP_CAB", "batch": "rewritten by this run"}}}
    keep_fx_prompts(man, old)
    assert man["prompts"]["ENG_STOP_CAB REGEN-02"] == {"id": "ENG_STOP_CAB", "batch": "REGEN-02"}
    assert man["prompts"]["TURBO_WHISTLE_LOOP REGEN-02"] == {"id": "TURBO_WHISTLE_LOOP", "batch": "REGEN-02"}
    # the exact key is still copied (old behaviour kept)
    assert man["prompts"]["ENG_STOP_CAB"] == {"id": "ENG_STOP_CAB", "batch": "REGEN-01"}
    # non-fx entries do not pull prompts, unrelated REGEN-02 keys are not swept in
    assert "ENG_EXT_OFF_600" not in man["prompts"]
    assert "UNRELATED REGEN-02" not in man["prompts"]


def test_keep_fx_prompts_without_old_manifest_fields():
    man = {"prompts": {}}
    keep_fx_prompts(man, {})
    keep_fx_prompts(man, {"sfx": [{"source_prompt_id": "X", "group": "fx"}]})  # no prompts in old
    assert man["prompts"] == {}
    assert json.dumps(man)  # serialisable
