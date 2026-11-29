"""One-time authored override: preserve the released start-route points during the KNAV v2 migration."""
import struct

from compare_knav import read, proof, regions

generated = proof / "knav-generated"
baseline = proof / "knav-v1"
output = proof / "knav-v2"
assert len(regions) == len(set(regions)) == 54
output.mkdir(exist_ok=True)
for region in regions:
    file = region + ".bytes"
    old = read(baseline / file)
    new = read(generated / file)
    assert len(old["roads"]) == len(new["roads"]), region
    assert len(old["buildings"]) == len(new["buildings"]), region
    assert old["names"] == new["names"], region
    route = old["data"][old["route_offset"]:]
    end = new["route_offset"]
    assert new["data"][end] == 3, region  # the generator labels lane-dependent start routes mixed
    points = [point for _, _, coords in new["roads"] for point in struct.iter_unpack("<ff", coords)]
    points.extend((e, n) for e, n, _, _ in struct.iter_unpack("<ffHH", route[4:]))
    east, north = zip(*points)
    bounds = struct.pack("<4f", min(east), min(north), max(east), max(north))
    result = new["data"][:6] + bounds + new["data"][22:end + 1] + route
    (output / file).write_bytes(result)
