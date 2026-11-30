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
    scale = 2  # retain fine branches from the 4K six-view bake
    atlas = Image.new("RGBA", (1024 * scale, 512 * scale))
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
        # B stores sky visibility in the paired data atlas. Bake the diffuse occlusion
        # into RGB so the near card needs one texture fetch in its interior.
        normals = Image.open(VEGETATION / f"impostor_{tree}_n.png")
        sky = normals.getchannel("B").resize(source.size, Image.Resampling.BILINEAR)
        visibility = np.asarray(sky.crop((0, 0, view.width, view.height)), dtype=np.float32) / 255
        rgba = np.array(view)
        normal_up = normals.getchannel("G").resize(source.size, Image.Resampling.BILINEAR)
        up = np.asarray(normal_up.crop((0, 0, view.width, view.height)), dtype=np.float32) / 255
        sky_light = (0.28 + 0.72 * visibility) * (0.48 + 0.52 * up)
        gain = sky_light[..., None] ** (1 / 2.2)
        rgba[..., :3] = np.rint(rgba[..., :3] * gain).astype(np.uint8)
        view = Image.fromarray(rgba)
        left, width = plot_kit._SPR_X[sprite]
        size = ((width - 8) * scale, (height - 12) * scale)
        crown = view.crop(box).resize(size, Image.Resampling.LANCZOS)
        atlas.paste(crown, ((left - ORIGIN[0] + 4) * scale, (top - ORIGIN[1] + 6) * scale))
    return atlas


if __name__ == "__main__":
    bake().save(OUTPUT)
