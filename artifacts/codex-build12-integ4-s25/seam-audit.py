import functools
import itertools
import json

from integrate import BEFORE, CENTRAL, EVIDENCE, ROOT, csv_rows
from tools.worldgen.qa import seam_z
from tools.worldgen.qa import seams
from tools.worldgen.regions import REGIONS

BASE_RUN = CENTRAL / "artifacts/codex-redo-runner-s25/runs/build12-redo2"
seam_z.SS.read_glb = functools.lru_cache(maxsize=8)(seam_z.SS.read_glb)


def key(a, b):
    return tuple(sorted((a, b)))


def registry(tiles, sections):
    pairs = {}

    def add(a, b):
        assert a in tiles and b in tiles, (a, b)
        pairs.setdefault(key(a, b), (a, b))

    for stage in (1, 2):
        for r in csv_rows(ROOT / f"Data/Plans/d67-etap{stage}/szwy.csv"):
            add(r["z"], r["do"])
    for line in (BEFORE / "seam-z-registry-pairs.txt").read_text(encoding="utf-8-sig").splitlines():
        add(*line.split(":"))
    for s in sections:
        add(s["a"], s["b"])
    for a, b in itertools.combinations(tiles, 2):
        if seams.shared_edge(REGIONS[a].bbox, REGIONS[b].bbox):
            add(a, b)
    return list(pairs.values())


def main():
    tiles = [r["tile"] for r in csv_rows(BASE_RUN / "progress.csv")]
    sections = json.loads((EVIDENCE / "seams.json").read_bytes())["main"]["seams"]
    pairs = registry(tiles, sections)
    pair_text = [f"{a}:{b}" for a, b in pairs]
    (EVIDENCE / "seam-z-registry-pairs.txt").write_text("\n".join(pair_text) + "\n", encoding="utf-8")
    return seam_z.main(pair_text + ["--json", str(EVIDENCE / "seam-z-registry.json")])


if __name__ == "__main__":
    raise SystemExit(main())


