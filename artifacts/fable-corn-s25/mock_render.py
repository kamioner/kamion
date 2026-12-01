"""Software preview of a maize stand: painter's algorithm, alpha test 0.5, mip chosen per card."""
import sys, math
import numpy as np
wg, out = sys.argv[1], sys.argv[2]
sys.path.insert(0, wg)
from PIL import Image
from roads.meshing import MeshBuf
from streetscape import field_crops as FC, vegetation as VG, verge_atlas as VA

ORIGIN = (761611.0, 612607.0)
class Hf:
    def __init__(s, n, x0, y1): s.z = np.zeros((n, n)); s.x0, s.y1 = x0, y1
n = 500
hf = Hf(n, -n / 2.0, n / 2.0)
col = np.zeros((n, n, 4), np.float32); col[10:-10, 10:-10, 2] = 1.0
dist = np.full((n, n), 60.0)
for k in range(40):
    o = (ORIGIN[0] + 700.0 * k, ORIGIN[1] + 300.0 * k)
    x, y = np.meshgrid(np.arange(-240.0, 240.0, 12.0) + o[0], np.arange(-240.0, 240.0, 12.0) + o[1])
    if (VG.field_use(VG.field_layout(x, y), True) == VG.FIELD_USES.index("maize")).mean() > 0.15:
        break
buf = MeshBuf(); rep = {}
FC.build(buf, col, hf, np.zeros((n, n)), o, dist, None, rep)
parts = [p for p in buf.parts if p.src.startswith("field_crops:maize")]
V = np.concatenate([np.asarray(p.V).reshape(-1, 4, 3) for p in parts])
UV = np.concatenate([np.asarray(p.UV).reshape(-1, 4, 2) for p in parts])
C = np.concatenate([np.asarray(p.COL).reshape(-1, 4, 4) for p in parts])
print(rep["field_crops"]["maize"], len(V))
tex = VA.texture()
mips = [tex]
while mips[-1].size[0] > 8:
    w, h = mips[-1].size
    mips.append(mips[-1].resize((w // 2, h // 2), Image.BOX))

def homography(src, dst):
    A = []
    for (x, y), (u, v) in zip(src, dst):
        A.append([x, y, 1, 0, 0, 0, -u * x, -u * y]); A.append([0, 0, 0, x, y, 1, -v * x, -v * y])
    return np.linalg.solve(np.array(A, float), np.array(dst, float).ravel())

def render(eye, yaw, pitch, name, W=1400, H=640, fov=55.0, far=260.0):
    f = 0.5 * H / math.tan(math.radians(fov) / 2)
    fw = np.array([math.cos(pitch) * math.sin(yaw), math.cos(pitch) * math.cos(yaw), math.sin(pitch)])
    rt = np.array([math.cos(yaw), -math.sin(yaw), 0.0]); up = np.cross(rt, fw)
    img = np.zeros((H, W, 3), np.float32)
    yy, xx = np.mgrid[0:H, 0:W]
    dz = ((W / 2 - xx) * 0)[..., None] + fw[2] * f + (H / 2 - yy)[..., None] * up[2]   # sign of ray z
    sky = dz[..., 0] >= 0
    img[sky] = (150, 175, 205); img[~sky] = (96, 104, 62)
    # ground: maize strips darker (painted rows)
    im = Image.fromarray(img.astype(np.uint8))
    P = V - np.array(eye)
    cz = P @ fw; cx = P @ rt; cy = P @ up
    ok = (cz > 1.2).all(1) & (cz.min(1) < far)
    sx = W / 2 + f * cx / np.maximum(cz, 1e-3); sy = H / 2 - f * cy / np.maximum(cz, 1e-3)
    ok &= (sx.max(1) > 0) & (sx.min(1) < W) & (sy.max(1) > 0) & (sy.min(1) < H)
    idx = np.nonzero(ok)[0]; idx = idx[np.argsort(-cz[idx].mean(1))]
    print(name, "cards drawn", len(idx))
    for i in idx:
        q = np.column_stack([sx[i], sy[i]])                      # A, B, A top, B top
        x0, y0 = np.floor(q.min(0)).astype(int); x1, y1 = np.ceil(q.max(0)).astype(int) + 1
        x0c, y0c, x1c, y1c = max(x0, 0), max(y0, 0), min(x1, W), min(y1, H)
        if x1c - x0c < 1 or y1c - y0c < 1:
            continue
        hpx = max(abs(q[2, 1] - q[0, 1]), 1.0)
        tex_h = 0.5 * VA.TEX_H                                   # maize row height in mip0 texels
        m = int(np.clip(math.floor(math.log2(max(tex_h / hpx, 1.0)) + 0.5), 0, len(mips) - 1))
        t = mips[m]; tw, th = t.size
        uvp = np.column_stack([UV[i][:, 0] * tw, (1.0 - UV[i][:, 1]) * th])
        try:
            co = homography(q - np.array([x0c, y0c]), uvp)
        except np.linalg.LinAlgError:
            continue
        patch = t.transform((x1c - x0c, y1c - y0c), Image.PERSPECTIVE, tuple(co), Image.BILINEAR)
        a = np.asarray(patch).astype(np.float32)
        # inside the quad only (the transform samples outside the cell otherwise)
        gy, gx = np.mgrid[0:y1c - y0c, 0:x1c - x0c]
        den = co[6] * gx + co[7] * gy + 1.0
        u = (co[0] * gx + co[1] * gy + co[2]) / den; v = (co[3] * gx + co[4] * gy + co[5]) / den
        ins = (u >= uvp[:, 0].min()) & (u <= uvp[:, 0].max()) & (v >= uvp[:, 1].min()) & (v <= uvp[:, 1].max())
        mask = (a[..., 3] > 127) & ins
        occ = np.linalg.norm(C[i][:, :3] * 2 - 1, axis=1)        # foot .. top occlusion
        vv = np.clip((v - uvp[:, 1].min()) / max(np.ptp(uvp[:, 1]), 1e-6), 0, 1)   # 0 top .. 1 foot
        shade = (occ[2] * (1 - vv) + occ[0] * vv)[..., None]
        fog = min(cz[i].mean() / 900.0, 0.35)
        rgb = a[..., :3] * shade * 1.25 * (1 - fog) + np.array([150, 175, 205]) * fog
        sub = img[y0c:y1c, x0c:x1c]
        sub[mask] = rgb[mask]
    Image.fromarray(np.clip(img, 0, 255).astype(np.uint8)).save(f"{out}_{name}.png")

E = V[:, :2, :2].mean(1)
# densest 40 m cell of cards
k = np.floor(E / 40.0).astype(int); u, cnt = np.unique(k, axis=0, return_counts=True)
c = (u[cnt.argmax()] + 0.5) * 40.0
print("target", c)
def cam(d, hgt, yaw_deg, pitch_deg, name):
    yaw = math.radians(yaw_deg)
    eye = (c[0] - d * math.sin(yaw), c[1] - d * math.cos(yaw), hgt)
    render(eye, yaw, math.radians(pitch_deg), name)
cam(38.0, 6.0, 30, -10, "chase")
cam(30.0, 2.5, 75, -3, "cab")
cam(120.0, 14.0, 30, -6, "far")
