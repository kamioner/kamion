"""Run from the audited worktree through wgpy.cmd, with a new output directory."""
import contextlib
import hashlib
import io
import json
from pathlib import Path
import runpy
import sys

import numpy as np
from PIL import Image, ImageDraw
import rasterio
from rasterio.transform import from_origin

ROOT = Path.cwd()
CENTRAL = ROOT / "artifacts"
ARCHIVE = CENTRAL / "vegetation-r3" / "before"
CAMERAS = ("g3a-eye-s0262", "g3b-eye-s1482")


def sha(payload):
    return hashlib.sha256(payload).hexdigest()


def json_out(path, data):
    path.write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


def compare_png(path, panels):
    sheet = Image.new("RGB", (960, 490), "#24282d")
    draw = ImageDraw.Draw(sheet)
    for i, (caption, panel) in enumerate(panels):
        x, y = 480 * (i % 2), 245 * (i // 2)
        draw.text((x + 8, y + 6), caption, fill="white")
        panel.thumbnail((480, 220))
        sheet.paste(panel, (x, y + 24))
    sheet.save(path)


def synthetic_photo(path, caption, fill):
    image = Image.new("RGB", (480, 270), fill)
    draw = ImageDraw.Draw(image)
    draw.rectangle((50, 70, 430, 200), outline="white", width=4)
    draw.text((70, 130), caption, fill="white")
    image.save(path, quality=90)


def montage_case(weather, source, out):
    fixture = out / "fixture"
    (fixture / "cameras").mkdir(parents=True)
    (fixture / "cameras/audit_cameras.index.csv").write_text(
        "id,E,N,heading_deg,kind,lat,lon\n"
        f"{CAMERAS[0]},0,0,0,driver_eye,53.1,23.1\n"
        f"{CAMERAS[1]},20,20,0,driver_eye,53.11,23.1\n", encoding="utf-8",
    )
    grid = np.empty((3, 400, 400), dtype="uint8")
    grid[:] = np.array([92, 111, 85], dtype="uint8")[:, None, None]
    grid[:, :, 170:200] = 126
    with rasterio.open(
        fixture / "ortho_0p25m.tif", "w", driver="GTiff", width=400, height=400,
        count=3, dtype="uint8", crs="EPSG:2180",
        transform=from_origin(777795, 596423, 1, 1), photometric="RGB",
    ) as raster:
        raster.write(grid)

    refs = []
    for i, (camera, color) in enumerate(zip(CAMERAS, ("#245c53", "#703c31"))):
        photo = fixture / f"photo-{i}.jpg"
        synthetic_photo(photo, f"PLANSZA SYNTETYCZNA {i + 1}", color)
        refs.append({
            "id": f"fixture-{i + 1}", "file": photo.name, "lat": 53.1 + i * 0.01,
            "lon": 23.1, "compass_angle": 0, "captured_at": "2026-01-01",
            "is_pano": False, "author": f"Fixture {i + 1}", "sha256": sha(photo.read_bytes()),
        })
    refs[0]["compass_angle"] = 10
    alt = fixture / "alt.jpg"
    synthetic_photo(alt, "PLANSZA SYNTETYCZNA 3", "#234fa5")
    refs.append(dict(refs[0], id="fixture-3", file=alt.name, author="Fixture 3",
                     compass_angle=350, sha256=sha(alt.read_bytes())))
    assert all(sha((fixture / r["file"]).read_bytes()) == r["sha256"] for r in refs)
    manifest = fixture / "manifest.jsonl"
    manifest.write_text("".join(json.dumps(ref) + "\n" for ref in refs), encoding="utf-8")
    script = ROOT / "scripts/map-audit-sheets.py"
    main = runpy.run_path(str(script))["main"]
    main.__globals__.update(AUD=fixture, raw=lambda path: fixture / Path(path).name)
    original_photo = fixture / refs[0]["file"]
    original_hash = refs[0]["sha256"]

    def invoke(variant, ids):
        case = out / variant
        case.mkdir()
        stdout, stderr = io.StringIO(), io.StringIO()
        old_argv = sys.argv
        try:
            sys.argv = [str(script), "montage", *ids, "--render-dir", str(source),
                        "--output-dir", str(case / "montaze")]
            with contextlib.redirect_stdout(stdout), contextlib.redirect_stderr(stderr):
                code = main()
        finally:
            sys.argv = old_argv
        (case / "stdout.txt").write_text(stdout.getvalue(), encoding="utf-8")
        (case / "stderr.txt").write_text(stderr.getvalue(), encoding="utf-8")
        return {
            "code": code, "stdout": stdout.getvalue(), "actual_photo_sha256": sha(original_photo.read_bytes()),
            "manifest_photo_sha256": original_hash, "stderr": stderr.getvalue(),
            "attributed_refs": stdout.getvalue().count("mapillary=fixture-"),
            "outputs": {p.stem: sha(p.read_bytes()) for p in (case / "montaze").glob("*.jpg")},
        }

    result = {"control": invoke("kontrola", CAMERAS)}
    refs.reverse()
    manifest.write_text("".join(json.dumps(ref) + "\n" for ref in refs), encoding="utf-8")
    result["swap"] = invoke("podmiana", CAMERAS)
    result["reverse"] = invoke("odwrotna-kolejnosc", CAMERAS[::-1])
    panels = []
    for label, variant in (("ID 1, 2, 3", "kontrola"), ("ID 3, 2, 1", "podmiana")):
        for i, camera in enumerate(CAMERAS):
            with Image.open(out / variant / "montaze" / f"{camera}.jpg") as montage:
                panels.append((f"{weather} | {label} | kamera {i + 1}", montage.copy()))
    compare_png(out / "przed-po.png", panels)

    first, other = CAMERAS
    assert result["control"]["code"] == result["swap"]["code"] == result["reverse"]["code"] == 0
    assert result["swap"]["manifest_photo_sha256"] == result["swap"]["actual_photo_sha256"]
    assert result["control"]["outputs"][first] != result["swap"]["outputs"][first]
    assert result["control"]["outputs"][other] == result["swap"]["outputs"][other]
    assert result["swap"]["outputs"] == result["reverse"]["outputs"]
    assert [result[k]["attributed_refs"] for k in ("control", "swap", "reverse")] == [2, 2, 2]
    return result
def main():
    out = Path(sys.argv[1]).resolve()
    out.mkdir(parents=True)
    sys.path.insert(0, str(ROOT / "scripts"))
    results = {}
    for weather in ("clear", "overcast"):
        source = ARCHIVE / f"High-{weather}"
        dest = out / f"High-{weather}"
        results[weather] = {
            "archive_sha256": {camera: sha((source / f"{camera}.png").read_bytes()) for camera in CAMERAS},
            "montage": montage_case(weather, source, dest / "montaz"),
        }
    json_out(out / "pomiary.json", results)
    print(out / "pomiary.json")


if __name__ == "__main__":
    main()


