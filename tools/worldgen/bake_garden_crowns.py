"""Bake the three close garden crowns from the same species used by the PC tree meshes."""
import json
from pathlib import Path

import numpy as np
from PIL import Image

from streetscape import plot_kit

ROOT = Path(plot_kit.__file__).resolve().parents[3]
VEGETATION = ROOT / "art-source/world/vegetation"
OUTPUT = ROOT / "game/Assets/_Project/Rendering/Resources/NearPlotCrowns.png"
# Lower-right quarter of the 2048 plot atlas, in source-image pixels.
ORIGIN = (1024, 1536)
CROWNS = {"crown_ovoid": "tree_linden_0", "crown_round": "tree_maple_2", "crown_birch": "tree_birch_1"}


def bake():
    meta = json.loads((VEGETATION / "trees_meta.json").read_text())["trees"]
    atlas = Image.new("RGBA", (1024, 512))
    top, height = plot_kit.ROW_Y["tall"]
    for sprite, tree in CROWNS.items():
        source = Image.open(VEGETATION / f"impostor_{tree}.png").convert("RGBA")
        view = source.crop((0, 0, round(source.width / meta[tree]["impostor_views"]), source.height))
        red, green, blue, alpha = np.asarray(view, dtype=np.float32).transpose(2, 0, 1)
        # Exclude exposed bark at the foot. The garden mesh already supplies a stem.
        leaves = (alpha >= 128) & (green > red * 1.03) & (green > blue * 1.2)
        box = Image.fromarray(leaves).getbbox()
        if not box:
            raise ValueError(f"Missing foliage in {tree}")
        left, width = plot_kit._SPR_X[sprite]
        size = (width - 8, height - 12)
        crown = view.crop(box).resize(size, Image.Resampling.LANCZOS)
        atlas.paste(crown, (left - ORIGIN[0] + 4, top - ORIGIN[1] + 6))
    return atlas


if __name__ == "__main__":
    bake().save(OUTPUT)
