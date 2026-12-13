"""Offline regression for text query reporting."""
import json
import sys
from pathlib import Path
from unittest.mock import Mock

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools" / "refs"))
import open_sources as src  # noqa: E402


def test_query_outcomes_after_exhausted_retries(tmp_path, monkeypatch):
    session = Mock()
    hit = {"id": "sample", "license": "cc0", "url": "https://example.invalid/photo"}
    session.get.side_effect = [
        *[Mock(status_code=504, headers={}) for _ in range(3)],
        Mock(status_code=200, json=lambda: {"results": []}),
        Mock(status_code=200, json=lambda: {"results": [hit]}),
        Mock(status_code=200, content=b"sample"),
    ]
    http = src.rc.Http(session=session, min_interval=0, sleep=lambda _: None,
                       retries=2, headers={"X-Test": "private"})
    monkeypatch.setattr(src.rc, "montages_for", lambda *args: 0)
    art = tmp_path / "report"
    queries = ["https://example.invalid/query", "empty", "last"]
    args = src.build_parser().parse_args([
        "--source", "openverse", "--out", str(tmp_path / "raw"), "--art", str(art),
        "--query", *queries,
    ])
    entries = src.run(args, http=http, points=[])
    assert entries["ovsample"]["query"] == "last"
    assert [call.kwargs["params"]["q"] for call in session.get.call_args_list[:-1]] == [
        queries[0], queries[0], queries[0], "empty", "last",
    ]
    assert json.loads((art / "query_results.json").read_text(encoding="utf-8")) == [
        {"shot": 100, "status": "error", "candidates": None},
        {"shot": 101, "status": "empty", "candidates": 0},
        {"shot": 102, "status": "success", "candidates": 1},
    ]
