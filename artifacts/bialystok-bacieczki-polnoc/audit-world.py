"""Verify the tile's generated payload against its manifests and report size and budgets."""
import csv
import hashlib
import json
from pathlib import Path

EVIDENCE = Path(__file__).resolve().parent
ROOT = EVIDENCE / "offline"
RID = "bialystok-bacieczki-polnoc"
TILE = ROOT / "Data/Regions" / RID
DERIVED = ROOT / "Data/raw/derived" / RID
NAV = ROOT / "game/Assets/_Project/UI/Resources/CabDisplay/Nav"


def read(path):
    return json.loads(path.read_text(encoding="utf-8"))


def record(path):
    with path.open("rb") as stream:
        return (path.relative_to(ROOT).as_posix(), path.stat().st_size,
                hashlib.file_digest(stream, "sha256").hexdigest())


def main():
    files = sorted({*TILE.rglob("*"), *DERIVED.rglob("*"), *NAV.glob(f"{RID}*")})
    data = {row[0]: row for row in map(record, (p for p in files if p.is_file()))}
    gen = TILE / "generated"
    manifest = read(gen / "world_manifest.json")
    route = read(TILE / "route_start.json")
    restrictions = read(TILE / "turn_restrictions.json")
    qa = read(gen / "streetscape_qa.json")
    consistency = read(gen / "road_consistency_qa.json")
    chunks = manifest["chunks"]
    assert {c["id"] for c in chunks} == {f"{i}_{j}" for i in range(8) for j in range(8)}
    assert len(chunks) == 64
    assert len(list((DERIVED / "world").glob("chunk_*.glb"))) == 128
    for chunk in chunks:
        for payload in (chunk, chunk["low"], chunk["instances"]):
            _, size, sha = data[payload["file"]]
            assert sha == payload["sha256"], payload["file"]
            if "bytes" in payload:
                assert size == payload["bytes"], payload["file"]
    region_sha = read(TILE / "build_manifest.json")["sha256"]
    for name, sha in region_sha.items():
        path = DERIVED / "heightmap_2049.r16" if name.endswith("(not in git)") else TILE / name
        assert data[path.relative_to(ROOT).as_posix()][2] == sha, name
    with (EVIDENCE / "sha256-produktow.csv").open("w", newline="", encoding="utf-8") as stream:
        writer = csv.writer(stream)
        writer.writerow(("path", "bytes", "sha256"))
        writer.writerows(data.values())
    frame = qa["mesh_budget"]["frame_estimate"]
    stats = {
        "chunks_high": len(chunks), "chunks_low": len(chunks),
        "bytes_high": sum(c["bytes"] for c in chunks), "bytes_low": sum(c["low"]["bytes"] for c in chunks),
        "derived_bytes": sum(row[1] for row in data.values() if row[0].startswith(f"Data/raw/derived/{RID}/")),
        "frame_count": len(frame),
        "frame_peak_high": max(frame, key=lambda x: x["tris_high"]),
        "frame_peak_low": max(frame, key=lambda x: x["tris_low"]),
        "route": {"length_m": route["length_m"], "points": len(route["points_en"]),
                  "edges": list(dict.fromkeys(route["edge"])), "graph_nodes": route["graph_nodes"]},
        "restriction_count": len(restrictions["restrictions"]),
        "consistency_by_kind": consistency["by_kind"],
        "consistency_on_route": [x for x in consistency["cases"] if x.get("on_route")],
    }
    (EVIDENCE / "audit-world.json").write_text(json.dumps(stats, indent=2, ensure_ascii=False) + "\n",
                                              encoding="utf-8")
    print(f'{len(chunks)} chunków na tier, {stats["bytes_high"]} B High, {stats["bytes_low"]} B Low')
    print(f'{route["length_m"]} m trasy, {len(route["points_en"])} punktów')


if __name__ == "__main__":
    main()
