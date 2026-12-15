"""Rozmiary bloków konkretnego kontenera UnityFS #12 (tylko odczyt)."""
import csv
from collections import Counter, defaultdict
from bisect import bisect_right
import json
from pathlib import Path
import re
import struct

from audit import BUILD, OUT


def decode(src, length):
    """LZ4 block, tylko indeks pliku z własnego buildu."""
    pos = 0
    data = bytearray()

    def size(n):
        nonlocal pos
        if n == 15:
            while True:
                b = src[pos]
                pos += 1
                n += b
                if b < 255:
                    break
        return n

    while pos < len(src):
        token = src[pos]
        pos += 1
        n = size(token >> 4)
        data.extend(src[pos:pos+n])
        pos += n
        if pos == len(src):
            break
        distance = struct.unpack_from("<H", src, pos)[0]
        pos += 2
        n = size(token & 15) + 4
        assert 0 < distance <= len(data) and len(data)+n <= length
        data.extend((data[-distance:] * (n//distance+1))[:n])
    assert len(data) == length
    return data


def blocks():
    file = next((BUILD/"artifacts/build12-s25/etap2/win").glob("kamion-*/Kamion_Data/data.unity3d"))
    with file.open("rb") as stream:
        header = stream.read(64)
        total, csize, usize, flags = struct.unpack_from(">QIII", header, 30)
        assert total == file.stat().st_size and flags == 0x243
        data = decode(stream.read(csize), usize)
    n = struct.unpack_from(">I",data,16)[0]
    starts, costs = [0], [0]
    for raw, packed, _ in struct.iter_unpack(">IIH", data[20:20+n*10]):
        starts.append(starts[-1]+raw)
        costs.append(costs[-1]+packed)
    p = 20+n*10
    count = struct.unpack_from(">I",data,p)[0]
    p += 4

    def cost(x):
        k = bisect_right(starts,x)-1
        if x == starts[k]:
            return costs[k]
        return costs[k]+round((x-starts[k])*(costs[k+1]-costs[k])/(starts[k+1]-starts[k]))

    files = {}
    for _ in range(count):
        start, length, _ = struct.unpack_from(">QQI",data,p)
        end = data.index(0,p+20)
        name = data[p+20:end].decode()
        files[name] = [length,cost(start+length)-cost(start)]
        p = end+1
    assert sum(v[1] for v in files.values()) == costs[-1]
    assert 0 <= total-costs[-1]-64-csize < 16
    return files


if __name__ == "__main__":
    files = blocks()
    (OUT/"blocks.json").write_text(json.dumps(files, indent=1))
    by_tile = defaultdict(Counter)
    levels = {}
    for line in (OUT/"levels.txt").read_text().splitlines():
        m = re.match(r"Level (\d+) 'Assets/_Generated/World/([^/]+)/(.+).unity'",line)
        if not m:
            continue
        num, tile, scene = m.groups()
        levels[num] = tile
        by_tile[tile]["scene "+scene] = files["level"+num][1]
    for name, (_, size) in files.items():
        m = re.match(r"sharedassets(\d+)\.assets",name)
        if m and m[1] in levels:
            by_tile[levels[m[1]]]["shared "+m[1]] += size
    packed = defaultdict(Counter)
    with (OUT/"packed.tsv").open(encoding="utf-8-sig") as src:
        for name, path, kind, n in csv.reader(src,delimiter="\t"):
            _, _, _, tile, category, *parts = path.split("/")
            if category == "Meshes" and len(parts)>1:
                category += "/"+parts[0]
            packed[tile][category] += int(n)
    (OUT/"player.json").write_text(json.dumps(dict(compressed=by_tile,raw=packed),indent=2))
    print(len(by_tile),sum(sum(c.values()) for c in by_tile.values()))
    for tile in ["bialystok-bojary","bialystok-wygoda","knyszyn-w"]:
        print(tile,by_tile[tile],packed[tile])
