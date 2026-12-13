import hashlib
import json
import subprocess
import sys
from pathlib import Path

from tools.refs import wave13_kadry


def test_m52_cli(tmp_path):
    manifest = tmp_path / "manifest.csv"
    manifest.write_text(
        "id,element,uwagi\n"
        "M52-001,znak P-25,dokument\n"
        "M52-029,kadr P-7a,estakada\n"
        'M52-057,kadr,"plik route/kopia.jpg w paczce ZIP, P-21a/b"\n'
        "M52-106,kadr P-23,plik files/inny.jpg w paczce ZIP\n"
        "M52-107,kadr,plik files/brak.jpg w paczce ZIP\n",
        encoding="utf-8-sig",
    )
    for name in ("jaroszowka/jar-01.jpg", "route/kopia.jpg"):
        path = tmp_path / name
        path.parent.mkdir()
        path.write_bytes(b"abc")
    (tmp_path / "inny.jpg").write_bytes(b"xyz")
    output = subprocess.check_output(
        [sys.executable, wave13_kadry.__file__, tmp_path, "--manifest", manifest]
    )
    report = json.loads(output)
    same = hashlib.sha256(b"abc").hexdigest()
    other = hashlib.sha256(b"xyz").hexdigest()
    assert set(report["groups"]) == {same, other}
    assert report["groups"][same] == [
        {"id": "M52-029", "file": "jaroszowka/jar-01.jpg", "markings": ["P-7a"]},
        {"id": "M52-057", "file": "route/kopia.jpg", "markings": ["P-21a", "P-21b"]},
    ]
    assert [item["id"] for item in report["groups"][other]] == ["M52-106"]
    assert report["missing"] == [{"id": "M52-107", "file": "brak.jpg", "markings": []}]
    assert report["skipped"] == ["M52-001"]
    print(output.decode())
