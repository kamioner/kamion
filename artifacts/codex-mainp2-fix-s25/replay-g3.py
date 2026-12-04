"""Replay the pytest assertions against an existing, provenance-checked G3 summary."""
import json
import sys
from pathlib import Path

import pytest


def replay(archive):
    provenance = json.loads((archive / "provenance.json").read_text(encoding="utf-8-sig"))
    if provenance["status"] != "verified":
        raise ValueError(f"{archive}: expected verified snapshot provenance")

    @pytest.fixture(scope="module")
    def summary():
        return json.loads((archive / "summary.json").read_text(encoding="utf-8-sig"))["segments"]

    test = Path("tests/physics/test_swept_path_gate3.py")
    # Override the module fixture before pytest discovers it.
    sys.path.insert(0, str(test.parent.resolve()))
    import test_swept_path_gate3

    test_swept_path_gate3.summary = summary
    return pytest.main(["-q", str(test)])


if __name__ == "__main__":
    raise SystemExit(replay(Path(sys.argv[1])))
