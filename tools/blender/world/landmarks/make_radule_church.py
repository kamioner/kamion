"""Build the Radule church and render its near/far silhouette in Blender 4.2.

blender -b --factory-startup --python-exit-code 1 -P tools/blender/world/landmarks/make_radule_church.py -- --qa artifacts/codex-hero-raduly-s25/blender

GUGiK LoD2 is the envelope. Dimensions of facade elements are WORKING_VALUE and
are derived from observations listed in the asset's reference register.
"""
from __future__ import annotations

import argparse
import json
import math
from pathlib import Path
import sys

import bpy
import numpy as np
from mathutils import Vector
sys.path.insert(0, str(Path(__file__).resolve().parent))
from landmark_export import M, REPO, SurfaceMesh, export_landmark

ASSET = "radule_church"
PROTOTYPE = "landmark_" + ASSET
SOURCE = REPO / "art-source/world/landmarks" / ASSET
CAMERAS = REPO / "Data/Regions/s8-09/control_cameras_place.authored.json"
WALL, BASE, ROOF, GLASS, METAL = (
    "radule_lime", "radule_plinth", "radule_sheet", "glass", "hall_flashing",
)
TRIM = "radule_ochre"
PATINA = "radule_patina"
LANTERN_GLASS = "radule_lantern_glass"
REVEAL = "radule_tower_reveal"
WINDOW_FRAME = "radule_window_frame"
FLASHING = "radule_flashing"
PAVING = "yard_paving"
CONCRETE = "radule_steps"
FENCE = "radule_iron"
DOOR = "wood_planks_stain"
JOINERY = "wood_trim_brown"
CROWN = "radule_crown_metal"
BRICK = "chimney_brick"
LIMITS = (12000, 3000)


def clip(ring, axis, threshold, sign):
    """Clip a planar ring to one side of an axis-aligned line."""
    result = []
    for a, b in zip(ring, ring[1:] + ring[:1]):
        da = (a[axis] - threshold) * sign
        db = (b[axis] - threshold) * sign
        if da >= 0:
            result.append(a)
        if da * db < 0:
            result.append(a.lerp(b, da / (da - db)))
    return result


def facade(mesh, raw, openings, base_depth, fine, *, wall_id, facade_detail=None,
           lantern=False, rake=False, door=None):
    pts = [Vector((x, y, -base_depth if z == 0 else z)) for x, y, z in raw[:-1]]
    n = sum((p.cross(q) for p, q in zip(pts, pts[1:] + pts[:1])), Vector()).normalized()
    u = Vector((0, 0, 1)).cross(n).normalized()
    a = min(pts, key=lambda p: p.dot(u))
    ring = [Vector(((p - a).dot(u), p.z)) for p in pts]

    def project(p, depth):
        return Vector((a.x, a.y, 0)) + p.x * u + Vector((0, 0, p.y)) + depth * n

    def panel(poly, mat, runoff=None):
        if len(poly) >= 3:
            mesh.face([project(p, 0) for p in poly], mat, normal=n, u=u, uv1=runoff)

    def relief(poly, depth, mat):
        face = [project(p, depth) for p in poly]
        mesh.face(face, mat, normal=n, u=u)
        if fine:
            back = [project(p, 0) for p in poly]
            for i in range(len(poly)):
                j = (i + 1) % len(poly)
                mesh.face([back[i], back[j], face[j], face[i]], mat)

    def ledge(x0, x1, bottom, top, depth, mat):
        relief([Vector(p) for p in ((x0, bottom), (x1, bottom), (x1, top), (x0, top))], depth, mat)

    def fascia(poly, lo, hi, depth, mat):
        # Clip each panel before adding the lip so it terminates at the openings.
        strip = clip(clip(poly, 1, lo, 1), 1, hi, -1)
        if len(strip) >= 3:
            relief(strip, depth, mat)

    eaves = sorted((sorted((p, q), key=lambda v: v.x)
                    for p, q in zip(ring, ring[1:] + ring[:1])
                    if min(p.y, q.y) > 0 and abs(p.x - q.x) > 0.02),
                   key=lambda segment: segment[0].x)

    def weathered_wall(poly, runoff):
        if runoff is not None:
            panel(poly, WALL, runoff)
            return
        # Cut at every break in the eaves so the interpolated drip distance
        # follows each sloping section of the surveyed wall.
        for left, right in eaves:
            section = clip(clip(poly, 0, left.x, 1), 0, right.x, -1)
            def from_eave(p, left=left, right=right):
                station = (p - a).dot(u)
                height = left.y + (right.y - left.y) * (station - left.x) / (right.x - left.x)
                return station + wall_id * 3.17, 1 + max(0, height - p.z)
            panel(section, WALL, from_eave)

    def band(poly, runoff=None):
        if base_depth and facade_detail:
            plinth = facade_detail["plinth_top_m"]
            low, high = facade_detail["cornice_z_m"]
            panel(clip(poly, 1, plinth, -1), BASE)
            poly = clip(poly, 1, plinth, 1)
            weathered_wall(clip(poly, 1, low, -1), runoff)
            fascia(poly, low, high, 0.09 if fine else 0, TRIM)
            if fine:
                lip = facade_detail["plinth_lip_m"]
                fascia(poly, plinth, plinth + lip, 0.08, BASE)
            poly = clip(poly, 1, high, 1)
        elif base_depth:
            panel(clip(poly, 1, 0.62, -1), BASE)
            poly = clip(poly, 1, 0.62, 1)
        if facade_detail and base_depth:
            weathered_wall(poly, runoff)
        else:
            panel(poly, WALL)

    if rake:
        for p, q in zip(ring, ring[1:] + ring[:1]):
            if min(p.y, q.y) <= 0 or abs(p.x - q.x) < 0.02:
                continue
            left, right = sorted((p, q), key=lambda point: point.x)
            bottom = Vector((0, 0.13))
            profile = (left - bottom, right - bottom, right, left)
            relief(profile, 0.08, TRIM)

    cuts = [*openings, door] if door else openings
    for window in sorted(cuts, key=lambda extents: extents[0]):
        x0, x1, z0, z1 = window
        is_door = window is door
        border = 0.13 if lantern else 0.18 if is_door else 0.14
        left, right, bottom, top = x0 - border, x1 + border, z0 - border, z1 + border
        band(clip(ring, 0, left, -1))
        strip = clip(clip(ring, 0, left, 1), 0, right, -1)
        hole = clip(clip(strip, 1, bottom, 1), 1, top, -1)
        area = abs(sum(p.x * q.y - q.x * p.y for p, q in zip(hole, hole[1:] + hole[:1]))) / 2
        if not math.isclose(area, (right - left) * (top - bottom), abs_tol=0.005):
            raise ValueError(f"Opening {window} lies outside the surveyed facade")
        def below_sill(p, x0=x0, z0=z0):
            return (p - a).dot(u) - x0 + wall_id * 1.71, 65 + max(0, z0 - p.z)

        band(clip(strip, 1, bottom, -1), None if is_door else below_sill)
        band(clip(strip, 1, top, 1))
        boundary = [Vector(p) for p in ((left, bottom), (right, bottom), (right, top), (left, top))]
        inner = [Vector(p) for p in ((x0, z0), (x1, z0), (x1, z1), (x0, z1))]
        lip = 0.08 if fine else 0.025
        recess = 0.36 if is_door else 0.24 if x1 - x0 > 0.55 else 0.16
        outer = [project(p, 0) for p in boundary]
        trim = [project(p, lip) for p in boundary]
        rim = [project(p, lip) for p in inner]
        inset = [project(p, -recess) for p in inner]
        glazing = LANTERN_GLASS if lantern and fine else GLASS
        mesh.face(inset, DOOR if is_door else glazing, normal=n, u=(0, 0, 1) if is_door else u)
        for i in range(4):
            j = (i + 1) % 4
            if fine:
                mesh.face([outer[i], outer[j], trim[j], trim[i]], TRIM)
            mesh.face([trim[i], trim[j], rim[j], rim[i]], TRIM, normal=n, u=u)
            mesh.face([rim[i], rim[j], inset[j], inset[i]], REVEAL)
        joinery_depth = -recess + 0.042
        frame_width = 0.045 if x1 - x0 < 0.65 else 0.065

        def fitted_bar(lo, hi, start, end, mat, solid):
            points = [Vector(p) for p in ((lo, start), (hi, start), (hi, end), (lo, end))]
            front = [project(p, joinery_depth) for p in points]
            if solid:
                # The bars stand proud of the glazing and cast a shadow in the reveal.
                mesh.extrude([project(p, -recess + 0.002) for p in points], front, mat)
            else:
                mesh.face(front, mat, normal=n, u=u)

        frame = ((x0, x0 + frame_width, z0, z1), (x1 - frame_width, x1, z0, z1),
                 (x0 + frame_width, x1 - frame_width, z0, z0 + frame_width),
                 (x0 + frame_width, x1 - frame_width, z1 - frame_width, z1))
        for bar in frame:
            fitted_bar(*bar, JOINERY if is_door else WINDOW_FRAME, fine)
        if fine:
            xc = (x0 + x1) / 2
            bars = []
            if lantern or is_door:
                bars.append((xc - 0.036, xc + 0.036, z0 + frame_width, z1 - frame_width))
            if lantern:
                zc = (z0 + z1) / 2
                bars.extend((lo, hi, zc - 0.035, zc + 0.035)
                            for lo, hi in ((x0, xc - 0.043), (xc + 0.043, x1)))
            elif not is_door:
                for fraction in ((0.32, 0.64) if z1 - z0 > 3.0 else (0.56,)):
                    zc = z0 + (z1 - z0) * fraction
                    bars.append((x0 + frame_width, x1 - frame_width, zc - 0.034, zc + 0.034))
            if is_door:
                for x in (xc - 0.13, xc + 0.13):
                    handle = [(x - 0.025, z0 + 0.89), (x + 0.025, z0 + 0.89),
                              (x + 0.025, z0 + 1.13), (x - 0.025, z0 + 1.13)]
                    mesh.extrude([project(Vector(p), joinery_depth) for p in handle],
                                 [project(Vector(p), joinery_depth + 0.05) for p in handle], METAL)
            for bar in bars:
                fitted_bar(*bar, JOINERY if is_door else WINDOW_FRAME, True)
            if not is_door:
                ledge(left - 0.035, right + 0.035, z0 - 0.075, z0, 0.22, FLASHING)
        ring = clip(ring, 0, right, 1)
    band(ring)
    if door:
        entrance(mesh, project, door, facade_detail["entrance"], fine)
    if base_depth and facade_detail:
        roof_edge_details(mesh, project, eaves, facade_detail["gutters_m"].get(str(wall_id), ()), fine)


def entrance(mesh, project, door, settings, fine):
    x0, x1, sill, head = door
    centre = (x0 + x1) / 2

    def slab(width, back, front, lo, hi, mat):
        half = width / 2
        # project() uses a positive outward depth, opposite the local face winding.
        points = [(centre - half, front), (centre + half, front),
                  (centre + half, back), (centre - half, back)]
        mesh.prism([project(Vector((x, 0)), depth).xy for x, depth in points], lo, hi, mat)

    for (front, tread), (back, _) in zip(settings["steps_m"], [*settings["steps_m"][1:], (-0.02, 0)]):
        slab(settings["step_width_m"], back, front, -0.35, sill + tread, CONCRETE)
    last_front = settings["steps_m"][0][0]
    stations = [(last_front, settings["steps_m"][0][1] + sill - 0.13), *settings["walk_m"]]
    for (back, lo), (front, hi) in zip(stations, stations[1:]):
        half = settings["walk_width_m"] / 2
        top = [project(Vector((centre + x, z)), d)
               for x, d, z in ((-half, front, hi), (half, front, hi), (half, back, lo), (-half, back, lo))]
        mesh.extrude([p - Vector((0, 0, 0.18)) for p in top], top, PAVING)

    # One folded sheet on two steel cantilevers, with a drip edge in front.
    half = settings["canopy_width_m"] / 2
    reach = settings["canopy_reach_m"]
    top = [project(Vector((centre + x, head + z)), d)
           for x, d, z in ((-half, reach, 0.36), (half, reach, 0.36), (half, 0, 0.56), (-half, 0, 0.56))]
    mesh.extrude([p - Vector((0, 0, 0.10)) for p in top], top, FLASHING)
    if fine:
        for x in (x0 - 0.24, x1 + 0.24):
            profile = [project(Vector((x, head + h)), d)
                       for d, h in ((0.01, 0.04), (reach - 0.13, 0.27), (0.01, 0.41))]
            offset = project(Vector((x + 0.055, 0)), 0) - project(Vector((x, 0)), 0)
            mesh.extrude(profile[::-1], [p + offset for p in reversed(profile)], FENCE)


def tube(mesh, path, radius, sides, mat):
    rings = []
    for i, p in enumerate(path):
        axis = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized()
        # The downpipe bends within one vertical plane. Its binormal stays fixed.
        radial = axis.cross((path[1] - path[0]).cross(path[-1] - path[0])).normalized()
        if not radial.length:
            radial = axis.orthogonal().normalized()
        tangent = axis.cross(radial)
        rings.append([p + radius * (math.cos(k * math.tau / sides) * radial +
                                    math.sin(k * math.tau / sides) * tangent) for k in range(sides)])
    mesh.face(rings[0][::-1], mat)
    mesh.face(rings[-1], mat)
    for lo, hi in zip(rings, rings[1:]):
        for i in range(sides):
            j = (i + 1) % sides
            mesh.face([lo[i], lo[j], hi[j], hi[i]], mat)


def roof_edge_details(mesh, project, eaves, outlets, fine):
    for left, right in eaves:
        def edge(p, d, z):
            return project(p + Vector((0, z)), d)

        # Tuck the flashing against the surveyed roof edge. The hem and soffit
        # show separately when seen from below.
        mesh.face([edge(left, -0.03, 0.045), edge(right, -0.03, 0.045),
                   edge(right, 0.24, -0.005), edge(left, 0.24, -0.005)], ROOF, normal=(0, 0, 1))
        mesh.face([edge(left, 0, -0.15), edge(left, 0.24, -0.12),
                   edge(right, 0.24, -0.12), edge(right, 0, -0.15)], FLASHING, normal=(0, 0, -1))
        mesh.face([edge(left, 0.24, -0.12), edge(right, 0.24, -0.12),
                   edge(right, 0.24, -0.005), edge(left, 0.24, -0.005)], FLASHING)
        if not fine or not any(left.x < x < right.x for x in outlets):
            continue
        # Hemmed half-round gutter on drainage edges, with an outlet and two bends at the eaves.
        profile = [(0.235, -0.09), (0.262, -0.162), (0.31, -0.188),
                   (0.368, -0.165), (0.397, -0.095), (0.377, -0.085),
                   (0.348, -0.148), (0.31, -0.164), (0.28, -0.144), (0.255, -0.086)]
        mesh.extrude([edge(left, d, z) for d, z in reversed(profile)],
                     [edge(right, d, z) for d, z in reversed(profile)], FLASHING)
        for x in (x for x in outlets if left.x < x < right.x):
            p = left.lerp(right, (x - left.x) / (right.x - left.x))
            path = [edge(p, d, z) for d, z in ((0.31, -0.16), (0.31, -0.37), (0.105, -0.63))]
            path.extend(project(Vector((x, z)), d) for d, z in ((0.105, 0.48), (0.18, 0.25), (0.28, 0.22)))
            tube(mesh, path, 0.057, 8, FLASHING)
            for z in (1.14, 3.78, p.y - 0.87):
                tube(mesh, [project(Vector((x, h)), 0.105) for h in (z, z + 0.043)], 0.069, 8, FENCE)


def fence(mesh, settings, fine):
    """Stepped masonry piers with raked steel pickets around the street-side boundary."""
    for a, b in zip(settings["stations_en_z_m"], settings["stations_en_z_m"][1:]):
        a, b = Vector(a), Vector(b)
        d = (b.xy - a.xy).length
        u = (b.xy - a.xy).normalized()
        v = Vector((-u.y, u.x))

        def plank(x0, x1, half_depth, lo, hi, mat):
            sections = []
            for x in (x0, x1):
                p = a.lerp(b, x / d)
                sections.append([(*tuple(p.xy + v * y), p.z + z)
                                 for y, z in ((-half_depth, lo), (half_depth, lo),
                                              (half_depth, hi), (-half_depth, hi))])
            mesh.extrude(*sections, mat)

        # The explicit gate gap remains free of plinth and bars.
        if d > settings["max_bay_m"]:
            continue
        plank(0.16, d - 0.16, 0.13, -0.26, 0.20, BASE)
        for z in (0.34, 0.98):
            plank(0.14, d - 0.14, 0.019, z, z + 0.042, FENCE)
        pickets = math.ceil((d - 0.32) / (0.17 if fine else 0.46))
        for k in range(1, pickets):
            x = 0.16 + (d - 0.32) * k / pickets
            if fine:
                plank(x - 0.012, x + 0.012, 0.013, 0.35, 1.08, FENCE)
            else:
                # The narrow silhouette survives beyond the switch. No edge faces.
                ends = [a.lerp(b, (x + dx) / d) for dx in (-0.014, 0.014)]
                for y, ring in ((-0.006, ends), (0.006, ends[::-1])):
                    mesh.face([(*tuple(p.xy + y * v), p.z + z)
                               for p, z in ((ring[0], 0.35), (ring[1], 0.35),
                                            (ring[1], 1.08), (ring[0], 1.08))], FENCE)

    for e, n, z in settings["stations_en_z_m"]:
        for width, bottom, top, mat in ((0.41, -0.32, 1.16, BASE), (0.47, 1.16, 1.24, FLASHING)):
            half = width / 2
            mesh.prism([(e-half, n-half), (e+half, n-half), (e+half, n+half), (e-half, n+half)],
                       z + bottom, z + top, mat)


def bell_tower(mesh, settings, fine):
    anchor = Vector(settings["base_en"])
    v = Vector(settings["outward_en"]).normalized()
    u = Vector((v.y, -v.x))
    gap = settings["gap_m"]
    top = settings["height_m"]

    def point(x, y, z):
        p = anchor + x * u + y * v
        return p.x, p.y, z

    # Deep opposing piers with a recessed bell bay and tapered upper ribs.
    side = [(-1.72, -1.5), (1.55, -1.5), (1.55, 21.3), (0.25, 21.3),
            (0.25, 23.45), (1.55, 23.45), (1.55, 26.05), (-1.72, 26.05)]
    outer = gap / 2 + 0.46
    for sign in (-1, 1):
        x0, x1 = sorted((sign * outer, sign * gap / 2))
        a = [point(x0, y, z) for y, z in side]
        b = [point(x1, y, z) for y, z in side]
        mesh.face(a[::-1], REVEAL if sign == 1 else WALL)
        mesh.face(b, REVEAL if sign == -1 else WALL)
        for i in range(len(side)):
            j = (i + 1) % len(side)
            mesh.face([a[i], a[j], b[j], b[i]], REVEAL if 2 <= i <= 4 else WALL)
    base = settings["rib_depth_en_m"]
    mid = settings["rib_mid_depth_en_m"]
    tip = settings["rib_top_depth_en_m"]
    lower_z, mid_z = 26.03, 28.1
    tip_inner, tip_outer = 0.44, 0.71
    blade = [(outer, lower_z, base), (gap / 2, lower_z, base), (0.69, mid_z, mid),
             (tip_inner, top, tip), (tip_outer, top, tip), (1.05, mid_z, mid)]
    for sign in (-1, 1):
        profile = blade[::sign]
        mesh.extrude([point(sign * x, rear, z) for x, z, (rear, _) in profile],
                     [point(sign * x, front, z) for x, z, (_, front) in profile], WALL)
        if fine:
            coping = [point(x, y, z + 0.025) for x, y, z in
                      ((sign * tip_inner, tip[0], top), (sign * tip_outer, tip[0], top),
                       (sign * tip_outer, tip[1], top), (sign * tip_inner, tip[1], top))]
            mesh.face(coping, METAL, normal=(0, 0, 1))

    def beam(x0, x1, y0, y1, lo, hi, mat):
        ring = [point(x, y, 0)[:2] for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))]
        mesh.prism(ring, lo, hi, mat)

    for z in ((4.4, 10.1, 16.0, 21.1, 23.65) if fine else (16.0, 21.1, 23.65)):
        beam(-gap / 2, gap / 2, -0.85, settings["tie_front_m"], z - 0.24, z, REVEAL)
    for sign in (-1, 1):
        x0, x1 = sorted((sign * outer, sign * gap / 2))
        beam(x0 - 0.10, x1 + 0.10, -1.76, 1.65, -1.5, 0.82, BASE)
        beam(x0 - 0.065, x1 + 0.065, -1.75, 1.62, 25.9, 26.04, FLASHING)
        if fine:
            # Thin flashing above the joint between stack and sloping concrete rib.
            beam(x0 - 0.035, x1 + 0.035, 1.54, 1.60, 25.82, 25.96, REVEAL)
    beam(-gap / 2, gap / 2, 0.13, 0.39, 25.82, 26.06, BASE)
    beam(-0.103, 0.103, 0.42, 0.63, 26.06, top - 0.31, FENCE)
    beam(-0.45, 0.45, 0.44, 0.61, top - 1.34, top - 1.145, FENCE)

    # The simple metal bell profile is visible through the bay at close range.
    if fine:
        beam(-gap / 2, gap / 2, -0.65, -0.27, 22.68, 22.93, FENCE)
        beam(-0.083, 0.083, -0.55, -0.38, 22.24, 22.70, FENCE)
        levels = ((21.45, 0.42), (21.56, 0.43), (21.79, 0.32),
                  (22.16, 0.23), (22.28, 0.14))
        rings = [[point(r * math.cos(k * math.tau / 12), -0.46 + r * math.sin(k * math.tau / 12), z)
                  for k in range(12)] for z, r in levels]
        mesh.face(rings[0][::-1], METAL)
        mesh.face(rings[-1], METAL)
        for lo, hi in zip(rings, rings[1:]):
            for k in range(12):
                j = (k + 1) % 12
                mesh.face([lo[k], lo[j], hi[j], hi[k]], METAL)


def lantern_roof(mesh, roofs, settings):
    # LoD2 gives six sectors with shared corners and intermediate survey
    # vertices along some eaves. Order the corners once, then fold a continuous rim.
    centre = Vector(roofs[0][0])
    corners = {tuple(p) for sector in roofs for p in sector[1:-1]
               if (Vector(p[:2]) - centre.xy).length > settings["corner_min_radius_m"]}
    if len(corners) != 6:
        raise ValueError(f"Expected six lantern corners, found {len(corners)}")
    corners = sorted(map(Vector, corners), key=lambda p: math.atan2(p.y - centre.y, p.x - centre.x))
    crest = Vector((*centre.xy, settings["crest_m"]))
    rim = []
    for a, b in zip(corners, corners[1:] + corners[:1]):
        outward = (a.xy - centre.xy).normalized() * settings["overhang_m"]
        rim.append(Vector((a.x + outward.x, a.y + outward.y, settings["tip_m"])))
        middle = (a + b) / 2
        rim.append(Vector((middle.x, middle.y, settings["valley_m"])))
    metal_depth = Vector((0, 0, 0.06))
    for a, b in zip(rim, rim[1:] + rim[:1]):
        mesh.face([crest, a, b], PATINA)
        mesh.face([crest - metal_depth, b - metal_depth, a - metal_depth], PATINA)
        mesh.face([a, a - metal_depth, b - metal_depth, b], PATINA)
    return centre.xy


def crown(mesh, centre, settings, fine):
    # Open crown above the folded eaves, with small alternating finials.
    x, y = centre
    crest = settings["crest_m"]
    rail = crest + settings["crown_clearance_m"]
    sides = 12 if fine else 6
    ring = [Vector((x + 0.64 * math.cos(k * math.tau / sides), y + 0.64 * math.sin(k * math.tau / sides)))
            for k in range(sides)]
    inner = [Vector((x, y)).lerp(p, 0.86) for p in ring]
    for a, b, d, c in zip(ring, ring[1:] + ring[:1], inner[1:] + inner[:1], inner):
        mesh.prism([a, b, d, c], rail, rail + 0.10, CROWN)
        if fine:
            mesh.prism([a, b, d, c], rail + 0.33, rail + 0.40, CROWN)
    for k in range(0, sides, 2 if fine else 1):
        a, b = ring[k]
        radial = (ring[k] - Vector((x, y))).normalized()
        tangent = Vector((-radial.y, radial.x)) * 0.045
        foot = Vector((x, y)) + radial * 0.065
        mesh.extrude([(*(foot - tangent), crest - 0.01), (*(ring[k] - tangent), rail + 0.02),
                      (*(ring[k] + tangent), rail + 0.02), (*(foot + tangent), crest - 0.01)],
                     [(*(foot - tangent), crest + 0.06), (*(ring[k] - tangent), rail + 0.10),
                      (*(ring[k] + tangent), rail + 0.10), (*(foot + tangent), crest + 0.06)], CROWN)
        mesh.prism([(a - 0.045, b - 0.045), (a + 0.045, b - 0.045),
                    (a + 0.045, b + 0.045), (a - 0.045, b + 0.045)], rail + 0.04, rail + 0.62, CROWN)
    mesh.prism([(x - 0.07, y - 0.06), (x + 0.07, y - 0.06),
                (x + 0.07, y + 0.06), (x - 0.07, y + 0.06)], crest - 0.04, rail + 1.02, CROWN)


def align_roof_edge(ring, adjustment):
    vertex = adjustment["survey_vertex"]
    return [(*p[:2], adjustment["height_m"]) if p == vertex else p for p in ring]


def build(data, dims, fine, blockout=False):
    mesh = SurfaceMesh()
    detail = dims["authored_overrides"]
    edge = detail["roof_edge_adjustment"]
    depth = dims["min_plinth_depth_m"]
    facade_detail = {**detail["facade"], "entrance": detail["entrance"]}
    for i, wall in enumerate(data["walls"]):
        wall_id = str(i)
        centre = detail["window_centres_m"].get(wall_id)
        lantern = i in (5, 6, 7, 13, 15, 16)
        openings = []
        if not blockout and centre is not None:
            # Three stepped lancets, modelled as real reveals on both road-facing walls.
            windows = detail["lancets"]
            width = windows["width_m"]
            openings.extend((centre + j * 0.75 - width / 2, centre + j * 0.75 + width / 2,
                             windows["sill_m"], windows["head_m"] - windows["head_step_m"] * j)
                            for j in (-1, 0, 1))
        if not blockout and lantern:
            openings.append((0.56, 2.35, 20.89, 22.95))
        if fine and not blockout:
            openings.extend(detail["annex_windows_m"].get(wall_id, ()))
        facade(mesh, wall if blockout else align_roof_edge(wall, edge), openings,
               depth if any(p[2] == 0 for p in wall) else 0, fine, lantern=lantern,
               wall_id=i, facade_detail=None if blockout else facade_detail,
               rake=not blockout and wall_id in detail["facade"]["rake_walls"],
               door=None if blockout else detail["doors_m"].get(wall_id))
    for i, roof in enumerate(data["roofs"]):
        if i >= 23 and not blockout:
            continue
        pts = roof[:-1] if blockout else align_roof_edge(roof[:-1], edge)
        normal = sum((Vector(p).cross(Vector(q)) for p, q in zip(pts, pts[1:] + pts[:1])), Vector())
        if normal.z < 0:
            normal.negate()
        u = Vector((0, 0, 1)).cross(normal)
        mesh.face(pts, METAL if i >= 23 else ROOF, normal=normal,
                  u=u if u.length > 0.01 else (1, 0, 0))
    if not blockout:
        bell_tower(mesh, detail["bell_tower"], fine)
        fence(mesh, detail["fence"], fine)
        centre = lantern_roof(mesh, data["roofs"][23:], detail["lantern_eaves"])
        crown(mesh, centre, detail["lantern_eaves"], fine)
        x, y = detail["chimney_en"]
        square = [(x - 0.46, y - 0.46), (x + 0.46, y - 0.46), (x + 0.46, y + 0.46), (x - 0.46, y + 0.46)]
        height = detail["chimney_height_m"]
        mesh.prism(square, 6.2, height, BRICK)
        cap = [(x + (a - x) * 1.16, y + (b - y) * 1.16) for a, b in square]
        mesh.prism(cap, height - 0.17, height + 0.06, METAL)
    return list(mesh.primitives(Vector((*dims["axis"]["origin_en"], 0))))


def preview_object(name, primitives):
    vertices, faces, mat_slots, uvs = [], [], [], []
    mesh = bpy.data.meshes.new(name)
    for p in primitives:
        mat = bpy.data.materials.get(p["mat"])
        if mat is None:
            spec = M[p["mat"]]
            mat = bpy.data.materials.new(p["mat"])
            mat.diffuse_color = (*spec["color"], 1)
            mat.use_nodes = True
            bsdf = mat.node_tree.nodes.get("Principled BSDF")
            bsdf.inputs["Base Color"].default_value = mat.diffuse_color
            bsdf.inputs["Roughness"].default_value = spec["rough"]
            bsdf.inputs["Metallic"].default_value = spec.get("metal", 0)
            apply_preview_maps(mat, spec, bsdf, spec.get("set_tile_m"))
        mat_slots.extend([len(mesh.materials)] * len(p["T"]))
        mesh.materials.append(mat)
        faces.extend(p["T"] + len(vertices))
        vertices.extend(p["V"])
        uvs.extend(p["UV"])
    mesh.from_pydata(vertices, [], faces)
    uv_layer = mesh.uv_layers.new()
    for poly, mat in zip(mesh.polygons, mat_slots):
        poly.material_index = mat
        for loop_index in poly.loop_indices:
            uv_layer.data[loop_index].uv = uvs[mesh.loops[loop_index].vertex_index]
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return obj


def apply_preview_maps(material, spec, bsdf, tile_m=None):
    """Preview shared world bakes with the same metre UVs used by the importer."""
    name = spec.get("texture_set")
    if not name:
        return
    directory = REPO / "art-source/world/materials" / name / "High"
    base = directory / f"T_{name}_BaseColor.png"
    normal = directory / f"T_{name}_Normal.png"
    mask = directory / f"T_{name}_MaskMap.png"
    if not all(p.is_file() for p in (base, normal, mask)):
        return
    nodes, links = material.node_tree.nodes, material.node_tree.links
    uv = nodes.new("ShaderNodeTexCoord")
    scale = nodes.new("ShaderNodeVectorMath")
    if tile_m:
        scale.operation = "MULTIPLY"
        scale.inputs[1].default_value = (1 / tile_m[0], 1 / tile_m[1], 1)
    else:
        scale.operation = "SCALE"
        scale.inputs["Scale"].default_value = 0.5 if spec.get("set_tile") else 0.25
    links.new(uv.outputs["UV"], scale.inputs[0])

    def texture(path, colorspace):
        tex = nodes.new("ShaderNodeTexImage")
        tex.image = bpy.data.images.load(str(path), check_existing=True)
        tex.image.colorspace_settings.name = colorspace
        links.new(scale.outputs["Vector"], tex.inputs["Vector"])
        return tex

    tint = nodes.new("ShaderNodeMixRGB")
    tint.blend_type = "MULTIPLY"
    tint.inputs[0].default_value = 1.0
    tint.inputs[2].default_value = tuple(c * 2.0 for c in spec["color"]) + (1.0,)
    links.new(texture(base, "sRGB").outputs["Color"], tint.inputs[1])
    links.new(tint.outputs[0], bsdf.inputs["Base Color"])
    normals = nodes.new("ShaderNodeNormalMap")
    links.new(texture(normal, "Non-Color").outputs["Color"], normals.inputs["Color"])
    links.new(normals.outputs["Normal"], bsdf.inputs["Normal"])
    rough = nodes.new("ShaderNodeMath")
    rough.operation = "SUBTRACT"
    rough.inputs[0].default_value = 1.0
    smoothness = nodes.new("ShaderNodeMath")
    smoothness.operation = "MULTIPLY"
    smoothness.inputs[1].default_value = spec.get("set_smooth", 1.0)
    links.new(texture(mask, "Non-Color").outputs["Alpha"], smoothness.inputs[0])
    links.new(smoothness.outputs[0], rough.inputs[1])
    links.new(rough.outputs[0], bsdf.inputs["Roughness"])


def qa(out, lods, baseline, anchor):
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    before = preview_object("LoD2 measurement blockout", baseline)
    near = preview_object(PROTOTYPE, lods[0])
    far = preview_object(PROTOTYPE + ".lod1", lods[1])
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.eevee.taa_render_samples = 32
    scene.render.resolution_x = 960
    scene.render.resolution_y = 540
    scene.render.resolution_percentage = 100
    scene.view_settings.view_transform = "AgX"
    bpy.ops.mesh.primitive_plane_add(size=2000)
    ground = bpy.context.object
    ground.location.z = -0.08
    grass = bpy.data.materials.new("Neutral reference ground")
    grass.diffuse_color = (0.105, 0.121, 0.069, 1)
    ground.data.materials.append(grass)
    bpy.ops.object.camera_add()
    cam = bpy.context.object
    scene.camera = cam
    authored = next(row for row in json.loads(CAMERAS.read_text(encoding="utf-8"))["cameras"]
                    if row["id"] == "radule_church")
    eye = Vector((authored["pos_en"][0] - anchor[0], authored["pos_en"][1] - anchor[1], authored["eye_m"]))
    heading, pitch = (math.radians(authored[key]) for key in ("heading_deg", "pitch_deg"))
    look = Vector((math.sin(heading), math.cos(heading), math.tan(pitch)))
    cameras = (
        ("s8-ne-59m", (33, 49, 2.6), (0, 0, 15.5), 0, None),
        ("s8-nw-120m", (-114, 38, 2.6), (0, 0, 15.5), 1, None),
        ("dziedziniec", (18, -50, 2.6), (6, -6, 12.0), 0, None),
        ("portal", (8, -19, 2.5), (10, -3, 2.0), 0, None),
        (authored["id"], eye, eye + look, 0, authored["fov_deg"]),
    )
    bpy.ops.object.light_add(type="SUN")
    sun = bpy.context.object
    sun.rotation_euler = (0.52, -0.60, -0.42)
    bpy.ops.object.light_add(type="AREA", location=(0, 20, 65))
    sky_fill = bpy.context.object
    sky_fill.data.shape = "DISK"
    sky_fill.data.size = 95
    out.mkdir(parents=True, exist_ok=True)
    for stage, models in (("hero", (near, far)), ("blockout", (before, before))):
        for weather, energy, fill, angle, world in (
                ("clear", 2.45, 160000, 0.035, (0.26, 0.40, 0.56)),
                ("overcast", 0.38, 510000, 0.85, (0.47, 0.51, 0.56))):
            sun.data.energy = energy
            sun.data.angle = angle
            sky_fill.data.energy = fill
            scene.world.use_nodes = True
            scene.world.node_tree.nodes["Background"].inputs[0].default_value = (*world, 1)
            for label, pos, target, lod, fov in cameras:
                for model in (before, near, far):
                    model.hide_render = model != models[lod]
                cam.data.sensor_fit = "VERTICAL" if fov else "AUTO"
                if fov:
                    cam.data.angle_y = math.radians(fov)
                else:
                    cam.data.lens = 26
                cam.location = pos
                cam.rotation_euler = (Vector(target) - cam.location).to_track_quat("-Z", "Y").to_euler()
                scene.render.filepath = str(out / f"{stage}-{weather}-{label}.png")
                bpy.ops.render.render(write_still=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--qa", type=Path)
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    data = json.loads((SOURCE / "lod2-bdot.json").read_text(encoding="utf-8"))
    dims = json.loads((SOURCE / "dims.json").read_text(encoding="utf-8"))
    lods = [build(data, dims, fine) for fine in (True, False)]
    export_landmark(SOURCE, ASSET, dims, lods, LIMITS, {
        "footprint_local_en": data["footprint_local_en"],
        "axes": "glTF (-E,U,N) relative to dims.axis.origin_en and ground",
    })
    if args.qa:
        qa(args.qa.resolve(), lods, build(data, dims, False, blockout=True), dims["axis"]["origin_en"])


if __name__ == "__main__":
    main()
