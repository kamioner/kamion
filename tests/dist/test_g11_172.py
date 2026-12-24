import hashlib
import json
import zipfile

from test_package_windows import make_build, pw


def test_zip_checksums_preserve_polish_paths(tmp_path):
    build = make_build(tmp_path)
    paths = {"Łódź/żółć.txt", "ascii.txt"}
    for path in paths:
        target = build / path
        target.parent.mkdir(exist_ok=True)
        target.write_bytes(path.encode("utf-8"))

    plan = pw.plan_package(build)
    out = tmp_path / "out"
    pw.write_package(plan, out, {})
    manifest = json.loads((out / f"{plan.name}.json").read_text(encoding="utf-8"))
    entries = {item["path"]: item["sha256"] for item in manifest["entries"]}
    assert paths <= entries.keys()

    with zipfile.ZipFile(out / manifest["zip"]) as archive:
        listing = archive.read(f"{plan.name}/SHA256SUMS.txt").decode("utf-8")
        assert listing.endswith("\n") and "\r" not in listing
        lines = listing[:-1].split("\n")
        assert len(lines) == len(entries)
        for line in lines:
            digest, path = line.split("  ", 1)
            assert path in entries
            assert digest == entries.pop(path)
            assert digest == hashlib.sha256(archive.read(f"{plan.name}/{path}")).hexdigest()
