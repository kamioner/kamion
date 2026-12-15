"""KTL2 points v1, raw LE section. Coordinates in metres relative to tile centre.

Header: magic, prototype count, group count, point count. UTF8 names prefixed
by u16 length. Groups: signed cell E,N from SW, prototype index, count. Records:
u64 ID, flags, E/N (4 cm), U (cm above base), yaw (0.0001 rad modulo tau).
Wide records use signed i32 coordinates in the same units. Tree payload:
variant, height cm, lean mrad. Sparse overrides are u16-sized JSON objects.
High-only disables static collision. Otherwise test library collider and
half-open road corridor at runtime, as in InstanceImporter.
"""
import json
import math
from collections import defaultdict
from decimal import Decimal
from hashlib import sha256
from pathlib import Path
from struct import Struct

_HEADER = Struct("<4sHII")
_GROUP = Struct("<bbHH")
_ID = Struct("<QB")
_POS = (Struct("<HHHH"), Struct("<iiiH"))
_TREE = Struct("<BHh")
_LENGTH = Struct("<H")
WIDE, HIGH, TREE, EXTRA = 1, 2, 4, 8
_CORE = {"id", "src", "e", "n", "z", "yaw", "p", "tier", "fc", "fk"}
_TREE_KEYS = {"v", "h", "lean"}


def _json(value):
    return json.dumps(value, sort_keys=True, separators=(",", ":"), allow_nan=False).encode()


def point_id(row, tile):
    """Keep explicit u64 IDs. Legacy src repeats, so include original anchors."""
    if "id" in row:
        key = row["id"]
        if type(key) is not int or not 0 <= key < 2**64:
            raise ValueError("expected u64 id")
        return key
    identity = [tile, row["src"], row["p"], float(row["e"]), float(row["n"])]
    return int.from_bytes(sha256(_json(identity)).digest()[:8], "little")


def load_points(world, *, half_m=1024, include_ne=False):
    """include_ne reproduces the closed KTL1 sample only."""
    for path in sorted(Path(world).glob("instances_*.json")):
        for row in json.loads(path.read_bytes())["instances"]:
            if all(-half_m <= x < half_m or (include_ne and x == half_m)
                   for x in (row["e"], row["n"])):
                yield row


def _quant(value, scale):
    return round(Decimal(str(value)) * scale)


def _blob(data):
    return _LENGTH.pack(len(data)) + data


def encode_points(rows, *, tile, half_m=1024, base_cm=0):
    """Caller owns clipping. Pass integer half extent in metres and EVRF base."""
    groups = defaultdict(list)
    ids = set()
    for row in rows:
        key = point_id(row, tile)
        if key in ids:
            raise ValueError(f"duplicate point id {key}")
        ids.add(key)
        p = row["p"]
        cell = tuple(math.floor((row[k] + half_m) / 64) for k in ("e", "n"))
        groups[(*cell, p)].append((key, row))

    names = sorted({p for _, _, p in groups})
    index = {p: i for i, p in enumerate(names)}
    out = bytearray(_HEADER.pack(b"PTS1", len(names), len(groups), len(ids)))
    for p in names:
        out.extend(_blob(p.encode()))
    for (x, y, p), items in sorted(groups.items()):
        out.extend(_GROUP.pack(x, y, index[p], len(items)))
        for key, row in sorted(items):
            e, n = (_quant(row[k], 25) + half_m * 25 for k in ("e", "n"))
            u = _quant(row["z"], 100) - base_cm
            flags = WIDE if min(e, n, u) < 0 or max(e, n, u) > 65535 else 0
            if str(row.get("tier")).lower() == "high":
                flags |= HIGH
            tree = p.startswith("tree_")
            if tree:
                flags |= TREE
            extra = {k: v for k, v in row.items()
                     if k not in _CORE and not (tree and k in _TREE_KEYS)}
            if extra:
                flags |= EXTRA
            out.extend(_ID.pack(key, flags))
            yaw = round((row["yaw"] % math.tau) * 10000)
            out.extend(_POS[flags & WIDE].pack(e, n, u, yaw))
            if tree:
                out.extend(_TREE.pack(row["v"], _quant(row["h"], 100),
                                      _quant(row.get("lean", 0), 1000)))
            if extra:
                out.extend(_blob(_json(extra)))
    return bytes(out)


def decode_points(data, *, half_m=1024, base_cm=0):
    """Read generator transforms, keyed by ID, before library matrix assembly."""
    offset = 0

    def read(layout):
        nonlocal offset
        if offset + layout.size > len(data):
            raise ValueError("truncated point section")
        values = layout.unpack_from(data, offset)
        offset += layout.size
        return values

    def blob():
        nonlocal offset
        size, = read(_LENGTH)
        offset += size
        if offset > len(data):
            raise ValueError("truncated point field")
        return data[offset-size:offset]

    magic, count, groups, total = read(_HEADER)
    if magic != b"PTS1" or groups > total or total > len(data) // (_ID.size + _POS[0].size):
        raise ValueError("invalid point header")
    names = [blob().decode() for _ in range(count)]
    result = {}
    for _ in range(groups):
        x, y, proto, size = read(_GROUP)
        if proto >= count or not size or len(result) + size > total:
            raise ValueError("invalid point group")
        p = names[proto]
        for _ in range(size):
            key, flags = read(_ID)
            if key in result or flags & ~15 or bool(flags & TREE) != p.startswith("tree_"):
                raise ValueError("invalid point id or flags")
            e, n, u, yaw = read(_POS[flags & WIDE])
            row = dict(id=key, p=p, cell=(x, y), e=e/25-half_m, n=n/25-half_m,
                       z=(u+base_cm)/100, yaw=yaw/10000)
            if flags & HIGH:
                row["tier"] = "high"
            if flags & TREE:
                v, h, lean = read(_TREE)
                row.update(v=v, h=h/100, lean=lean/1000)
            if flags & EXTRA:
                extra = json.loads(blob())
                if not isinstance(extra, dict) or extra.keys() & (_CORE | row.keys()):
                    raise ValueError("invalid point overrides")
                row.update(extra)
            result[key] = row
    if len(result) != total or offset != len(data):
        raise ValueError("point count or length mismatch")
    return result
