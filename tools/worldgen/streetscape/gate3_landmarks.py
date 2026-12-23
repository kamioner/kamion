"""Gate 3 route landmarks that the rule-based furniture does not produce (ADR 0125, owner decision D51: the driver
must recognise the route). Everything is data in Data/Regions/<id>/overrides.yaml and survives a re-import:

  kind: gate3_sign    one vertical sign assembly = ONE prototype with ONE material (post, plates and backs share a small
                      texture: one draw per sign on every tier). `parts` are listed top first:
                        {face: A-30, plate: "text"}       warning triangle (upright) + yellow plate with a short text
                        {face: A-7}                       give way (triangle point down), ADR 0160
                        {face: U-4a}                      red / white chevron board on a traffic-island nose
                        {face: D-3} / {face: D-6} / {face: D-1}
                        {face: D-6b} / {face: D-6b-panel}  crossing sign and its site-specific lower panel
                        {face: F-10}                      lane directions before a junction (straight | right), two posts
                        {face: F-10-ls}                   upright lane board (left turn | straight), two posts, ADR 0172
                        {face: C-12}                      roundabout disc (under an A-7 on a splitter island), ADR 0172
                        {face: street_name, text: "..."}  city street-name plate (teal plate, teal post)
                      Position, one of:
                        at_en: [E, N]                     region-local metres (measured on the GUGiK orthophoto)
                        along: {osm_way, before_node, distance_m, side: L|R, offset_m}   like sign_gantry: `distance_m`
                               before the node, `offset_m` behind the kerb on that side of TRAVEL
                      `travel_bearing_deg` (compass bearing of the traffic that reads the sign; the face looks the
                      other way) is required with at_en and optional with along (default: the chain's travel).
                      `lower_edge_m` (default 2.0 m, Tabl. 1.11 [ZNAKI-Z1]; U-4a boards stand lower), `mapillary` ids
                      or `photo` (ADR 0172: other open photos, "commons:<id>").
                      Parts can override `width_m` (preserves aspect ratio), `gap_above_m`, `confidence`.
                      `rear_frame` adds folded edges and post clamps. A `mount_lamp` id and signed
                      `mount_offset_m` attach a street-name plate beside the shaft, or a stack directly in front
                      of the shaft when the offset is zero.

  kind: gate3_signal  traffic signals that the junction rule does not produce (ADR 0161: the rule skips ring arms, so
                      the signalised approaches inside the Rondo Putry ring had none). Existing prototypes only
                      (signal_mast / signal_pole / signal_head_<lit>), no new mesh or material:
                        at_en: [E, N]             pole foot (GUGiK orthophoto)
                        travel_bearing_deg        compass bearing of the traffic that reads the heads
                        arm_bearing_deg           optional: cantilever mast, arm from the pole in this direction
                                                  (the prototype arm is 6.0 m, head 5.0 m out, as the rule builds it)
                        arm_m                     ADR 0172: arm length, a value of standards.SIGNAL_MAST_ARMS (6.0 | 8.8)
                        arm_heads_m: [..]         ADR 0172: heads on the arm, metres from the pole (default [5.0])
                        pole_head: false          ADR 0172: no low head on the pole (default: one, as the rule)
                        lit: red | green | off    (default red)

  kind: gate3_lamp    ADR 0172: one lamp column the lamp rule does not produce (a column on a splitter island):
                        at_en: [E, N], proto: an existing lamp_* prototype, arm_bearing_deg (bracket direction)

Faces are our own schematic drawings (PIL), never pixels of a photo. Sizes are WORKING_VALUE unless a source is named.
Stale entries (way / node not found, sign on a carriageway) are reported in streetscape QA `gate3_landmarks`, never
dropped silently. Why a separate module: streetscape.{furniture,props,signs,signs_route} belong to a parallel session;
this file only needs one registration line in props.build_all and one call in stage.run.
"""

from __future__ import annotations

import hashlib
import math

import numpy as np
from PIL import Image, ImageDraw

from roads import standards as S
from roads.network import RURAL, side_extent, side_params

from . import props as PP
from . import sign_norms as SN
from . import signs as SG

KIND = "gate3_sign"
KIND_SIGNAL = "gate3_signal"      # ADR 0161
KIND_LAMP = "gate3_lamp"          # ADR 0172
FLUSH_LAMP = "lamp_flush_10m"     # B-022, EC island
PX_M = 420                    # texture resolution of a face, px per metre (before export resamples to 512 px width)
SWATCH_PX = 24                # post / back colour swatches, right of the faces
TEAL = (0, 126, 122)          # Białystok street-name plates and their posts (Mapillary 504348097385466, read by eye)
GALV = (150, 153, 154)
BACK = SG.GREY_BACK
FLUO = (238, 208, 0)          # yellow of warning signs / T plates
# face code -> (shape, width m, height m). Triangle side 0.9 m and D-1 0.6 m = standards.SIGN_SIZE (medium group,
# Tabela 1.1 / Tabela 5.1 of Dz.U. 2019 poz. 2311 zał. 1). The generic warning plate and street-name plate
# dimensions are WORKING_VALUE read off the photos against the Ø60 mm post.
FACE_DIM = {
    "A-30": ("tri_up", S.SIGN_SIZE["triangle"], S.SIGN_SIZE["triangle"] * math.sqrt(3) / 2),
    # ADR 0160: give-way where a slip merges without an acceleration lane (no OSM give_way node, so the junction rule
    # does not see it). Same medium triangle, point down.
    "A-7": ("tri_down", S.SIGN_SIZE["triangle"], S.SIGN_SIZE["triangle"] * math.sqrt(3) / 2),
    "D-1": ("diamond", S.SIGN_SIZE["diamond"], S.SIGN_SIZE["diamond"]),
    "D-3": ("rect", 0.60, 0.60),
    "D-6": ("rect", 0.60, 0.60),
    "D-6b": ("rect", 0.60, 0.60),
    "D-6b-panel": ("rect", 0.60, 0.10),   # WORKING_VALUE: blue strip ~1/6 of the square in cm92458760
    "U-4a": ("rounded_rect", 0.60, 1.20),  # Dz.U. 2019 poz. 2311, zał. 4, rys. 2.4.1(a)
    # ADR 0144: 2-lane F-10 read off Mapillary 482392746429891 (plate 140 x 85 px beside its own posts 12 px wide; with
    # the 60 mm post that is ~0.7 m, a real post of this board is thicker): 0.90 x 0.55 m WORKING_VALUE
    "F-10": ("rect", 0.90, 0.55),
    # ADR 0172: 2-lane board on the splitter island of the EC access road, measured on Commons cm92458760 with the
    # resected pose (focal 2868 px, horizon y 1137 px from the lamp foot 8.0 m away): post feet 7.0 / 6.5 m from the
    # camera, plate 338 px high -> 0.80 m (+-0.05); posts 0.68 m apart at 0.8 of the plate width -> 0.85 m (+-0.2).
    # 0.80 x 0.80 m WORKING_VALUE (r1-r3 had 0.90 x 1.20 from a misread shadow: 1.5x too tall beside the photo)
    "F-10-ls": ("rect", 0.80, 0.80),
    # ADR 0172: C-12 under the island-side A-7. Disc 0.60 m WORKING_VALUE (the photo shows its back, narrower than
    # the 0.9 m triangle above it)
    "C-12": ("disc", 0.60, 0.60),
    "plate": ("rect", 0.60, 0.45),
    "street_name": ("rect", 1.00, 0.25),
    # ADR 0236: route numbers used on their own (E-15a national road, E-16 international route), research R2-017 /
    # R2-077. Height 300 mm (pkt 6.3.7.8 and Tabela 9.5.3 of [ZNAKI-Z1], values marked with an asterisk); the width
    # follows from the digits (face_dim), the entries here are the two-digit / "E 67" nominal sizes.
    "E-15": ("rect", 0.413, 0.30),
    "E-16": ("rect", 0.602, 0.30),
}
ROUTE_NO_GAP_M = 0.03         # two numbers side by side on one bracket ("8" "19", R2-017): WORKING_VALUE gap


def face_dim(code, text=None):
    """(shape, width m, height m) of a face; E-15 / E-16 take their width from the number(s) in `text`
    ("8|19" = two plates side by side) by rys. 9.5.46 / 9.5.47: 2 m + digits at d1 = 162 mm."""
    if code in ("E-15", "E-16") and text:
        dims = {k: v / 1000.0 for k, v in SN.ROUTE_NO_STANDALONE_MM.items()}
        refs = [r for r in str(text).split("|") if r.strip()]
        w = sum(SN.route_no_width_m(r, dims) for r in refs) + ROUTE_NO_GAP_M * (len(refs) - 1)
        return ("rect", round(w, 3), dims["h"])
    return FACE_DIM[code]
TWO_POSTS = {"F-10", "F-10-ls"}          # faces carried by two posts (0.3 x plate width either side of the middle)
PROTOS = {}                   # prototype name -> (lod0, lod1, collision), registered by build(), read by props.build_all


def prototypes():
    return dict(PROTOS)


# ------------------------------------------------------------------------------------------------- face drawings
def _fit_text(d, box, text, fill, bold_px):
    """Centre `text` (may contain newlines) in box = (x0, y0, x1, y1), shrinking the font until it fits."""
    x0, y0, x1, y1 = box
    px = bold_px
    while px > 8:
        f = SG._font(px)
        bb = d.multiline_textbbox((0, 0), text, font=f, align="center", spacing=px * 0.15)
        if bb[2] - bb[0] <= (x1 - x0) * 0.92 and bb[3] - bb[1] <= (y1 - y0) * 0.86:
            break
        px -= 2
    d.multiline_text(((x0 + x1) / 2 - (bb[2] - bb[0]) / 2 - bb[0], (y0 + y1) / 2 - (bb[3] - bb[1]) / 2 - bb[1]), text,
                     font=f, fill=fill, align="center", spacing=px * 0.15)


def draw_face(code, w_px, h_px, text=None):
    """RGB image of one face, w_px x h_px, the whole cell filled (the mesh is cut to the sign's outline, so no alpha
    is needed and no dark fringe bleeds in at the edges)."""
    if code == "A-30":                                   # warning: yellow triangle, red border, black "!"
        im = Image.new("RGB", (w_px, h_px), SG.RED)
        d = ImageDraw.Draw(im)
        b = 0.105 * w_px                                 # border width along the normal
        cx, top, bot = w_px / 2, 0.0, float(h_px)
        inner = [(cx, top + 2 * b), (w_px - b * math.sqrt(3), bot - b), (b * math.sqrt(3), bot - b)]
        d.polygon(inner, fill=FLUO)
        d.rounded_rectangle([cx - 0.035 * w_px, 0.40 * h_px, cx + 0.035 * w_px, 0.74 * h_px], radius=3, fill=SG.BLACK)
        d.ellipse([cx - 0.045 * w_px, 0.79 * h_px, cx + 0.045 * w_px, 0.79 * h_px + 0.09 * w_px], fill=SG.BLACK)
        return im
    if code == "A-7":                                    # give way: yellow triangle point down, red border, no symbol
        im = Image.new("RGB", (w_px, h_px), SG.RED)
        d = ImageDraw.Draw(im)
        b = 0.105 * w_px
        cx = w_px / 2
        d.polygon([(b * math.sqrt(3), b), (w_px - b * math.sqrt(3), b), (cx, h_px - 2 * b)], fill=FLUO)
        return im
    if code == "plate":                                  # T plate under a warning sign: black text on yellow
        im = Image.new("RGB", (w_px, h_px), SG.BLACK)
        d = ImageDraw.Draw(im)
        m = max(2, int(0.02 * w_px))
        d.rectangle([m, m, w_px - m - 1, h_px - m - 1], fill=FLUO)
        _fit_text(d, (m, m, w_px - m, h_px - m), text or "", SG.BLACK, int(h_px * 0.36))
        return im
    if code == "U-4a":                                   # rys. 2.4.1(a): two white chevrons on red
        im = Image.new("RGB", (w_px, h_px), SG.RED)
        d = ImageDraw.Draw(im)
        band = h_px / 4
        for top in (0, 2 * band):
            d.polygon([(0, top + band), (w_px / 2, top), (w_px - 1, top + band),
                       (w_px - 1, top + 2 * band), (w_px / 2, top + band), (0, top + 2 * band)],
                      fill=SG.WHITE)
        return im
    if code == "D-3":                                    # one-way road: white arrow up on blue
        im = Image.new("RGB", (w_px, h_px), SG.WHITE)
        d = ImageDraw.Draw(im)
        m = int(0.03 * w_px)
        d.rectangle([m, m, w_px - m - 1, h_px - m - 1], fill=SG.BLUE)
        cx = w_px / 2
        d.rectangle([cx - 0.07 * w_px, 0.42 * h_px, cx + 0.07 * w_px, 0.86 * h_px], fill=SG.WHITE)
        d.polygon([(cx, 0.12 * h_px), (cx + 0.24 * w_px, 0.46 * h_px), (cx - 0.24 * w_px, 0.46 * h_px)], fill=SG.WHITE)
        return im
    if code == "F-10":                                   # lane directions: straight | right turn, dashed lane line between
        im = Image.new("RGB", (w_px, h_px), SG.WHITE)
        d = ImageDraw.Draw(im)
        m = max(2, int(0.02 * w_px))
        d.rectangle([m, m, w_px - m - 1, h_px - m - 1], fill=SG.BLUE)
        st = 0.075 * w_px                                # arrow stroke
        cx = 0.25 * w_px                                 # left lane: straight on
        d.rectangle([cx - st / 2, 0.40 * h_px, cx + st / 2, 0.84 * h_px], fill=SG.WHITE)
        d.polygon([(cx, 0.14 * h_px), (cx + 0.12 * w_px, 0.44 * h_px), (cx - 0.12 * w_px, 0.44 * h_px)], fill=SG.WHITE)
        for k in range(3):                               # lane line: three dashes
            y0 = (0.16 + 0.26 * k) * h_px
            d.rectangle([0.5 * w_px - st / 5, y0, 0.5 * w_px + st / 5, y0 + 0.15 * h_px], fill=SG.WHITE)
        x0 = 0.64 * w_px                                 # right lane: stem up, then bent to the right
        d.rectangle([x0 - st / 2, 0.42 * h_px, x0 + st / 2, 0.84 * h_px], fill=SG.WHITE)
        d.pieslice([x0 - st / 2, 0.42 * h_px - st, x0 + 1.5 * st, 0.42 * h_px + st], 180, 270, fill=SG.WHITE)
        d.rectangle([x0 + st / 2, 0.42 * h_px - st, 0.74 * w_px, 0.42 * h_px], fill=SG.WHITE)
        ya = 0.42 * h_px - st / 2
        d.polygon([(0.90 * w_px, ya), (0.73 * w_px, ya - 0.17 * h_px), (0.73 * w_px, ya + 0.17 * h_px)], fill=SG.WHITE)
        return im
    if code == "F-10-ls":                                # ADR 0172: left turn | straight, dashed lane line between
        im = Image.new("RGB", (w_px, h_px), SG.WHITE)
        d = ImageDraw.Draw(im)
        m = max(2, int(0.02 * w_px))
        d.rectangle([m, m, w_px - m - 1, h_px - m - 1], fill=SG.BLUE)
        st = 0.085 * w_px
        cx = 0.73 * w_px                                 # right lane: straight on
        d.rectangle([cx - st / 2, 0.36 * h_px, cx + st / 2, 0.88 * h_px], fill=SG.WHITE)
        d.polygon([(cx, 0.12 * h_px), (cx + 0.13 * w_px, 0.38 * h_px), (cx - 0.13 * w_px, 0.38 * h_px)], fill=SG.WHITE)
        for k in range(4):                               # lane line: four dashes
            y0 = (0.14 + 0.20 * k) * h_px
            d.rectangle([0.5 * w_px - st / 5, y0, 0.5 * w_px + st / 5, y0 + 0.12 * h_px], fill=SG.WHITE)
        x0 = 0.34 * w_px                                 # left lane: stem up, then bent to the left
        yb = 0.50 * h_px                                 # axis of the horizontal part
        d.rectangle([x0 - st / 2, yb + st / 2, x0 + st / 2, 0.88 * h_px], fill=SG.WHITE)
        d.pieslice([x0 - 1.5 * st, yb - st / 2, x0 + st / 2, yb + 1.5 * st], 270, 360, fill=SG.WHITE)   # rounded elbow
        d.rectangle([0.24 * w_px, yb - st / 2, x0 - st / 2, yb + st / 2], fill=SG.WHITE)
        d.polygon([(0.09 * w_px, yb), (0.25 * w_px, yb - 0.085 * h_px), (0.25 * w_px, yb + 0.085 * h_px)], fill=SG.WHITE)
        return im
    if code == "D-6b-panel":
        im = Image.new("RGB", (w_px, h_px), SG.BLUE)
        d = ImageDraw.Draw(im)
        d.rectangle([2, 0, w_px - 3, h_px - 3], outline=SG.WHITE, width=2)
        d.line([(4, 1), (w_px - 5, 1)], fill=SG.BLUE, width=3)
        # cm92458760: two inset windows. The display content and operating state are UNVERIFIED.
        for left, right in ((0.51, 0.61), (0.76, 0.90)):
            d.rounded_rectangle([left * w_px, 0.20 * h_px, right * w_px, 0.78 * h_px], radius=3,
                                fill=(26, 47, 68))
        return im
    if code in ("D-6", "D-6b", "D-1", "C-12"):            # reuse the project's own drawings (streetscape.signs)
        src = SG.square(code) if code.startswith("D-6") else SG.d1() if code == "D-1" else SG.c12()
        bg = Image.new("RGBA", src.size, (*(SG.YELLOW if code == "D-1" else SG.BLUE), 255))
        return Image.alpha_composite(bg, src.convert("RGBA")).convert("RGB").resize((w_px, h_px), Image.LANCZOS)
    if code in ("E-15", "E-16"):                         # ADR 0236: route number plates, our own drawing by the norm
        px_m = h_px / (SN.ROUTE_NO_STANDALONE_MM["h"] / 1000.0)
        N = SG._Norm(0.210, px_m)
        N.no = {k: v / 1000.0 * px_m for k, v in SN.ROUTE_NO_STANDALONE_MM.items()}
        im = Image.new("RGBA", (w_px, h_px), (*BACK, 255))
        x = 0.0
        for r in [r for r in str(text or "").split("|") if r.strip()]:
            x += N.ref(im, x, h_px / 2, r.strip()) + ROUTE_NO_GAP_M * px_m
        return im.convert("RGB")
    if code == "street_name":
        im = Image.new("RGB", (w_px, h_px), TEAL)
        d = ImageDraw.Draw(im)
        _fit_text(d, (0, 0, w_px, h_px), text or "", SG.WHITE, int(h_px * 0.42))
        return im
    raise KeyError(code)


def _norm_parts(parts):
    """Top-first parts, expanding the legacy A-30 `plate` text into its own part."""
    out = []
    for p in parts:
        code = p["face"]
        if code not in FACE_DIM or code == "plate":
            raise KeyError(f"gate3_sign: unknown face {code!r}")
        out.append(p)
        if p.get("plate"):
            out.append({"face": "plate", "text": str(p["plate"])})
    return out


def assembly_key(parts, post, lower, *, mount_offset=None, rear_frame=False):
    normalized = _norm_parts(parts)
    key = ([(p["face"], p.get("text")) for p in normalized], post, round(float(lower), 2))
    geometry = [(p.get("width_m"), p.get("gap_above_m")) for p in normalized]
    if mount_offset is not None or rear_frame or any(g != (None, None) for g in geometry):
        key += (geometry, mount_offset, rear_frame)
    return "G3" + hashlib.sha1(repr(key).encode()).hexdigest()[:8]


def atlas(parts, post):
    """(image, cells): faces stacked top to bottom, post / back swatches in a strip on the right.
    cells = [(code, w_m, h_m, shape, (x0, y0, x1, y1) px)], swatch pixel centres under "post" / "back"."""
    dims = []
    for p in _norm_parts(parts):
        code, text = p["face"], p.get("text")
        shape, width, height = face_dim(code, text)
        if "width_m" in p:
            authored_width = float(p["width_m"])
            if not math.isfinite(authored_width) or authored_width <= 0:
                raise ValueError(f"{code}: invalid width_m")
            height *= authored_width / width
            width = authored_width
        dims.append((code, text, shape, width, height))
    wmax = max(d[3] for d in dims)
    W = int(round(wmax * PX_M)) + SWATCH_PX
    H = sum(int(round(d[4] * PX_M)) for d in dims)
    im = Image.new("RGB", (W, H), BACK)
    if any(code in SN.FOIL_TYPE_2_FACES for code, *_ in dims):
        im.info["retroreflective_type"] = 2
    cells, y = [], 0
    for code, text, shape, w, h in dims:
        wp, hp = int(round(w * PX_M)), int(round(h * PX_M))
        im.paste(draw_face(code, wp, hp, text), (0, y))
        cells.append((code, w, h, shape, (0, y, wp, y + hp)))
        y += hp
    d = ImageDraw.Draw(im)
    x0 = W - SWATCH_PX
    d.rectangle([x0, 0, W - 1, H // 2 - 1], fill=TEAL if post == "teal" else GALV)
    d.rectangle([x0, H // 2, W - 1, H - 1], fill=BACK)
    sw = {"post": ((x0 + SWATCH_PX / 2) / W, 1 - (H / 4) / H), "back": ((x0 + SWATCH_PX / 2) / W, 1 - (3 * H / 4) / H)}
    return im, cells, sw


def _outline(shape, w, h):
    """Outline in the plate plane (x right of the sign's own left..., z up), centred on the cell, clockwise in (x, z)
    = facing +y (same rule as props.board)."""
    if shape == "tri_up":
        return [(-w / 2, -h / 2), (0.0, h / 2), (w / 2, -h / 2)]
    if shape == "tri_down":
        return [(-w / 2, h / 2), (w / 2, h / 2), (0.0, -h / 2)]
    if shape == "diamond":
        return [(-w / 2, 0.0), (0.0, h / 2), (w / 2, 0.0), (0.0, -h / 2)]
    if shape == "disc":                                  # ADR 0172: 16-gon, clockwise from the left
        return [(-w / 2 * math.cos(2 * math.pi * k / 16), h / 2 * math.sin(2 * math.pi * k / 16)) for k in range(16)]
    if shape == "rounded_rect":
        r = min(0.030, w / 2, h / 2)  # R30, rys. 2.4.1(a)
        corners = [(-1, 1, math.pi), (1, 1, math.pi / 2), (1, -1, 0), (-1, -1, -math.pi / 2)]
        return [(sx * (w / 2 - r) + r * math.cos(start - k * math.pi / 4),
                 sz * (h / 2 - r) + r * math.sin(start - k * math.pi / 4))
                for sx, sz, start in corners for k in range(3)]
    return [(-w / 2, -h / 2), (-w / 2, h / 2), (w / 2, h / 2), (w / 2, -h / 2)]


def assembly_mesh(parts, post="galv", lower=2.0, *, mount_offset=None, rear_frame=False):
    """(lod0, lod1, collision) of one sign: Ø60 mm post, faces stacked from `lower` (lowest part's lower edge) with
    5 cm gaps, grey backs. Local frame as every prop: +y = the face normal, z up, origin at the ground.
    Returns also the atlas image and the overall (width, height) for the `boards` registry."""
    im, cells, sw = atlas(parts, post)
    W, H = im.size
    key = assembly_key(parts, post, lower, mount_offset=mount_offset, rear_frame=rear_frame)
    mat = f"sign_{key}"
    centres, z = [], float(lower)
    for cell, part in zip(reversed(cells), reversed(_norm_parts(parts))):
        centres.append((cell, z + cell[2] / 2))
        gap = float(part.get("gap_above_m", 0.05))
        if not math.isfinite(gap) or gap < 0:
            raise ValueError(f"{cell[0]}: invalid gap_above_m")
        z += cell[2] + gap
    top = z
    r = S.SIGN_POST_D / 2
    mounted = mount_offset is not None
    side_mounted = mounted and mount_offset != 0
    if side_mounted:
        if len(cells) != 1 or cells[0][0] != "street_name" or not math.isfinite(mount_offset):
            raise ValueError("side lamp mount requires one street_name face and a finite mount_offset_m")
        plate_x = mount_offset + math.copysign(cells[0][1] / 2, mount_offset)
    else:
        plate_x = 0.0
    yf = 0.015 if side_mounted else (0.13 if mounted else r + 0.012 + 0.025)
    yb = yf - 0.025
    out = []
    # U-4a trades two sides of the short post for rounded corners on the face and back (ADR 0125's 40-tri budget).
    post_segments = (6, 4) if any(cell[3] == "rounded_rect" for cell in cells) else (8, 4)
    for seg in post_segments:
        m = PP.Mesh()
        pm = PP.Mesh()
        if side_mounted:
            (_, _, h, _, _), zc = centres[0]
            reach = mount_offset + math.copysign(0.03, mount_offset)
            for z_arm in (zc - 0.30 * h, zc + 0.30 * h):
                pm.box("p", [reach / 2, yb, z_arm], abs(reach) / 2, 0.015, 0.012)
        elif mounted:
            for (_, _, h, _, _), zc in centres:
                for dz in (-0.22 * h, 0.22 * h):
                    pm.box("p", [0.0, yb / 2, zc + dz], 0.055, yb / 2, 0.016)
        else:
            wide = max((c[1] for c in cells if c[0] in TWO_POSTS), default=0.0)
            for xp in ((-0.3 * wide, 0.3 * wide) if wide else (0.0,)):
                pm.tube("p", [xp, 0, -0.03], [xp, 0, top], r, None, seg)
                if rear_frame:
                    for (_, _, h, shape, _), zc in centres:
                        z_offsets = (0.18 * h,) if shape == "tri_down" else (-0.22 * h, 0.22 * h)
                        for dz in z_offsets:
                            pm.box("p", [xp, 0.009, zc + dz], 0.047, yb - 0.008, 0.016)
        Vs, Ts, UVs = pm.prims["p"]
        off = 0
        for V, T in zip(Vs, Ts):                         # Mesh.add offsets T by the vertices added before
            m.add(mat, V, np.asarray(T) - off, np.tile(sw["post"], (len(V), 1)))
            off += len(V)
        for (code, w, h, shape, (x0, y0, x1, y1)), zc in centres:
            pts = _outline(shape, w, h)
            V = [[plate_x + x, yf, zc + zz] for x, zz in pts]
            # u mirrored like props.plate / props.board (seen from +y in Unity, local +x is on the viewer's left)
            UV = [((x0 + (0.5 - x / w) * (x1 - x0)) / W, 1 - (y0 + (0.5 - zz / h) * (y1 - y0)) / H) for x, zz in pts]
            n = len(pts)
            # Trigonometry at rounded corners can put an atlas-edge coordinate just outside [0, 1].
            m.add(mat, V, [(0, k, k + 1) for k in range(1, n - 1)], np.clip(UV, 0.0, 1.0))
            inset = 0.94 if rear_frame else 1.0
            Vb = [[plate_x + x * inset, yb, zc + zz * inset] for x, zz in pts]
            m.add(mat, Vb, [(0, k + 1, k) for k in range(1, n - 1)], np.tile(sw["back"], (n, 1)))
            if rear_frame or mounted:
                uv_back = (sw["back"],) * 4
                rim = [[plate_x + x, yb - 0.012, zc + zz] for x, zz in pts]
                for k in range(n):
                    j = (k + 1) % n
                    if rear_frame:
                        m.quad(mat, V[k], rim[k], rim[j], V[j], uv_back)
                        m.quad(mat, rim[k], Vb[k], Vb[j], rim[j], uv_back)
                    else:
                        m.quad(mat, V[k], Vb[k], Vb[j], V[j], uv_back)
        out.append(m)
    col = None
    if not mounted:
        col = PP.Mesh()
        col.tube("collision_steel", [0, 0, 0], [0, 0, min(top, 2.6)], 0.05, None, 4)
    wmax = max(c[1] for c in cells)
    return out[0], out[1], col, im, (wmax + SWATCH_PX / PX_M, H / PX_M), key, top


# ------------------------------------------------------------------------------------------------------ placement
def _bearing_vec(deg):
    a = math.radians(float(deg))
    return np.array([math.sin(a), math.cos(a)])


def _locate_along(net, graph_nodes, origin, spec):
    """(point E/N, travel unit vector) for `along`, or None when the way / node is not in the network."""
    from .landmarks import _chains
    nd = graph_nodes.get(spec["before_node"])
    if nd is None:
        return None
    xy = np.array([nd["x"] - origin[0], nd["y"] - origin[1]])
    for d_, c, s_node in _chains(net, spec["osm_way"], xy):
        if d_ > 15:
            break
        dirn = int(c.dirn[c.idx(s_node)]) or 1
        s = s_node - dirn * float(spec["distance_m"])
        if not 0 < s < c.length:
            continue
        t, _ = c.line.frame(s)
        travel = t * dirn
        side = spec.get("side", "R")
        # chain-lateral sign of that side of TRAVEL (chain +lateral = left of the chain direction)
        sgn = (1.0 if side == "L" else -1.0) * (1.0 if dirn > 0 else -1.0)
        cs = "L" if sgn > 0 else "R"
        kind, h, w, depth, mat = side_params(c, cs, s)
        off = spec.get("offset_m")
        lat = float(c.hw_at(s)) + (S.KERB_TOP_W + S.SIGN_LATERAL if off is None else float(off))
        if off is None and kind == RURAL:                 # rural shoulder: behind it
            lat = float(c.hw_at(s)) + side_extent(kind, h, w, depth, mat) + 0.5
        return c.line.offset_point(s, sgn * lat), travel
    return None


UNDER_DECK_M = 2.5            # top surface this far above the terrain = a bridge deck over the point
SNAP_MAX_M = 8.0              # authored positions come from a 0.25 m orthophoto; generated islands differ by metres
SNAP_CLEAR_M = 0.6            # post axis behind the carriageway edge after a snap (plate edge stays off the kerb)


def off_carriageway(carriage, p):
    """p if it is off the carriageway, else the nearest point SNAP_CLEAR_M behind the carriageway edge when that is
    within SNAP_MAX_M (the generated island / verge differs from the orthophoto by a metre or two), else None."""
    from shapely.geometry import Point
    pt = Point(float(p[0]), float(p[1]))
    if not carriage.contains(pt):
        return np.asarray(p, float)
    b = carriage.boundary
    e = np.array(b.interpolate(b.project(pt)).coords[0])
    d = float(np.hypot(*(e - p)))
    if d > SNAP_MAX_M:
        return None
    u = (e - p) / d if d > 1e-6 else np.array([1.0, 0.0])
    q = e + u * SNAP_CLEAR_M
    return q if not carriage.contains(Point(float(q[0]), float(q[1]))) else None


def build(pl, net, graph, overrides, origin, boards, report, carriage=None, islands=()):
    """Place every `gate3_sign` override. `boards` gets the texture of each distinct assembly (exported as
    art-source/world/signs/<key>.png, material sign_<key>); the prototype sign_g3_<key> is registered in PROTOS.
    `islands` = built roads.gores.Island objects: authored kerbed islands lie ON the carriageway footprint, a sign
    whose authored position is on one stands there, on the island top (ADR 0128)."""
    from shapely.geometry import Point
    from .furniture import sign_footprint
    rep = {"signs": [], "stale": []}
    nodes = {n["id"]: n for n in graph["nodes"]}
    lamps = _lamps(pl, overrides, rep, carriage, islands)
    for o in overrides:
        if o.get("kind") != KIND:
            continue
        try:
            parts, post, lower = o["parts"], o.get("post", "galv"), float(o.get("lower_edge_m", S.SIGN_H_MIN))
            lamp = lamps[o["mount_lamp"]] if "mount_lamp" in o else None
            mount_offset = float(o["mount_offset_m"]) if lamp is not None else None
            lod0, lod1, col, im, (wm, hm), key, top = assembly_mesh(
                parts, post, lower, mount_offset=mount_offset, rear_frame=o.get("rear_frame", False))
        except (KeyError, TypeError, ValueError) as e:
            rep["stale"].append(f"{o['id']}: {e}")
            continue
        if lamp is not None:
            p = np.array([lamp["e"], lamp["n"]])
            travel = _bearing_vec(o["travel_bearing_deg"])
        elif "along" in o:
            hit = _locate_along(net, nodes, origin, o["along"])
            if hit is None:
                rep["stale"].append(f"{o['id']}: along not found")
                continue
            p, travel = hit
            if "travel_bearing_deg" in o:
                travel = _bearing_vec(o["travel_bearing_deg"])
        else:
            p = np.asarray(o["at_en"], float)
            travel = _bearing_vec(o["travel_bearing_deg"])
        if hasattr(pl, "priority") and f"override:{o['id']}" in pl.priority.custom:
            if not pl.priority.authored_clear(net, p, travel):
                pl.priority.dropped.append(f"override:{o['id']}")
                # The independently surveyed D-1 above a secondary A-7 stays on its post.
                parts = [part for part in parts if part["face"] == "D-1"]
                if not parts:
                    rep.setdefault("priority_excluded", []).append(o["id"])
                    continue
                pl.priority.custom.discard(f"override:{o['id']}")
                lod0, lod1, col, im, (wm, hm), key, top = assembly_mesh(
                    parts, post, lower, mount_offset=mount_offset, rear_frame=o.get("rear_frame", False))
        moved = 0.0
        isl = next((i for i in islands if i.poly.contains(Point(float(p[0]), float(p[1])))), None)
        if lamp is None and isl is None and carriage is not None:
            q = off_carriageway(carriage, p)
            if q is None:
                rep["stale"].append(f"{o['id']}: on a carriageway at {[round(float(v), 1) for v in p]}")
                continue
            moved, p = float(np.hypot(*(q - p))), q
        under = False
        if lamp is not None:
            base_z = lamp["z"]
        elif isl is not None:
            base_z = isl.top_z(p)
        else:
            # A bridge deck can be the top surface: stand on the ground unless the entry says on_deck.
            zs = float(pl.zsurf(np.array([p[0]]), np.array([p[1]]))[0])
            zg = float(pl.zground(np.array([p[0]]), np.array([p[1]]))[0]) if pl.zground is not None else zs
            under = (zs - zg) > UNDER_DECK_M and not o.get("on_deck")
            base_z = zg if under else zs
        yaw = PP_yaw(-travel)
        clearance = {}
        if lamp is None and any(part["face"] in TWO_POSTS for part in parts):
            footprint = sign_footprint(np.round(p, 3), round(yaw, 4), wm - SWATCH_PX / PX_M)
            walk_z = pl.sidewalk_surface.max_over(footprint) if pl.sidewalk_surface is not None else -math.inf
            surface_z = pl.surf.max_over(footprint) if pl.surf is not None else -math.inf
            if math.isfinite(walk_z):
                surface_z, minimum = walk_z, S.SIGN_H_SIDEWALK
            else:
                surface_z, minimum = max(base_z, surface_z), S.SIGN_H_MIN
                if pl.zvis is not None:
                    surface_z = max(surface_z, float(np.max(pl.zvis(*footprint.T))))
            need = surface_z + minimum - round(base_z, 3)
            if need > lower + 1e-8:
                lower = math.ceil(need * 100) / 100  # assembly key quantizes lower edge to centimetres
                lod0, lod1, col, im, (wm, hm), key, top = assembly_mesh(
                    parts, post, lower, rear_frame=o.get("rear_frame", False))
            clearance = {"surface_z": round(surface_z, 3), "minimum_m": minimum,
                         "lower_edge_z": round(round(base_z, 3) + lower, 3)}
        proto = f"sign_g3_{key}"
        PROTOS[proto] = (lod0, lod1, col)
        boards[key] = (round(wm, 3), round(hm, 3), im)
        z = pl.add(proto, p, yaw, z=base_z, src=f"override:{o['id']}")
        replace_crossing = o.get("replaces_crossing_sign_node")
        if replace_crossing is not None:
            src = f"osm:node/{replace_crossing}"
            pl.items[:] = [it for it in pl.items if not (
                it["src"] == src and it["p"] in ("sign_post", "plate_D-6"))]
        face_confidence = {part["face"]: part["confidence"] for part in parts if "confidence" in part}
        rep["signs"].append({"id": o["id"], "proto": proto, "at": [round(float(v), 1) for v in p], "z": round(float(z), 2),
                             "faces": [part["face"] for part in _norm_parts(parts)], "top_m": round(top, 2),
                             **({"face_confidence": face_confidence} if face_confidence else {}),
                             **({"mount_lamp": o["mount_lamp"]} if lamp is not None else {}),
                             **({"replaces_crossing_sign_node": replace_crossing} if replace_crossing is not None else {}),
                             "snapped_m": round(moved, 2), "under_deck": bool(under),
                             **({"island": isl.id} if isl is not None else {}),
                             "travel_bearing_deg": round(math.degrees(math.atan2(travel[0], travel[1])) % 360, 1),
                             "mapillary": o.get("mapillary", []),
                             **({"photo": o["photo"]} if o.get("photo") else {}),
                             **({"r2": o["r2"]} if o.get("r2") else {}), **clearance})
    _signals(pl, overrides, rep, carriage, islands)
    report["gate3_landmarks"] = rep
    return rep


def _lamps(pl, overrides, rep, carriage, islands):
    """ADR 0172: place authored lamps on a verge or on the top of an authored island."""
    from shapely.geometry import Point
    placed = {}
    for o in overrides:
        if o.get("kind") != KIND_LAMP:
            continue
        try:
            p, proto, arm = np.asarray(o["at_en"], float), str(o["proto"]), _bearing_vec(o["arm_bearing_deg"])
        except KeyError as e:
            rep["stale"].append(f"{o['id']}: {e}")
            continue
        isl = next((i for i in islands if i.poly.contains(Point(*p))), None)
        q = off_carriageway(carriage, p) if carriage is not None and isl is None else p
        if q is None or not proto.startswith("lamp_"):
            rep["stale"].append(f"{o['id']}: on a carriageway or not a lamp prototype ({proto})")
            continue
        if proto == FLUSH_LAMP:
            d = S.LAMP["G"]
            PROTOS[proto] = PP.lamp(d["h"], d["bracket"], footing=False, base_radius=0.105)
        z = pl.add(proto, q, PP_yaw(arm), z=isl.top_z(q) if isl is not None else None, src=f"override:{o['id']}")
        item = placed[o["id"]] = pl.items[-1]
        replace_radius = float(o.get("replace_rule_within_m", 0))
        removed = 0
        if replace_radius > 0:
            count = len(pl.items)
            pl.items[:] = [it for it in pl.items if not (
                it["p"].startswith("lamp_") and it["src"].startswith("rule:")
                and abs(it["z"] - item["z"]) < UNDER_DECK_M
                and math.hypot(it["e"] - item["e"], it["n"] - item["n"]) < replace_radius)]
            removed = count - len(pl.items)
        if isl is not None:
            if not hasattr(pl, "on_authored_island"):
                pl.on_authored_island = set()
            pl.on_authored_island.add((round(item["e"], 2), round(item["n"], 2)))
        rep.setdefault("lamps", []).append({"id": o["id"], "proto": proto, "at": [round(item[k], 1) for k in ("e", "n")],
                                            "z": round(float(z), 2),
                                            **({"rule_lamps_removed": removed} if replace_radius else {}),
                                            "snapped_m": round(math.hypot(
                                                item["e"] - p[0], item["n"] - p[1]), 2)})
    return placed


def _signals(pl, overrides, rep, carriage, islands):
    """ADR 0161: `gate3_signal` overrides, placed exactly as furniture.signals places a rule signal."""
    from shapely.geometry import Point
    for o in overrides:
        if o.get("kind") != KIND_SIGNAL:
            continue
        try:
            p = np.asarray(o["at_en"], float)
            # prototype +y = the lens side: it looks back along the travel direction, at the drivers
            face = -_bearing_vec(o["travel_bearing_deg"])
        except KeyError as e:
            rep["stale"].append(f"{o['id']}: {e}")
            continue
        moved = 0.0
        isl = next((i for i in islands if i.poly.contains(Point(float(p[0]), float(p[1])))), None)
        if isl is None and carriage is not None:
            q = off_carriageway(carriage, p)
            if q is None:
                rep["stale"].append(f"{o['id']}: on a carriageway at {[round(float(v), 1) for v in p]}")
                continue
            moved, p = float(np.hypot(*(q - p))), q
        lit = str(o.get("lit", "red"))
        src = f"override:{o['id']}"
        zkw = {"z": isl.top_z(p)} if isl is not None else {}
        if isl is not None:      # furniture.clear_carriageway works on the 2D footprint: the island is inside it
            if not hasattr(pl, "on_authored_island"):
                pl.on_authored_island = set()
            pl.on_authored_island.add((round(round(float(p[0]), 3), 2), round(round(float(p[1]), 3), 2)))
        mast = "arm_bearing_deg" in o
        heads = []
        if mast:
            arm_m = float(o.get("arm_m", 6.0))
            proto = next((k for k, v in S.SIGNAL_MAST_ARMS.items() if abs(v - arm_m) < 0.05), None)
            heads = [float(d) for d in o.get("arm_heads_m", [5.0])]
            if proto is None or not heads or max(heads) > arm_m or min(heads) < S.SIGNAL_MAST_BEND_R:
                rep["stale"].append(f"{o['id']}: arm_m {arm_m} / arm_heads_m {heads} (arms: "
                                    f"{sorted(S.SIGNAL_MAST_ARMS.values())}, heads between the bend and the tip)")
                continue
            arm = _bearing_vec(o["arm_bearing_deg"])
            z = pl.add_signal_mast(proto, p, arm, face, [p + arm * d for d in heads], lit, src, **zkw)
        else:
            z = pl.add("signal_pole", p, PP_yaw(face), src=src, **zkw)
        if o.get("pole_head", True) or not mast:
            pl.add(f"signal_head_side_{lit}", p + face * 0.15, PP_yaw(face), z=z + 2.9, src=src)
        rep.setdefault("signals", []).append({"id": o["id"], "at": [round(float(v), 1) for v in p], "mast": mast,
                                              "snapped_m": round(moved, 2), "lit": lit,
                                              **({"arm_heads_m": heads} if mast else {})})


def PP_yaw(f):
    """Yaw (rad) that turns local +y onto direction f (E, N); same convention as furniture.yaw_of."""
    return math.atan2(f[1], f[0]) - math.pi / 2
