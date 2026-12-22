"""Run from repository root with scripts/cli-jobs/wgpy.cmd tests/ktl/Q10RoadMaps.py."""
from pathlib import Path
from uuid import uuid5, NAMESPACE_URL
import numpy as np
from PIL import Image

out = Path("game/Assets/_Project/World/Runtime/Streaming/Resources")
for name, source, n in [("Asphalt", "asphalt_04", 512), ("Gravel", "gravel_floor_02", 256)]:
    def read(channel):
        path = Path("art-source/world/cc0/_raw") / source / f"{source}_{channel}_2k.jpg"
        with Image.open(path) as image:
            return np.asarray(image.convert("RGB").resize((n, n), Image.Resampling.LANCZOS), float)

    # WORKING_VALUE wear per lane, U=0..1. Lateral drift follows chainage, periodic at V seam.
    v, u = (np.indices((n, n)) + .5) / n
    offset = u - .5 - .012 * np.sin(2*np.pi*v)
    track = np.exp(-((abs(offset)-.285)/.067)**2) if name == "Asphalt" else 0
    base = read("diff") * (1 - .13*np.asarray(track)[..., None])
    smooth = (255 - read("rough")[:, :, 0]) * .72 + 28*track
    normal = read("nor_gl") - 127.5
    normal /= np.maximum(1, np.linalg.norm(normal, axis=2, keepdims=True))
    for kind, pixels in [("Base", np.dstack((base, smooth))), ("Normal", (normal+1)*127.5)]:
        path = out / f"Q10Road{name}{kind}.png"
        Image.fromarray(np.clip(pixels, 0, 255).astype("uint8")).save(path)
        Path(str(path)+".meta").write_text(f"""fileFormatVersion: 2
guid: {uuid5(NAMESPACE_URL, path.as_posix()).hex}
TextureImporter:
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: {int(kind=="Base")}
  isReadable: 0
  textureType: {int(kind=="Normal")}
  alphaUsage: 1
  alphaIsTransparency: 0
  maxTextureSize: {n}
  textureSettings:
    serializedVersion: 2
    filterMode: 2
    aniso: 8
    wrapU: 0
    wrapV: 0
    wrapW: 0
""", encoding="utf8")
        print(path, pixels.shape, pixels.mean(axis=(0, 1)))
