"""Bake scene ground masks in increasing east or north, from Q5-07 collision nodes."""
import base64
import json
from pathlib import Path
import struct
import numpy as np


def edge(scene, north):
    samples = {}
    for k in range(8):
        i, j = (k, 7) if north else (0, k)
        data = Path(f"Data/raw/derived/{scene}/world/chunk_{i}_{j}.glb").read_bytes()
        length = struct.unpack_from("<I", data, 12)[0]
        doc = json.loads(data[20:20+length])

        def read(index, columns):
            a = doc["accessors"][index]
            view = doc["bufferViews"][a["bufferView"]]
            dtype = np.dtype({5126:"<f4", 5123:"<u2", 5121:"u1"}[a["componentType"]])
            offset = 28+length+view.get("byteOffset", 0)+a.get("byteOffset", 0)
            return np.ndarray((a["count"], columns), dtype, data, offset,
                              (view.get("byteStride", columns*dtype.itemsize), dtype.itemsize))

        for node in doc["nodes"]:
            if node.get("name") != "terrain_lod2":
                continue
            for prim in doc["meshes"][node["mesh"]]["primitives"]:
                attr = prim["attributes"]
                x, h, z = (read(attr["POSITION"], 3)+node.get("translation", [0]*3)).T
                masks = read(attr["COLOR_0"], 4)
                scale = 255/np.iinfo(masks.dtype).max
                along, depth = (-x, z) if north else (z, -x)
                for n in np.where(depth == -1024)[0]:
                    key = along[n]+1024
                    if key not in samples or samples[key][0] < h[n]:
                        samples[key] = h[n], np.rint(masks[n]*scale).astype("u1")
    if set(samples) != set(range(0, 2049, 4)):
        raise ValueError(f"Incomplete edge {scene}: {len(samples)}")
    row = np.stack([samples[k][1] for k in sorted(samples)])
    print(scene, row.shape, row.min(0), row.max(0))
    return base64.b64encode(row.tobytes()).decode()


if __name__ == "__main__":
    path = Path(__file__).with_name("profiles.txt")
    path.write_text(edge("dw678-11", True)+"\n"+edge("knyszyn-w", False)+"\n", encoding="ascii")
