"""Track A6.1 — QA preview of the cab AO atlas: the LOD0 atlas with empty texels (no baked data) in red.

    uv run --no-project --with pillow --with numpy python tools/blender/truck/interior/ao_preview.py [OUT.jpg]

Needs a fresh a6_export.py run (it saves the bake coverage mask to artifacts/truck-interior/ao_coverage_<res>.npy,
LOD0 High = 4096 — AO_RES[0] in a6_export.py).
"""
import os
import sys

import numpy as np
from PIL import Image

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "..", ".."))


def load_coverage(cov_dir, atlas_shape):
    """GR-R: the coverage mask must match the atlas it is compared with. The resolution is taken from the
    atlas itself (was: a fixed 2048-px mask while LOD0 bakes 4096 — silently mis-aligned preview);
    a missing or mismatched mask aborts with exit != 0."""
    res = int(atlas_shape[0])
    p = os.path.join(cov_dir, f"ao_coverage_{res}.npy")
    if not os.path.exists(p):
        raise SystemExit(f"ao_preview: missing {p} (a6_export writes ao_coverage_<atlas-res>.npy)")
    cov = np.load(p)
    if tuple(cov.shape) != tuple(atlas_shape):
        raise SystemExit(f"ao_preview: coverage shape {tuple(cov.shape)} != atlas {tuple(atlas_shape)} ({p})")
    return cov.astype(bool)


def main():
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(REPO, "docs", "reports", "visual", "truck-A6",
                                                             "ao_atlas_preview.jpg")
    ao = np.asarray(Image.open(os.path.join(REPO, "art-source", "truck", "interior", "export", "textures", "High",
                                            "T_Cab_AO_LOD0.png")).convert("L"), float)
    cov = load_coverage(os.path.join(REPO, "artifacts", "truck-interior"), ao.shape)
    rgb = np.stack([ao] * 3, -1)
    rgb[~cov] = [200, 40, 40]
    Image.fromarray(rgb.astype(np.uint8)).resize((800, 800), Image.LANCZOS).save(out, quality=85)
    print("WROTE", out, "texels with data", round(float(cov.mean()), 4))


if __name__ == "__main__":
    main()
