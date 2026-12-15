"""ADR 0546, raw NMT payload. Rows run north to south, columns west to east.

Tile origin (SW, EPSG:2180 cm), EVRF base (cm) and graph order are external.
Layout: 32x32 little-bit-first refinement flags, unique terrain nodes in scan
order, then right/axis/left heights per graph station in sorted chain ID order.
All heights are LE u16 deltas, 65535 escapes to a following absolute i32 cm.
Keep contact separate from bare terrain (especially under bridges).
"""
import numpy as np

SIZE = 2048
BLOCK = 64
FINE = 2
COARSE = 8
COUNT = SIZE // BLOCK
FLAGS = COUNT**2 // 8
N = SIZE // FINE + 1


def centimetres(metres):
    cm = np.rint(np.asarray(metres, dtype=np.float64) * 100)
    if not np.all((cm >= -(2**31)) & (cm < 2**31)):
        raise ValueError("invalid EVRF elevation")
    return cm.astype("<i4")


def wheel_strip(chain):
    """Graph supplies geometry and half-width. Interpolate each half separately."""
    s = np.append(np.arange(0, chain.length, 0.5), chain.length)
    half = chain.hw_at(s)
    return centimetres(np.column_stack([chain.crossfall_z(s, lat)
                                        for lat in (-half, np.zeros_like(s), half)]))


def node_mask(fine):
    """Both faces use the union of edge nodes. Always split tile borders at 2 m."""
    fine = np.asarray(fine, dtype=bool)
    if fine.shape != (COUNT, COUNT):
        raise ValueError("expected one flag per block")
    mask = np.zeros((N, N), bool)
    stride = COARSE // FINE
    mask[::stride, ::stride] = True
    mask[[0, -1], :] = mask[:, [0, -1]] = True
    width = BLOCK // FINE
    for j, i in zip(*np.nonzero(fine)):
        mask[j*width:j*width+width+1, i*width:i*width+width+1] = True
    return mask


def shared_edges(tiles):
    """Run before packing with all incident neighbours, including diagonals.

    tiles maps SW cm tuples to absolute EVRF metre grids. Greatest SW wins
    (east/north owns a half-open seam, outer boundary falls back to last tile).
    """
    edges = {}
    for e, n in sorted(tiles):
        z = tiles[e, n]
        for k in range(0, SIZE + 1, FINE):
            for x, y in ((k, 0), (k, SIZE), (0, k), (SIZE, k)):
                edges[e + x*100, n + y*100] = z[SIZE-y, x]
    return edges


def _encode(cm, base):
    delta = cm.astype(np.int64) - int(base)
    exceptional = (delta < 0) | (delta >= 65535)
    words = np.where(exceptional, 65535, delta).astype("<u2")
    out = bytearray()
    start = 0
    for i in np.flatnonzero(exceptional):
        out.extend(words[start:i+1].tobytes())
        out.extend(cm[i:i+1].astype("<i4").tobytes())
        start = i+1
    out.extend(words[start:].tobytes())
    return bytes(out)


def pack(z, fine, sw, base, edges, chains=()):
    """z is terrain_conformed in absolute metres. fine uses north-first rows."""
    if z.shape != (SIZE+1, SIZE+1):
        raise ValueError("expected 1 m terrain grid")
    mask = node_mask(fine)
    grid = centimetres(z[::FINE, ::FINE])
    e, n = sw
    for k in range(0, SIZE+1, FINE):
        for x, y in ((k, 0), (k, SIZE), (0, k), (SIZE, k)):
            grid[(SIZE-y)//FINE, x//FINE] = centimetres(edges[e+x*100, n+y*100])
    parts = [grid[mask]]
    for chain in sorted(chains, key=lambda c: c.id):
        parts.append(wheel_strip(chain).ravel())
    return np.packbits(fine, bitorder="little").tobytes() + _encode(np.concatenate(parts), base)


def unpack(data, base, station_counts=()):
    """Reference reader. Return masked terrain and per-chain strips in EVRF cm."""
    fine = np.unpackbits(np.frombuffer(data, "u1", FLAGS), bitorder="little").reshape(COUNT, COUNT)
    mask = node_mask(fine)
    nodes = int(mask.sum())
    counts = [int(n) for n in station_counts]
    total = nodes + 3*sum(counts)
    if any(n <= 0 for n in counts) or not 2*total <= len(data)-FLAGS <= 6*total:
        raise ValueError("invalid NMT length")
    values = np.empty(total, "<i4")
    pos = FLAGS
    i = 0
    while i < total:
        # Bound lookahead so a run of exceptions stays linear.
        words = np.frombuffer(data, "<u2", min(total-i, 4096, (len(data)-pos)//2), pos)
        escapes = np.flatnonzero(words == 65535)
        run = int(escapes[0]) if escapes.size else len(words)
        if not len(words):
            raise ValueError("truncated NMT")
        decoded = words[:run].astype(np.int64) + int(base)
        if np.any((decoded < -2**31) | (decoded >= 2**31)):
            raise ValueError("EVRF overflow")
        values[i:i+run] = decoded
        pos += 2*run
        i += run
        if escapes.size:
            values[i] = np.frombuffer(data, "<i4", 1, pos+2)[0]
            pos += 6
            i += 1
    if pos != len(data):
        raise ValueError("trailing NMT bytes")
    grid = np.zeros(mask.shape, "<i4")
    grid[mask] = values[:nodes]
    strips = []
    i = nodes
    for count in counts:
        strips.append(values[i:i+3*count].reshape(count, 3))
        i += 3*count
    return np.ma.array(grid, mask=~mask), strips


def refine(z, fine, extra_blocks):
    """Rank by squared 2 m residual, breaking ties in scan order.

    Allow 2*(33**2-9**2) extra bytes per block without escapes.
    """
    if extra_blocks < 0:
        raise ValueError("negative block count")
    result = np.array(fine, dtype=bool, copy=True)
    heights = centimetres(z[::FINE, ::FINE]).astype(np.float64)
    k = COARSE // FINE
    a = heights[::k, ::k]
    score = np.zeros_like(result, dtype=float)
    cells = BLOCK // COARSE
    for v, u in np.ndindex(k, k):
        predicted = ((k-max(u, v))*a[:-1, :-1] + min(u, v)*a[1:, 1:]
                     + max(u-v, 0)*a[:-1, 1:] + max(v-u, 0)*a[1:, :-1])
        residual = k*heights[v:-1:k, u:-1:k] - predicted
        score += (residual**2).reshape(COUNT, cells, COUNT, cells).sum(axis=(1, 3))
    score[result] = 0
    order = np.argsort(-score.ravel(), kind="stable")
    result.flat[order[:min(extra_blocks, np.count_nonzero(score))]] = True
    return result
