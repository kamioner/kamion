"""B-171: retry a local publication after the staged manifest write fails."""
import hashlib
import json
from pathlib import Path
from zipfile import ZipFile

from test_package_windows import make_build, pw, zname


def test_retry_same_name_after_manifest_write_failure(tmp_path, monkeypatch, capsys):
    build = make_build(tmp_path)
    out = tmp_path / "dist"
    argv = [str(build), "--out-dir", str(out)]
    archive = out / f"{zname(build)}.zip"
    manifest = archive.with_suffix(".json")
    checksum = archive.with_suffix(".zip.sha256")
    assert pw.main(argv) == 0
    before = {p: p.read_bytes() for p in (archive, manifest, checksum)}

    # The runtime is packaged but does not affect the Kamion_Data hash in the name.
    runtime = build / "UnityPlayer.dll"
    member = f"{archive.stem}/{runtime.name}"
    runtime.write_bytes(b"MZ failed publication")
    write_text = Path.write_text

    def fail_manifest(path, *args, **kwargs):
        if path.name == manifest.name:
            with ZipFile(path.with_name(archive.name)) as staged:
                assert staged.read(member) == b"MZ failed publication"
            raise OSError("B-171 manifest write failure")
        return write_text(path, *args, **kwargs)

    with monkeypatch.context() as patch:
        patch.setattr(Path, "write_text", fail_manifest)
        assert pw.main(argv) == 2
    assert "B-171 manifest write failure" in capsys.readouterr().err
    assert {p: p.read_bytes() for p in out.iterdir()} == before

    runtime.write_bytes(b"MZ successful retry")
    assert pw.main(argv) == 0
    assert set(out.iterdir()) == set(before)
    with ZipFile(archive) as published:
        assert published.read(member) == b"MZ successful retry"
    digest = hashlib.sha256(archive.read_bytes()).hexdigest()
    assert checksum.read_text(encoding="ascii") == f"{digest}  {archive.name}\n"
    metadata = json.loads(manifest.read_bytes())
    assert metadata["zip"] == archive.name
    assert metadata["zipSha256"] == digest
