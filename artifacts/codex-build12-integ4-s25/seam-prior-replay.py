import functools
from integrate import BEFORE, EVIDENCE
from tools.worldgen.qa import seam_z

seam_z.SS.read_glb = functools.lru_cache(maxsize=8)(seam_z.SS.read_glb)
pairs = (BEFORE / "seam-z-registry-pairs.txt").read_text(encoding="utf-8-sig").splitlines()
raise SystemExit(seam_z.main(pairs + ["--json", str(EVIDENCE / "seam-z-prior-pairs-replay.json")]))
