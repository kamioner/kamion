import hashlib
import json
from pathlib import Path
import subprocess

import pytest


SCRIPT = Path(__file__).resolve().parents[2] / "artifacts/codex-bialystok-prep-s25/stage-tile.ps1"


@pytest.mark.parametrize("sizes, valid_sha, expected", [
    ((1, 1), True, "ok"),
    ((1, 2), True, "mismatch"),
    ((2, 1), True, "mismatch"),
    ((1, 1), False, "mismatch"),
    ((True, 1), True, "invalid"),
    ((1, 1.4), True, "invalid"),
    ((1, "1"), True, "invalid"),
    ((1, 1.0), True, "invalid"),
    ((0, 1), True, "invalid"),
    ((-1, 1), True, "invalid"),
    ((2**63, 1), True, "invalid"),
])
def test_duplicate_sizes(tmp_path, sizes, valid_sha, expected):
    scripts = tmp_path / "scripts"
    scripts.mkdir()
    (scripts / "worktree-paths.ps1").write_text("function Get-RegisteredWorktreePaths($Repo) { $Repo }")
    catalog = tmp_path / "Data/SourceManifests"
    catalog.mkdir(parents=True)
    rel = "Data/raw/osm/sample.bin"
    sample = tmp_path / rel
    sample.parent.mkdir(parents=True)
    sample.write_bytes(b"*")
    sha = hashlib.sha256(sample.read_bytes() if valid_sha else b"!").hexdigest()
    record = dict(local_path=rel, sha256=sha, size_bytes=1, godlo="A")
    (tmp_path / "queue.csv").write_text("tile\ntest\n")
    (tmp_path / "paczki-powiatowe.csv").write_text("region,status,paczka,teryt\ntest,LOKALNIE,test,01\n")
    (tmp_path / "arkusze.csv").write_text(
        "region,produkt,godło_1_5000,status\ntest,NMT,A,LOKALNIE\ntest,ORTO,A,LOKALNIE\n", encoding="utf-8"
    )
    pins = ["godlo,manifest,local_path,sha256"]
    for product, size in zip(("nmt", "orto"), sizes):
        manifest = f"gugik-{product}-test"
        pins.append(f"A,{manifest},{rel},{sha}")
        (catalog / f"{manifest}.json").write_text(json.dumps({"files": [dict(record, size_bytes=size)]}))
    (tmp_path / "cache.csv").write_text("\n".join(pins))
    (catalog / "gugik-test-01.json").write_text(json.dumps({"files": [record]}))
    (catalog / "osm-geofabrik-podlaskie.json").write_text(json.dumps(record))

    result = subprocess.run(
        ["pwsh", "-NoProfile", "-Command", "$ErrorActionPreference='Stop'; & '" +
         str(SCRIPT).replace("'", "''") + "' -Region test -Root . -Plan . -CacheRoot . -CheckOnly | ConvertTo-Json"],
        cwd=tmp_path, capture_output=True, encoding="utf-8", errors="replace",
    )
    if expected == "ok":
        assert result.returncode == 0, result.stderr
        summary = json.loads(result.stdout)
        assert (summary["Files"], summary["Bytes"]) == (1, 1)
    else:
        assert result.returncode != 0
        message = result.stderr + result.stdout
        assert rel in message
        assert ("size_bytes" in message) == (expected == "invalid")
