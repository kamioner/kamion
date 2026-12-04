"""Generate road + terrain meshes for a region tile and export engine-ready chunks.

Usage (repo root, after build_region.py):
    uv run --project tools/worldgen tools/worldgen/roads/build_world.py --region bialystok-industrial-c
    [--context]   re-extract generated/osm_context.json from the OSM cache first
    [--no-route-graph]   skip the GPS routing-graph rebuild (KRTG, ADR 0150 / M27) after the road export

Inputs : Data/Regions/<id>/{region.yaml, roads.graph.json, terrain.json, overrides.yaml,
         generated/osm_context.json}, Data/raw/derived/<id>/heightmap_2049.r16
Outputs: Data/raw/derived/<id>/world/chunk_<ci>_<cj>.glb  (big, not in git, regenerable)
         Data/raw/derived/<id>/world/preview_buildings.json (render context only)
         Data/Regions/<id>/generated/world_manifest.json   (chunks, bounds, materials, sha256)
         Data/Regions/<id>/generated/roads_qa.json         (widths, grades, junctions, low_confidence)
         Data/Regions/<id>/generated/control_cameras.json  (visual QA camera set)
Deterministic: same inputs -> byte-identical GLBs and JSON (tests/gis/test_world_*.py).
"""

from __future__ import annotations

import argparse
import hashlib
import json
import math
import os
import sys
import time
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from roads import decals as DC           # noqa: E402
from roads import markings as MK          # noqa: E402
from roads import meshing as M            # noqa: E402
from roads.network import lane_w_of       # noqa: E402
from roads import pipeline                # noqa: E402
from roads import standards as S          # noqa: E402
from roads import tunnels as TN           # noqa: E402
from sources import sha256_text_lf         # noqa: E402
from terrain_mesh import chunks as CH     # noqa: E402
from terrain_mesh import conform as CF    # noqa: E402
from terrain_mesh import edge_lighting as EL  # noqa: E402
from terrain_mesh import seams as TS       # noqa: E402
from terrain_mesh.gltf import GLB, GLTF_AXES, smooth_normals  # noqa: E402
from streetscape import export as PR      # noqa: E402

# plot_ground (ADR 0114): lawn / driveway of the house plots - ground like `paved`, but shown with the chunk's LOD0 / LOD1
# only (like `furniture`) and never a shadow caster
# plots (ADR 0124): the kit geometry of the house plots (fences, gates, garden plants; one material) - LOD0 / LOD1 like
# `furniture`, a shadow caster, with a shorter range in the mirror cameras (Game.World.PlotViewCull)
LAYERS = ("road", "bridge", "markings", "paved", "plot_ground", "buildings", "buildings_low", "furniture", "plots", "plots_low", "wires",
          "water", "banks", "banks_low", "rail_lod0", "rail_lod1", "rail_lod2", "rail_crossing", "collision")
# rail_* (ADR 0217): railway track bed per LoD + level-crossing panels, only in regions with the opt-in rail stage
# water (ADR 0210): only regions with the opt-in water stage have it; elsewhere the layer is empty and nothing changes
# banks / banks_low (ADR 0213): reed belt ribbons of the water stage (High / Low-Medium variant, node `banks`), same rule
# plots_low (ADR 0132): the plot kit of the Low / Medium chunk variant (streetscape.plots.Kit.low) - written there under
# the node name `plots`; the High GLB carries `plots` only
NODES = (("road", "road"), ("bridge", "bridge"), ("markings", "markings"), ("paved", "paved"), ("plot_ground", "plot_ground"),
         ("buildings", "buildings"), ("buildings_low", "buildings_lod1"), ("furniture", "furniture"), ("plots", "plots"),
         ("wires", "wires"), ("water", "water"), ("banks", "banks"), ("rail_lod0", "rail_lod0"),
         ("rail_lod1", "rail_lod1"), ("rail_lod2", "rail_lod2"), ("rail_crossing", "rail_crossing"),
         ("collision", "road_collision"))
# ADR 0217: the Low / Medium GLB variant carries no detailed buildings and no LoD0 track (sleepers)
LOW_EXCLUDE = ("buildings", "rail_lod0")


def DEFAULT_OUT(region_id):
    return REPO / "Data" / "raw" / "derived" / region_id / "world"


# ADR 0166: art-source/world/{props,signs,textures} (street_props.glb, props_meta.json, sign faces, furniture/plot
# textures) is ONE shared library in git, built from the sign codes / boards of the reference region. Any other region
# writes its own library next to its world output (Data/raw/derived/<id>/props|signs|textures, not in git) so a
# build_world of a new region never rewrites the shared assets of region C.
SHARED_LIBRARY_REGION = "bialystok-industrial-c"


def props_library_dir(region_id: str, out_root: Path):
    """None = the shared art-source library (reference region, default output only); else a per-region directory."""
    if region_id == SHARED_LIBRARY_REGION and out_root == DEFAULT_OUT(region_id):
        return None
    return out_root.parent / "props"


def props_meta_path(region_id: str, out_root: Path | None = None) -> Path:
    d = props_library_dir(region_id, out_root or DEFAULT_OUT(region_id))
    return (d or REPO / "art-source/world/props") / "props_meta.json"


REPO = pipeline.REPO
GENERATOR_VERSION = "world-c/1"

# PBR placeholders (linear albedo, roughness). WORKING_VALUE: to be replaced by the calibrated albedo
# table of docs/06 §3; values chosen in the range of measured asphalt (0.05-0.12), concrete (0.3-0.4),
# grass (0.1-0.2). `surface` = physics surface type for the vehicle model (docs/04).
MATERIALS = {
    # Ground materials with a generated PBR set (art-source/world/materials/materials_spec.json, ADR 0022):
    # `color` = the set's calibrated mean linear albedo, so the engine tint is 1; `texture_set` names the set.
    # aged AC 0.08 (was 0.13): new AC ~0.05 -> aged/soiled up to ~0.15 (arXiv:2409.12242 p. 7, broadband); 0.08 for the
    # paint/asphalt contrast >= 1.8 at the paint cap (review r6 W-H6, ADR 0049 addendum r7). WORKING_VALUE.
    "road_asphalt": {"color": [0.081, 0.08, 0.079], "rough": 0.9, "surface": "asphalt", "texture_set": "asphalt_worn"},
    "road_asphalt_new": {"color": [0.075, 0.075, 0.073], "rough": 0.85, "surface": "asphalt",
                         "texture_set": "asphalt_sma_fresh"},
    "road_concrete": {"color": [0.30, 0.297, 0.288], "rough": 0.85, "surface": "concrete",
                      "texture_set": "concrete_cast_5m_joints", "uv1": "along_m"},
    "road_paving": {"color": [0.26, 0.255, 0.245], "rough": 0.85, "surface": "paving_stones",
                    "texture_set": "paving_20x10_grey"},
    # ADR 0323 (critic wave 6 pkt 2.1): stone carriageways get generated sets from CC0 scans. Without a set they fell
    # back to the legacy procedural "Sett" texture at a 1.6 m tile: beige-pink cells of 0.3-0.6 m on every sett street
    # of Tykocin. road_sett = OSM surface=sett (split-granite setts, 95 mm pitch); road_cobble = cobblestone /
    # unhewn_cobblestone (BDOT10k "bruk": worn field stones in sand). Colours = the sets' calibrated means (tint 1).
    "road_sett": {"color": [0.203, 0.200, 0.193], "rough": 0.9, "surface": "sett", "texture_set": "sett_granite"},
    "road_cobble": {"color": [0.228, 0.218, 0.204], "rough": 0.9, "surface": "sett", "texture_set": "cobble_fieldstone"},
    "road_gravel": {"color": [0.20, 0.19, 0.17], "rough": 0.95, "surface": "gravel", "texture_set": "gravel_compacted"},
    "curb_concrete": {"color": [0.28, 0.278, 0.27], "rough": 0.85, "surface": "concrete_kerb",
                      "texture_set": "kerb_concrete_1m"},
    "sidewalk_paving": {"color": [0.26, 0.255, 0.245], "rough": 0.85, "surface": "paving_stones",
                        "texture_set": "paving_20x10_grey"},
    # ADR 0123: kerb of a bridge deck (curb_concrete triangles of the bridge layer, renamed in assemble()). Mapillary
    # 454716650857984: kerb / asphalt sRGB luminance 1.40 (overcast); 2948595898752384 (sun): 1.35. The plain kerb
    # (0.28) read 1.6. WORKING_VALUE, matched in the frames r4_deck_bz_eye / _eye2.
    "bridge_kerb": {"color": [0.19, 0.186, 0.176], "rough": 0.9, "surface": "concrete_kerb",
                    "texture_set": "kerb_concrete_1m"},
    "apron_sett": {"color": [0.27, 0.24, 0.21], "rough": 0.9, "surface": "sett", "texture_set": "sett_granite"},
    # ADR 0218 / owner D71 + D75: truck apron of the Knyszyn roundabout = light concrete block paving, clearly lighter
    # than the asphalt. Block pattern = the generated set paving_20x10_grey (ADR 0022; the engine tint is
    # color / set mean = 1.6, like bridge_kerb re-tints kerb_concrete_1m); albedo 0.42 WORKING_VALUE: new concrete
    # blocks in the range of concrete 0.3-0.4 and above (table header), set so that on the owner's drone photo 9 the
    # apron reads lighter than the sidewalk paving (0.26) and the aged kerb (0.28); the JPEG is tone-mapped, so the
    # photo ratio apron / ring asphalt (2.1-2.4 in linear luminance) is only a lower bound. Game: 0.42 / 0.081 = 5.2.
    # ground_grime (render knyszyn r2): the importer default for block sets (damp pools darkened by 0.42 over 16 % of
    # the area) read as grey blotches on the light apron of a NEW roundabout; pools almost off, joints kept. WORKING_VALUE
    "apron_paving_light": {"color": [0.42, 0.42, 0.415], "rough": 0.85, "surface": "paving_stones",
                           "texture_set": "paving_20x10_grey",
                           "ground_grime": {"damp_darkening": 0.05, "damp_threshold": 0.85, "joint_dirt": 0.35,
                                            "damp_gloss": 0.1}},
    # ADR 0218 5c: inside of the centre island of a compact roundabout - sand / fine gravel, clearly darker than the
    # light apron (owner photo 9: sandy bed with small plantings; lead review r2: island_gravel 0.41 read as light as
    # the apron). Albedo WORKING_VALUE (damp sand 0.2-0.3), generated set gravel_compacted, tint 0.27 / 0.20.
    "island_sand": {"color": [0.30, 0.265, 0.21], "rough": 0.95, "surface": "gravel", "texture_set": "gravel_compacted"},
    # viaducts: precast-concrete modulation map projected in world metres (the deck / pier meshes have no metric UV);
    # albedo from the CC0 Bieżeństwa photo (piers mid grey, soffit in its own shadow, REVIEW r3 W4). WORKING_VALUE
    # sky_occ (ADR 0060): the soffit and the deck underside face a road the deck itself shades
    # ADR0101 (r2): 0.42 was tuned under the old gamma upload (GPU ~0.15); under the linear _Tint (0086) the girder
    # faces read 1.10-1.38 x the asphalt of the same frame, the Bieżeństwa photo has lit pier / road 0.95-1.02, and
    # from above the cornices read near-white. 0.26/0.26/0.25 (WORKING_VALUE) targets that ratio (tint_ratio.py).
    # ADR 0123 (REVIEW s10-0117 P1-3, "kapa = jasny chodnik"): vertex_grime = [linear albedo of the road film, roughness
    # gain] applied where the mesh carries COLOR_0.r (cap tops, roads.meshing._emit_strip). Target: cap / asphalt sRGB
    # luminance 1.2-1.5 (Mapillary 454716650857984 overcast 1.48, 2948595898752384 sunny 1.43-1.56; it was 1.65 Low
    # clear / 1.96 High overcast). WORKING_VALUE, matched in the frames r4_deck_bz_eye / _eye2.
    "bridge_concrete": {"color": [0.26, 0.26, 0.25], "rough": 0.85, "surface": "concrete",
                        "texture_set": "concrete_precast", "uv": "planar", "sky_occ": [0.5, 0.0],
                        "vertex_grime": [0.165, 0.158, 0.145, 0.3]},   # t1: cap / asphalt 1.35 (Low clear), 1.46-1.50 (High overcast)
    # ADR 0146: red-brown coat of the deck caps of the Andersa viaduct (bridge_style `cap_mat`). The flat
    # bridge_fascia_red (0.30, 0.05, 0.04) read as fresh paint: sRGB R/G 1.9-2.05 and cap / asphalt luminance 1.44
    # (Low overcast) against R/G ~1.4 and ~1.2 on Mapillary 494288258686575 (cap in the shade of the screen; UNVERIFIED
    # in sun). Concrete modulation set + dark road film at the kerb (vertex_grime, CAP_COAT_GRIME). WORKING_VALUE.
    # ADR 0161 (REVIEW s16b P1, 494288: "the cap reads as a running track"): x 0.62, same hue. On the frame the cap
    # is no lighter than the asphalt (sRGB 46/35/33 vs 33/41/42, both in the shade of the screen, R/G 1.3); the render
    # had cap / asphalt 1.5 (Low overcast 103/85/81 vs 68/67/66). WORKING_VALUE; sunlit cap UNVERIFIED.
    "bridge_cap_red": {"color": [0.118, 0.025, 0.020], "rough": 0.85, "surface": "concrete",
                       "texture_set": "concrete_precast", "uv": "planar", "sky_occ": [0.5, 0.0],
                       "vertex_grime": [0.07, 0.062, 0.055, 0.3]},
    "bridge_soffit": {"color": [0.15, 0.15, 0.145], "rough": 0.9, "surface": "concrete",
                      "texture_set": "concrete_precast", "uv": "planar", "sky_occ": [0.6, 0.0]},
    # ADR 0117 (REVIEW s10-0110 P1-2, "bialy plotek"): weathered hot-dip zinc is a dull grey patina, not a mirror -
    # 0.55 / metal 0.9 reflected the clear sky and was the brightest object of the frame. Albedo 0.13 WORKING_VALUE (0.11 in b3 went near black in shade) (b1 with 0.25: beam sRGB ~185 at asphalt 60 in the High overcast frame of
    # r4_deck_bz_eye; the photo has the beam at 74-102 at asphalt 63 - matched in the frame). Derivation
    # from Mapillary 454716650857984 (overcast): beam / asphalt luminance 1.3-2.4, beam / cap 0.7-1.2 against the
    # generated asphalt 0.08 and cap 0.26, vertical faces seeing about half the sky. Set barrier_galv: UV0 metres
    # (u along the beam, v unrolled across the profile), 4.0 x 0.5 m tile.
    # ADR 0123 (REVIEW s10-0117 P1-2): 0.13 / metal 0 was a dark paint - right on the overcast deck, 2 x too dark in the
    # sun from below. Zinc as a metal: albedo (= specular colour) 0.50, set_metal scales the metal mask of the set
    # (bare zinc 1, road film / rust 0), roughness 0.56 from the set. WORKING_VALUE, matched in the same frames on an
    # overcast photo (454716650857984: beam / asphalt 1.4-1.5) and sunny ones (2948595898752384: sunlit beam 1.5 x
    # asphalt, shaded 0.6 x; 500263111404933 from below: beam / grass 3-4).
    # ADR 0323 (critic wave 6 pkt 2.4 / 2.8 "chromowo biale z lustrzanym odblaskiem"): at albedo 0.50 / metal 0.9 /
    # set roughness 0.56 the curved beam mirrored the sky probe in bright streaks (route_s1121 clear and overcast).
    # Weathered hot-dip zinc is a matt grey: the zinc carbonate patina scatters diffusely. Albedo 0.42, metal scale
    # 0.55, smoothness scale 0.6 (set roughness 0.56 -> ~0.74). WORKING_VALUE, judged in the same frames.
    "barrier_steel": {"color": [0.42, 0.425, 0.43], "rough": 0.74, "metal": 1.0, "surface": "steel",
                      "texture_set": "barrier_galv", "set_tile": True, "set_metal": 0.55, "set_smooth": 0.6,
                      "shadow_low": False,
                      # horizon occlusion of the environment term: a beam face reflects the road and the far bank, not
                      # the sky. Iterated on the generated .mat (artifacts/junctions-r6 t1 / t2 / b2, lum_set.sh):
                      # metal 0.9 + 0 -> beam / asphalt 1.43-1.48 sun, 1.51-1.64 overcast, 0.98 in shade (photo 0.58);
                      # 0.65 -> 1.28 / 1.07 / 0.70; metal 0.7 + 0.35 -> 1.65 / 1.57 / 0.88. 0.25 = between (WORKING_VALUE)
                      "sky_occ": [0.0, 0.25]},
    "verge_grass": {"color": [0.08, 0.105, 0.038], "rough": 0.95, "surface": "grass", "texture_set": "grass_verge"},
    # ADR 0324 (critic s24 wave 6 # 2.5: "the same pale concrete strip, reads as a footway"): ground shoulder of a
    # voivodeship / national road = compacted aggregate mixed with soil, browner and darker than the 0.20 / 0.19 /
    # 0.17 it had (that is the albedo of fresh crushed stone, close to the kerb concrete 0.24). WORKING_VALUE.
    "shoulder_gravel": {"color": [0.135, 0.120, 0.095], "rough": 0.95, "surface": "gravel", "texture_set": "gravel_compacted"},
    "terrain_grass": {"color": [0.08, 0.105, 0.038], "rough": 0.95, "surface": "grass", "texture_set": "grass_verge"},
    # road paint film, albedo 0.55 under a traffic film 0.38 -> effective ~0.28-0.41, mean 0.34 (EN 1436 white in service,
    # luminance factor classes B2 >= 0.30 / B3 >= 0.40; ADR 0049 addendum r7, WORKING_VALUE) over the asphalt_worn set:
    # Kamion/World PBR _DECAL_PAINT wears it through to that asphalt on the aggregate peaks in the wheel paths of
    # transverse marks (TEXCOORD_1, roads.markings._paint_uv1), adds a grey-brown traffic film by age and keeps the
    # distance pre-filter towards the real asphalt albedo (0.12 m line < 1 px). ADR 0049.
    "marking_white": {"color": [0.55, 0.55, 0.54], "rough": 0.65, "surface": "paint", "texture_set": "asphalt_worn",
                      "paint": {"wheel_wear": 0.85, "age_wear": 0.25, "dirt": 0.38, "line_w_m": 0.12},
                      "decal": True, "depth_offset_m": S.MARKING_LIFT},
    "collision_asphalt": {"color": [1, 0, 1], "rough": 1.0, "surface": "asphalt", "collision": True},
    "collision_curb": {"color": [1, 0, 1], "rough": 1.0, "surface": "concrete_kerb", "collision": True},
    "collision_paving": {"color": [1, 0, 1], "rough": 1.0, "surface": "paving_stones", "collision": True},
    "collision_grass": {"color": [1, 0, 1], "rough": 1.0, "surface": "grass", "collision": True},
}
from streetscape.materials import M as _SM   # noqa: E402
from streetscape import fab_details as FD
from streetscape import forest_hlod as FH     # noqa: E402
# ADR 0172: Putry's mixed asphalt and gravel below the deck provide diffuse fill.
# Reuse the precast texture and tint. Ground bounce is a WORKING_VALUE (ADR 0144).
MATERIALS["bridge_soffit_putry"] = {
    **MATERIALS["bridge_soffit"], "sky_occ": [0.0, 0.0], "ground_bounce": [0.30, 0.29, 0.27],
}
MATERIALS.update(_SM)
MATERIALS.update(FH.materials())
MATERIALS.update(FD.materials())
_GLB_MATS = None


# ADR 0210: water sheet (Kamion/World Water). Written to a GLB / the manifest only by regions with the water stage.
# Body colour = a humic lowland river seen from a bank (Supraśl / Biała at Fasty, orthophoto 2024-05-27: dark
# brown-olive water, sRGB ~30/34/28 in the open channel). Linear albedo of the deep body, shallow tint at the shore,
# Low: a dimmed sky gloss only; High: + two moving ripple octaves along the flow + sun glint. All WORKING_VALUE.
WATER_MATERIALS = {
    # ADR 0213: body lit like the ground (shader), re-tuned on the orthophoto median of the open water (dk65-02 bridge
    # 44/50/54, dk65-03 46/50/54 and 52/53/57 sRGB; water / meadow luminance ~0.3-0.4): the old 0.034 olive body gave
    # 31/33/32 (Low) and read black from the bank. Blue of the orthophoto water is partly haze -> body kept neutral-warm.
    "water": {"color": [0.120, 0.120, 0.115], "rough": 0.08, "metal": 0.0, "shader": "water",
              "shallow": [0.150, 0.145, 0.115], "reflect": 0.80, "reflect_low": 0.70, "flow_mps": 0.25,
              "flow_cycle_s": 6.0, "ripple_m": 2.4, "ripple_slope": 0.05, "smoothness": 0.93,
              "bank_tint": [0.050, 0.065, 0.035], "bank_horizon": 0.10},
    # ADR 0213: reed / tall-herb belt on the banks (streetscape.reeds): alpha-clip ribbons, foliage lit by COLOR_0
    "water_reeds": {"color": [1.0, 1.0, 1.0], "rough": 0.85, "texture": "water_reeds", "alpha_cutoff": 0.5,
                    "vertex_color": True, "shader": "Kamion/World PlotKit"},
}


WATER_OVERRIDE_KEYS = ("color", "shallow", "reflect", "reflect_low", "bank_tint", "bank_horizon", "smoothness")


def region_water_materials(region):
    """ADR 0321: WATER_MATERIALS with the per-region `water.material` block of region.yaml (only the keys of
    WATER_OVERRIDE_KEYS; the default body was tuned on the humic Supraśl / Biała, ADR 0213 - the Narew at Tykocin on
    the Commons photos reads blue-grey)."""
    ov = ((region or {}).get("water") or {}).get("material") or {}
    if not ov:
        return WATER_MATERIALS
    m = dict(WATER_MATERIALS["water"])
    m.update({k: v for k, v in ov.items() if k in WATER_OVERRIDE_KEYS})
    return {**WATER_MATERIALS, "water": m}


def glb_materials(region=None):
    global _GLB_MATS
    if region is not None and ((region.get("water") or {}).get("material")):
        from streetscape import rail as _RL
        from streetscape import verge_flora as _VF
        return {**MATERIALS, **PR.glb_materials(), **region_water_materials(region), **_RL.RAIL_MATERIALS,
                **_VF.MATERIALS}
    if _GLB_MATS is None:
        from streetscape import rail as _RL
        from streetscape import verge_flora as _VF      # ADR 0324
        _GLB_MATS = {**MATERIALS, **PR.glb_materials(), **WATER_MATERIALS, **_RL.RAIL_MATERIALS, **_VF.MATERIALS}
    return _GLB_MATS



RAIL_ZONE_EXCLUDE_MATS = {"shoulder_gravel", "verge_grass"}    # ADR 0272: not part of the road a level crossing spans
WELD = {"road_asphalt", "road_asphalt_new", "road_concrete", "road_paving", "road_sett", "road_cobble", "road_gravel", "collision_asphalt",
        "sidewalk_paving", "apron_sett", "apron_paving_light", "sidewalk_paving_red", "sidewalk_slabs"}      # + ADR 0237 footway types


def sha(b: bytes) -> str:
    return hashlib.sha256(b).hexdigest()


def write_json(path: Path, obj) -> str:
    text = json.dumps(obj, ensure_ascii=False, indent=1, sort_keys=True, allow_nan=False) + "\n"
    path.parent.mkdir(parents=True, exist_ok=True)
    if not path.exists() or path.read_text(encoding="utf-8") != text:
        path.write_text(text, encoding="utf-8", newline="\n")
    return sha(text.encode("utf-8"))


def r(x, n=3):
    return float(round(float(x), n))


# --------------------------------------------------------------------------------------------
def chunk_of(e, n, half, size=CH.CHUNK_M):
    nch = int(2 * half // size)
    ci = np.clip(np.floor((e + half) / size).astype(int), 0, nch - 1)
    cj = np.clip(np.floor((half - n) / size).astype(int), 0, nch - 1)
    return ci, cj


def assemble(parts, layers, half, mixed_sidewalks=False):
    """Group triangles by (chunk, layer, material); weld smooth surfaces; per-vertex normals."""
    groups = {}
    for pi, p in enumerate(parts):
        if p.layer not in layers:
            continue
        N = smooth_normals(p.V, p.T)
        cen = p.V[p.T].mean(1)
        ci, cj = chunk_of(cen[:, 0], cen[:, 1], half)
        for key in sorted(set(zip(ci.tolist(), cj.tolist()))):
            sel = (ci == key[0]) & (cj == key[1])
            # ADR 0123: kerbs on a deck are exported as `bridge_kerb` (same kerb set, darker: road film, REVIEW
            # s10-0117 P1-3) - a rename at export only, so every QA / fidelity rule keyed on curb_concrete still
            # sees them; the bridge mesh had a curb_concrete primitive for exactly these triangles (no extra draw)
            # ADR 0237: the same for the surface type of a footway (streetscape.pavements sets `export_mat`)
            mat_out = ("bridge_kerb" if (p.layer == "bridge" and p.mat == "curb_concrete")
                       else getattr(p, "export_mat", None) or p.mat)
            g = groups.setdefault((key, p.layer, mat_out), [])
            g.append((pi, p.V, N, p.UV, p.T[sel], p.UV1, p.COL))
    out = {}
    for (key, layer, mat), items in sorted(groups.items()):
        V = np.concatenate([it[1][it[4]].reshape(-1, 3) for it in items])
        Nn = np.concatenate([it[2][it[4]].reshape(-1, 3) for it in items])
        UV = np.concatenate([it[3][it[4]].reshape(-1, 2) for it in items])
        has1 = any(it[5] is not None for it in items)
        hasc = any(it[6] is not None for it in items)
        UV1 = np.concatenate([(it[5] if it[5] is not None else np.tile([-1.0, 5.0], (len(it[1]), 1)))[it[4]].reshape(-1, 2)
                              for it in items]) if has1 else None
        COL = np.concatenate([(it[6] if it[6] is not None else np.zeros((len(it[1]), 4)))[it[4]].reshape(-1, 4)
                              for it in items]) if hasc else None
        if mat in WELD:
            qp = np.round(V * 1000).astype(np.int64)
            up, inv_p = np.unique(qp, axis=0, return_inverse=True)
            inv_p = inv_p.ravel()
            first_p = np.full(len(up), -1)
            first_p[inv_p[::-1]] = np.arange(len(inv_p))[::-1]
            Tp = inv_p.reshape(-1, 3)
            valid = (Tp[:, 0] != Tp[:, 1]) & (Tp[:, 1] != Tp[:, 2]) & (Tp[:, 0] != Tp[:, 2])
            Np = smooth_normals(V[first_p], Tp[valid])
            split_surface = mixed_sidewalks and mat == "sidewalk_paving" and hasc
            if has1 or split_surface:
                # Keep vertices split across UV1 jumps (e.g. arm edge -> junction plate >=20) while keeping smooth normals
                keys = [qp]
                if has1:
                    keys.append(np.round(UV1 * 1000).astype(np.int64))
                if split_surface:
                    keys.append(np.rint(COL * 255).astype(np.int64))
                q = np.column_stack(keys)
                u, inv = np.unique(q, axis=0, return_inverse=True)
                inv = inv.ravel()
                first = np.full(len(u), -1)
                first[inv[::-1]] = np.arange(len(inv))[::-1]
                Vw, UVw = V[first], UV[first]
                UV1w = UV1[first] if has1 else None
                COLw = COL[first] if hasc else None
                T = inv.reshape(-1, 3)
                if split_surface:
                    T = T[valid]
                else:
                    T = T[(T[:, 0] != T[:, 1]) & (T[:, 1] != T[:, 2]) & (T[:, 0] != T[:, 2])]
                Nw = Np[inv_p[first]]
            else:
                Vw, UVw, Nw = V[first_p], UV[first_p], Np
                UV1w = None
                COLw = COL[first_p] if hasc else None
                T = Tp[valid]
        else:
            ids = np.concatenate([np.full(it[4].size, it[0]) * 10_000_000 + it[4].ravel() for it in items])
            u, first, inv = np.unique(ids, return_index=True, return_inverse=True)
            Vw, Nw, UVw = V[first], Nn[first], UV[first]
            UV1w = UV1[first] if has1 else None
            COLw = COL[first] if hasc else None
            T = inv.ravel().reshape(-1, 3)
        out.setdefault(key, {}).setdefault(layer, []).append({"V": Vw, "N": Nw, "UV": UVw, "T": T, "mat": mat,
                                                              "UV1": UV1w, "COL": COLw})
    return out


VERGE_TERRAIN_MAX_LOD = 1     # strips ride on terrain LOD0 / LOD1 (to 300 m); beyond that a kerb back is under a pixel


def _is_verge(p):
    return p.layer == "road" and p.src.endswith(":vg")


WALLED_RING_NODES = 2        # clamp_under_decks reaches 1 node beyond a deck (size-3 max filter) + 1 for the edge cap
WALLED_EDGE_M = 2.0          # deck edge beyond the half carriageway (kerb + cap), WORKING_VALUE


def walled_ramp_mask(net, hf):
    """c-p1-s23 (REVIEW s20 gate3-phone P1-2): terrain nodes under and beside the walled stations of ramps
    (profile.mark_walled_ramps: fill between retaining walls, c.meta["walled"]), minus a ring around the true spans.
    Passed to CF.clamp_under_decks as ground: a fill has no soffit to clear."""
    from scipy import ndimage
    from shapely.geometry import Polygon
    from streetscape import paved as PV_
    walled, spans = [], []
    for c in net.chains:
        wl = c.meta.get("walled")
        if wl is None or c.bridge is None:
            continue
        wl = np.asarray(wl, bool)
        s = c.line.s
        if len(wl) != len(s):
            continue
        _, nrm = c.line.frame(s)
        hw = np.broadcast_to(np.asarray(c.hw, float), s.shape) + WALLED_EDGE_M
        L, R = c.line.p + nrm * hw[:, None], c.line.p - nrm * hw[:, None]
        span = np.asarray(c.bridge, bool) & ~wl
        for sel, out in ((wl, walled), (span, spans)):
            idx = np.where(sel)[0]
            for r in (np.split(idx, np.where(np.diff(idx) > 1)[0] + 1) if len(idx) else []):
                if len(r) < 2:
                    continue
                poly = Polygon(np.vstack([L[r], R[r][::-1]]))
                if poly.is_valid and poly.area > 0:
                    out.append(poly)
    m = np.zeros(hf.z.shape, bool)
    if not walled:
        return m
    m = ndimage.binary_dilation(PV_.rasterize_polys(walled, hf), iterations=WALLED_RING_NODES)
    if spans:
        m &= ~ndimage.binary_dilation(PV_.rasterize_polys(spans, hf), iterations=WALLED_RING_NODES + 1)
    return m


WALLED_FILL_MARGIN_M = 0.3   # REVIEW s23 c-p1 P2: terrain kept down inside the wall outline + this margin


def walled_fill_mask(net, hf):
    """c-p2-s23: terrain nodes inside the outline of the walled ramps - between the two retaining-wall lines (deck
    edge = half carriageway + side profile of the station) + WALLED_FILL_MARGIN_M. CF.level_under_walled keeps the
    ground there at the level of the ground outside, so it cannot pierce the wall face."""
    from shapely.geometry import Polygon
    from streetscape import paved as PV_
    from roads.network import side_extent, side_params
    polys = []
    for c in net.chains:
        wl = c.meta.get("walled")
        if wl is None or not c.side:
            continue
        wl = np.asarray(wl, bool)
        s = c.line.s
        if len(wl) != len(s):
            continue
        _, nrm = c.line.frame(s)
        hw = np.broadcast_to(np.asarray(c.hw, float), s.shape)
        idx = np.where(wl)[0]
        for r in (np.split(idx, np.where(np.diff(idx) > 1)[0] + 1) if len(idx) else []):
            if len(r) < 2:
                continue
            ext = {sd: np.array([side_extent(*side_params(c, sd, float(s[i]))) for i in r]) for sd in ("L", "R")}
            L = c.line.p[r] + nrm[r] * (hw[r] + ext["L"] + WALLED_FILL_MARGIN_M)[:, None]
            R = c.line.p[r] - nrm[r] * (hw[r] + ext["R"] + WALLED_FILL_MARGIN_M)[:, None]
            poly = Polygon(np.vstack([L, R[::-1]]))
            if not poly.is_valid:
                poly = poly.buffer(0)
            if poly.area > 0:
                polys.append(poly)
    if not polys:
        return np.zeros(hf.z.shape, bool)
    return PV_.rasterize_polys(polys, hf)


def merge_verge_into_terrain(terrain, parts, half, col, e0, n0):
    """ADR 0110: the grass strips behind kerbs (roads.meshing._emit_verge, src "...:vg") become part of the terrain
    primitives of their chunk (LOD0: the 128 m sub-grid they lie in, and LOD1) instead of a `verge_grass` primitive
    of the road mesh: same grass as the ground around (terrain shader, ground masks sampled at the nearest node) and
    no extra draw call (23 road chunks had no verge_grass material before). Returns counts."""
    tris = 0
    add = {}
    for p in parts:
        if not _is_verge(p) or not len(p.T):
            continue
        Nn = smooth_normals(p.V, p.T)
        cen = p.V[p.T].mean(1)
        ci, cj = chunk_of(cen[:, 0], cen[:, 1], half)
        # LOD0 sub-grid (2 x 2 per chunk, order: rows from north, columns from west)
        si = np.clip(((cen[:, 0] + half) - ci * CH.CHUNK_M) // CH.SUB_M, 0, 1).astype(int)
        sj = np.clip(((half - cen[:, 1]) - cj * CH.CHUNK_M) // CH.SUB_M, 0, 1).astype(int)
        for key in sorted(set(zip(ci.tolist(), cj.tolist(), (sj * 2 + si).tolist()))):
            sel = (ci == key[0]) & (cj == key[1]) & (sj * 2 + si == key[2])
            T = p.T[sel]
            u, inv = np.unique(T.ravel(), return_inverse=True)
            add.setdefault(key, []).append((p.V[u], Nn[u], inv.reshape(-1, 3)))
            tris += len(T)
    nsub = (CH.CHUNK_M // CH.SUB_M) ** 2
    for (ci, cj, sub), items in sorted(add.items()):
        V = np.concatenate([it[0] for it in items])
        Nn = np.concatenate([it[1] for it in items])
        off = np.cumsum([0] + [len(it[0]) for it in items[:-1]])
        T = np.concatenate([it[2] + o for it, o in zip(items, off)])
        C = None
        if col is not None:
            i = np.clip(np.round(V[:, 0] - e0).astype(int), 0, col.shape[1] - 1)
            j = np.clip(np.round(n0 - V[:, 1]).astype(int), 0, col.shape[0] - 1)
            C = col[j, i]
        for li, prims in terrain[(ci, cj)].items():
            if li > VERGE_TERRAIN_MAX_LOD:
                continue
            pr = prims[sub] if len(prims) == nsub else prims[0]
            base = len(pr["V"])
            pr["V"] = np.vstack([pr["V"], V])
            pr["N"] = np.vstack([pr["N"], Nn])
            pr["UV"] = np.vstack([pr["UV"], V[:, :2]])
            pr["T"] = np.vstack([pr["T"], T + base])
            if pr.get("COL") is not None and C is not None:
                pr["COL"] = np.vstack([pr["COL"], C.reshape(len(V), -1)])
    return {"tris": int(tris), "chunks": len({k[:2] for k in add})}


# --------------------------------------------------------------------------------------------
def _route_via_stops(graph, g, coordinates, nearest):
    """Split directed edges at interior via points for routing only."""
    from shapely.geometry import LineString, Point

    routing = g.copy()
    lines = {}
    splits = {}
    stops = []
    for xy in coordinates:
        node = nearest(xy)
        p = Point(xy)
        n = g.nodes[node]
        node_distance = math.hypot(n["x"] - p.x, n["y"] - p.y)
        # Authored EPSG:2180 coordinates are rounded to centimetres in the route files.
        if node_distance <= 0.01:
            stops.append([node])
            continue
        if not lines:
            for edge in graph["edges"]:
                a, b = edge["from"], edge["to"]
                geometry = edge.get("geometry") or [(g.nodes[k]["x"], g.nodes[k]["y"]) for k in (a, b)]
                for u, v in ((a, b), (b, a)):
                    if g.has_edge(u, v) and g[u][v]["id"] == edge["id"]:
                        lines[u, v] = LineString(geometry if u == a else geometry[::-1])
        distances = {edge: line.distance(p) for edge, line in lines.items()}
        closest = min(distances.values(), default=node_distance)
        if closest >= node_distance:
            stops.append([node])
            continue
        candidates = []
        for edge, distance in distances.items():
            if distance != closest:
                continue
            fraction = lines[edge].project(p, normalized=True)
            if 0 < fraction < 1:
                marker = (*edge, fraction)
                splits.setdefault(edge, {})[fraction] = marker
                candidates.append(marker)
            else:
                candidates.append(edge[int(fraction)])
        stops.append(candidates)
    for (a, b), markers in splits.items():
        routing.remove_edge(a, b)
        points = [(0, a), *sorted(markers.items()), (1, b)]
        for (start, u), (end, v) in zip(points, points[1:]):
            routing.add_edge(u, v, length=(end - start) * g[a][b]["length"])
    return routing, stops


def control_route_path(region_id, stale=None):
    """Resolve the ordered control stops on the effective directed graph."""
    import networkx as nx
    import roadgraph
    graph = pipeline.effective_graph(region_id, stale=stale)       # ADR 0274: with the authored carriageway splits
    re_f = pipeline.REGIONS / region_id / "route_endpoints.json"   # ADR 0166: per-region authored route ends
    if re_f.exists():
        route = json.loads(re_f.read_text(encoding="utf-8"))
    else:
        cand = json.loads((REPO / "docs/reports/map/candidates.json").read_text(encoding="utf-8"))
        candidate = pipeline.load_region(region_id)["candidate"]
        route = next(c for c in cand["candidates"] if c["id"] == candidate)["route"]

    def nearest(xy):
        return min(graph["nodes"], key=lambda n: math.hypot(n["x"] - xy[0], n["y"] - xy[1]))["id"]
    g = roadgraph.to_digraph(graph)
    # ADR 0204: optional via points (authored) - the truck route follows the numbered road, not the shortest street
    routing, via = _route_via_stops(graph, g, route.get("via_epsg2180", []), nearest)
    start, end = nearest(route["start_epsg2180"]), nearest(route["end_epsg2180"])
    paths = {start: (0, [start])}
    labels = ["start", *(f"via[{i + 1}]" for i in range(len(via))), "end"]
    for i, candidates in enumerate([*via, [end]]):
        reachable = {}
        for a, (cost, prefix) in paths.items():
            for b in candidates:
                try:
                    length, leg = nx.single_source_dijkstra(routing, a, target=b, weight="length")
                except nx.NetworkXNoPath:
                    continue
                if b not in reachable or cost + length < reachable[b][0]:
                    reachable[b] = cost + length, prefix + leg[1:]
        if not reachable:
            raise ValueError(f"{region_id}: brak ścieżki {labels[i]} {list(paths)} -> {labels[i + 1]} {candidates}")
        paths = reachable
    path = [node for node in paths[end][1] if node in g]
    if len(path) < 2:
        raise ValueError(f"{region_id}: wszystkie punkty trasy wskazują węzeł {path[0]}")
    return graph, g, path


def route_polyline(region_id, w):
    """Start route as local polyline with per-vertex edge id (cameras, QA)."""
    graph, g, path = control_route_path(region_id)
    edges = {e["id"]: e for e in graph["edges"]}
    pts, eids, nodes_s = [], [], {}
    ox, oy = w.origin
    for a, b in zip(path, path[1:]):
        e = edges[g[a][b]["id"]]
        geo = e["geometry"] if e["from"] == a else e["geometry"][::-1]
        if pts:
            geo = geo[1:]
        for x, y in geo:
            pts.append((x - ox, y - oy))
            eids.append(e["id"])
    P = np.array(pts)
    s = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(P, axis=0).T))])
    acc = 0.0
    for a, b in zip(path, path[1:]):
        nodes_s[a] = acc
        acc += g[a][b]["length"]
    nodes_s[path[-1]] = acc
    return P, s, eids, nodes_s, path


def chain_of_edge(net, eid):
    for c in net.chains:
        if any(x == eid for x, _ in c.edges):
            return c
    return None


def surface_at(w, xy):
    """(chain, s, lat, z) of the closest chain to a local point."""
    best = None
    for c in w.net.chains:
        lo, hi = c.line.p.min(0) - 20, c.line.p.max(0) + 20
        if not (lo[0] <= xy[0] <= hi[0] and lo[1] <= xy[1] <= hi[1]):
            continue
        s, lat = c.line.project(np.asarray(xy, float))
        d = abs(lat) - float(c.hw_at(s))
        if best is None or d < best[0]:
            best = (d, c, s, lat)
    _, c, s, lat = best
    return c, s, lat, float(c.crossfall_z(s, np.clip(lat, -c.hw_at(s), c.hw_at(s))))


def cameras(region_id, w):
    """Control cameras. The reference region C keeps its authored, place-specific set (Andersa, Rondo Putry, Kwadrat
    Park, fire station JRG2 ...); every other region gets a generic set derived from its own route and roundabouts
    (ADR 0166: the C set assumes C street names and crashed on other tiles)."""
    if region_id == SHARED_LIBRARY_REGION:
        return cameras_industrial_c(region_id, w)
    return cameras_generic(region_id, w)


def cameras_generic(region_id, w):
    """Region-agnostic control cameras: driver eye (2.5 m, rightmost lane of travel) at evenly spaced route stations,
    each roundabout from ~40 m, one orthographic top view of the whole tile. Deterministic (sorted inputs)."""
    P, s, eids, nodes_s, path = route_polyline(region_id, w)
    L = float(s[-1])

    def at(st):
        st = float(np.clip(st, 0, L))
        return np.array([np.interp(st, s, P[:, 0]), np.interp(st, s, P[:, 1])])

    def lane_point(st):
        p = at(st)
        t = at(st + 1.0) - at(st - 1.0)
        t /= max(np.hypot(*t), 1e-9)
        c, cs, lat, z = surface_at(w, p)
        sec = c.section(cs, w.net.sec_list)
        hw = float(c.hw_at(cs))
        tch, nch = c.line.frame(cs)
        trav = 1 if float(np.dot(tch, t)) > 0 else -1
        lat_l = -trav * (hw - sec.edge_strip - float(lane_w_of(sec, hw)) / 2)
        if getattr(sec, "lane_edges", None):
            lat_l = float(MK.lane_layout(sec, hw, trav)[2]["fwd"][-1])
        q = c.line.offset_point(cs, lat_l)
        return q, float(c.crossfall_z(cs, lat_l)), t

    names = [graph_name(w, e) for e in eids]
    cams = []
    n = int(np.clip(round(L / 300.0), 3, 8))
    for k in range(n):
        st = L * (k + 0.5) / n
        q, z, t = lane_point(st)
        tgt = at(st + 60.0)
        _, _, _, zt = surface_at(w, tgt)
        i = int(np.searchsorted(s, st, side="right")) - 1
        street = names[min(max(i, 0), len(names) - 1)] or "unnamed"
        cams.append({"id": f"route_s{int(round(st)):04d}", "type": "persp", "fov_deg": 60.0, "route_s_m": r(st),
                     "pos": [r(q[0]), r(q[1]), r(z + 2.5)], "look_at": [r(tgt[0]), r(tgt[1]), r(zt + 1.2)],
                     "note": f"driver eye 2.5 m, control route s = {st:.0f} m of {L:.0f} m ({street})"})
    # roundabouts: chains flagged roundabout, grouped by street name (unnamed rings by their own chain), max 6
    groups = {}
    for c in sorted((c for c in w.net.chains if c.roundabout), key=lambda c: str(c.id)):
        nm = graph_name(w, c.edges[0][0]) or f"ring_{c.id}"
        groups.setdefault(nm, []).append(c)
    for k, (nm, ring) in enumerate(sorted(groups.items())[:6]):
        ctr = np.vstack([c.line.p for c in ring]).mean(0)
        _, _, _, zc = surface_at(w, ctr)
        cams.append({"id": f"roundabout_{k + 1:02d}_above", "type": "persp", "fov_deg": 55.0,
                     "pos": [r(ctr[0] + 70), r(ctr[1] + 80), r(zc + 42)], "look_at": [r(ctr[0]), r(ctr[1]), r(zc)],
                     "note": f"roundabout from ~40 m: {nm}"})
    # ADR 0174: cameras matched to accepted reference photos (authored_override, optional per region)
    ph_f = pipeline.REGIONS / region_id / "control_cameras_photo.authored.json"
    if ph_f.exists():
        for e in json.loads(ph_f.read_text(encoding="utf-8"))["cameras"]:
            p = np.array(e["pos_en"], dtype=float)
            hd = math.radians(float(e["heading_deg"]))
            d = np.array([math.sin(hd), math.cos(hd)])
            _, _, _, zp = surface_at(w, p)
            eye = float(zp) + float(e.get("eye_m", 1.6))
            tgt = p + 100.0 * d
            # ADR 0179: optional pitch_deg (phone frames are tilted up; a level camera cuts a tall hall at 40 m)
            zt = eye + 100.0 * math.tan(math.radians(float(e.get("pitch_deg", 0.0))))
            cams.append({"id": e["id"], "type": "persp", "fov_deg": float(e.get("fov_deg", 40.0)),
                         "pos": [r(p[0]), r(p[1]), r(eye)], "look_at": [r(tgt[0]), r(tgt[1]), r(zt)],
                         "note": f"photo match {e['photo']} (heading {e['heading_deg']} deg: {e['basis']})"})
    # ADR 0196: place cameras that match no photo (authored_override, optional per region): a pedestrian eye at a
    # named spot, e.g. the aerodrome fence. Height = the terrain (NMT) at the spot + eye_m.
    pl_f = pipeline.REGIONS / region_id / "control_cameras_place.authored.json"
    if pl_f.exists():
        for e in json.loads(pl_f.read_text(encoding="utf-8"))["cameras"]:
            p = np.array(e["pos_en"], dtype=float)
            hd = math.radians(float(e["heading_deg"]))
            d = np.array([math.sin(hd), math.cos(hd)])
            eye = float(w.hf.sample(np.array([p[0]]), np.array([p[1]]))[0]) + float(e.get("eye_m", 1.7))
            tgt = p + 100.0 * d
            zt = eye + 100.0 * math.tan(math.radians(float(e.get("pitch_deg", 0.0))))
            cams.append({"id": e["id"], "type": "persp", "fov_deg": float(e.get("fov_deg", 60.0)),
                         "pos": [r(p[0]), r(p[1]), r(eye)], "look_at": [r(tgt[0]), r(tgt[1]), r(zt)],
                         "note": f"place camera: {e['note']}"})
    bb = w.region["bbox"]
    cx = (bb["xmin"] + bb["xmax"]) / 2 - w.origin[0]
    cy = (bb["ymin"] + bb["ymax"]) / 2 - w.origin[1]
    _, _, _, zc = surface_at(w, at(L / 2))
    cams.append({"id": "ortho_tile", "type": "ortho", "center": [r(cx), r(cy)], "size_m": float(bb["width_m"]),
                 "height": r(zc + 150), "note": "orthographic top view of the whole tile for overlay on the GUGiK orthophoto"})
    return cams


def cameras_industrial_c(region_id, w):
    P, s, eids, nodes_s, path = route_polyline(region_id, w)

    def at(st):
        st = float(np.clip(st, 0, s[-1]))
        return np.array([np.interp(st, s, P[:, 0]), np.interp(st, s, P[:, 1])])

    def lane_point(st, lane="right"):
        p = at(st)
        t = at(st + 1.0) - at(st - 1.0)
        t /= max(np.hypot(*t), 1e-9)
        c, cs, lat, z = surface_at(w, p)
        sec = c.section(cs, w.net.sec_list)
        hw = float(c.hw_at(cs))
        # rightmost lane centre in travel direction
        tch, nch = c.line.frame(cs)
        trav = 1 if float(np.dot(tch, t)) > 0 else -1
        lat_l = -trav * (hw - sec.edge_strip - float(lane_w_of(sec, hw)) / 2)     # rightmost lane of travel
        if getattr(sec, "lane_edges", None):
            lat_l = float(MK.lane_layout(sec, hw, trav)[2]["fwd"][-1])
        q = c.line.offset_point(cs, lat_l)
        zq = float(c.crossfall_z(cs, lat_l))
        return q, zq, t

    names = [graph_name(w, e) for e in eids]
    # Andersa: last route vertex on Andersa, then back off 160 m
    idx_and = [i for i, nme in enumerate(names) if nme == "Generała Władysława Andersa"]
    s_and_end = s[idx_and[-1]]
    cams = []
    q, z, t = lane_point(s_and_end - 170)
    tgt = at(s_and_end - 60)
    _, _, _, zt = surface_at(w, tgt)
    cams.append({"id": "driver_andersa_to_putry", "type": "persp", "fov_deg": 60.0,
                 "pos": [r(q[0]), r(q[1]), r(z + 2.5)], "look_at": [r(tgt[0]), r(tgt[1]), r(zt + 1.2)],
                 "note": "truck driver eye 2.5 m, right lane of Andersa (DK19/DK65) approaching Rondo Putry"})
    # Rondo Putry from above
    ring = [c for c in w.net.chains if c.roundabout and "Putry" in graph_name(w, c.edges[0][0])]
    pts = np.vstack([c.line.p for c in ring])
    ctr = pts.mean(0)
    _, _, _, zc = surface_at(w, ctr)
    cams.append({"id": "putry_above", "type": "persp", "fov_deg": 55.0,
                 "pos": [r(ctr[0] + 70), r(ctr[1] + 80), r(zc + 42)], "look_at": [r(ctr[0]), r(ctr[1]), r(zc)],
                 "note": "Rondo Putry from ~40 m (two-level: Andersa viaduct above the ring)"})
    # depot gate: junction where the depot access road meets the public road
    gate_node = "n1882887381"
    sj = nodes_s.get(gate_node, 265.0)
    q, z, t = lane_point(sj + 30)                 # far enough out that the booms and the gatehouse are in frame
    tgt = at(max(0.0, sj - 25))
    _, _, _, zt = surface_at(w, tgt)
    cams.append({"id": "kwadrat_park_gate", "type": "persp", "fov_deg": 60.0,
                 "pos": [r(q[0]), r(q[1]), r(z + 2.5)], "look_at": [r(tgt[0]), r(tgt[1]), r(zt + 1.0)],
                 "note": "from the public road back into the Kwadrat Park depot access road (route start)"})
    # DK8/DK19 exit (end of route, Al. Tysiąclecia northbound)
    q, z, t = lane_point(s[-1] - 150)
    tgt = at(s[-1] - 40)
    _, _, _, zt = surface_at(w, tgt)
    cams.append({"id": "dk8_dk19_exit", "type": "persp", "fov_deg": 60.0,
                 "pos": [r(q[0]), r(q[1]), r(z + 2.5)], "look_at": [r(tgt[0]), r(tgt[1]), r(zt + 1.2)],
                 "note": "Al. Tysiąclecia Państwa Polskiego northbound, DK8/DK19 exit from the city"})
    # Rondo Bieżeństwa from above
    ring = [c for c in w.net.chains if c.roundabout and "Bieżeństwa" in graph_name(w, c.edges[0][0])]
    if ring:
        ctr2 = np.vstack([c.line.p for c in ring]).mean(0)
        _, _, _, zc2 = surface_at(w, ctr2)
        cams.append({"id": "biezenstwa_above", "type": "persp", "fov_deg": 55.0,
                     "pos": [r(ctr2[0] - 50), r(ctr2[1] - 45), r(zc2 + 38)],
                     "look_at": [r(ctr2[0]), r(ctr2[1]), r(zc2)], "note": "Rondo Pamięci Bieżeństwa 1915 r."})
        # side-by-side with the CC0 photo 20201102_152339 (Rakoon, docs/REFERENCES.md): pedestrian eye 1.6 m on the
        # north-east side of the ring, looking SSW across the ring under the Andersa viaduct (EC chimneys on the left)
        pe = ctr2 + np.array([0.483, 0.875]) * 46.0
        _, _, _, zpe = surface_at(w, pe)
        la = ctr2 - np.array([0.483, 0.875]) * 25.0
        cams.append({"id": "photo_biezenstwa_ground", "type": "persp", "fov_deg": 62.0,
                     "pos": [r(pe[0]), r(pe[1]), r(zpe + 1.6)], "look_at": [r(la[0]), r(la[1]), r(zc2 + 3.0)],
                     "note": "photo match: CC0 20201102_152339 Rondo Pamięci Bieżeństwa (approximate viewpoint)"})
    # Stage 3 reference stretch: driver eye (2.5 m) along the first ~420 m of the route, Kwadrat Park yard ->
    # depot gate -> Rondo Bieżeństwa (the most polished part of the tile)
    for k, (st, look, note) in enumerate(((30.0, 60.0, "Kwadrat Park yard, loading docks on the right"),
                                          (150.0, 60.0, "yard road between the halls toward the gate"),
                                          (255.0, 55.0, "depot gate (lift gate) and the exit to the public road"),
                                          (360.0, 60.0, "approach to Rondo Bieżeństwa under the Andersa viaduct"))):
        q, z, t = lane_point(st)
        tgt = at(st + look)
        _, _, _, zt = surface_at(w, tgt)
        cams.append({"id": f"stretch_{k + 1:02d}", "type": "persp", "fov_deg": 60.0, "route_s_m": st,
                     "pos": [r(q[0]), r(q[1]), r(z + 2.5)], "look_at": [r(tgt[0]), r(tgt[1]), r(zt + 1.4)],
                     "note": f"reference stretch, driver eye 2.5 m: {note}"})
    # r4 blocker check: the on-ramp from Rondo Bieżeństwa beside the Andersa westbound ramp (truck stopped at
    # s = 571 m on the walled ramp's cap, kerb ridge at s = 604 m): driver eye and an oblique view from above-left
    q, z, t = lane_point(540.0)
    tgt = at(590.0)
    _, _, _, zt = surface_at(w, tgt)
    cams.append({"id": "route_onramp_andersa", "type": "persp", "fov_deg": 60.0, "route_s_m": 540.0,
                 "pos": [r(q[0]), r(q[1]), r(z + 2.5)], "look_at": [r(tgt[0]), r(tgt[1]), r(zt + 1.0)],
                 "note": "driver eye 2.5 m on the on-ramp beside the Andersa westbound ramp (r4 blocker, s 571 / 604 m)"})
    # v3.4 signs (ADR 0023): the Andersa approach to Rondo Putry (E-1 diagram, A-7 + C-12, C-9 on the island) and a
    # close look at the entry plates (rim, weathering) from the driver's seat
    for cid, st, look, note in (("route_putry_approach", 1540.0, 120.0, "driver eye, Andersa approach to Rondo Putry: E-1 diagram, A-7 + C-12"),
                                ("route_putry_entry_signs", 1648.0, 16.0, "driver eye 12 m before the Putry entry: A-7 + C-12 plates, C-9")):
        q, z, t = lane_point(st)
        tgt = at(st + look)
        _, _, _, zt = surface_at(w, tgt)
        cams.append({"id": cid, "type": "persp", "fov_deg": 60.0, "route_s_m": st,
                     "pos": [r(q[0]), r(q[1]), r(z + 2.5)], "look_at": [r(tgt[0]), r(tgt[1]), r(zt + 2.0)], "note": note})
    # hero fire station JRG2 (ADR 0070): driver eye on the approach and abeam, the frame of the CC0 reference photo
    # (Commons '7197 May 2021 in Bialystok': from across Andersa at the gable) and an oblique view from above
    fs = REPO / "Data" / "Regions" / region_id / "generated" / "landmarks" / "fire_station_jrg2.spec.json"
    if fs.exists():
        sp = json.loads(fs.read_text(encoding="utf-8"))
        A0 = np.array(sp["dims"]["axis"]["origin_en"], float)
        U0 = np.array(sp["dims"]["axis"]["u"], float)
        U0 /= np.hypot(*U0)
        V0 = np.array([-U0[1], U0[0]])
        zf = sp["anchor"][2]

        def fs_en(u_, v_):
            return A0 + U0 * u_ + V0 * v_
        s_ab = float(s[int(np.argmin(np.hypot(*(P - fs_en(24.0, 0.0)).T)))])
        for cid, st, tgt_uvz, fov, note in (
                ("fire_station_route", s_ab - 60.0, (40.0, 0.0, 5.0), 60.0, "driver eye 2.5 m, 60 m before the fire station JRG2 (hero asset)"),
                ("fire_station_abeam", s_ab + 9.0, (30.0, 0.0, 4.5), 60.0, "driver eye 2.5 m abeam of the fire station JRG2 (52 m right of the route)")):
            q, z, t = lane_point(st)
            g_ = fs_en(tgt_uvz[0], tgt_uvz[1])
            cams.append({"id": cid, "type": "persp", "fov_deg": fov, "route_s_m": r(st),
                         "pos": [r(q[0]), r(q[1]), r(z + 2.5)], "look_at": [r(g_[0]), r(g_[1]), r(zf + tgt_uvz[2])], "note": note})
        # r3: the photo shows the SE side wall of the hall ~9 % of the gable width -> eye ~4.6 m SE of the gable
        # corner; fov_deg is vertical in the engine (36 deg horizontal on the 3:2 photo = 24.5 deg vertical)
        p_ = fs_en(53.0, -82.0)
        g_ = fs_en(40.0, 0.0)
        cams.append({"id": "fire_station_ref7197", "type": "persp", "fov_deg": 24.5,
                     "pos": [r(p_[0]), r(p_[1]), r(zf + 1.6)], "look_at": [r(g_[0]), r(g_[1]), r(zf + 6.5)],
                     "note": "frame of the CC0 photo 'File:7197 May 2021 in Bialystok.jpg' (Rakoon): the arched gable from across Andersa"})
        p_ = fs_en(-35.0, -70.0)
        g_ = fs_en(35.0, 12.0)
        cams.append({"id": "fire_station_above", "type": "persp", "fov_deg": 50.0,
                     "pos": [r(p_[0]), r(p_[1]), r(zf + 48.0)], "look_at": [r(g_[0]), r(g_[1]), r(zf + 3.0)],
                     "note": "fire station JRG2 from ~48 m: roofs, yard, fence line"})
    q2 = at(585.0)
    _, _, _, z2 = surface_at(w, q2)
    t2 = at(590.0) - at(580.0)
    t2 = t2 / max(np.hypot(*t2), 1e-9)
    pos2 = q2 - t2 * 35.0 + np.array([-t2[1], t2[0]]) * 22.0
    cams.append({"id": "route_onramp_andersa_above", "type": "persp", "fov_deg": 55.0,
                 "pos": [r(pos2[0]), r(pos2[1]), r(z2 + 16.0)], "look_at": [r(q2[0]), r(q2[1]), r(z2)],
                 "note": "oblique from above-left over the on-ramp / Andersa ramp end (r4 blocker, s 571-610 m)"})
    for k, hd in enumerate(w.stats.get("hero_docks", [])[:1]):
        pos = hd["mid"] + hd["nout"] * 26.0 - hd["d"] * 18.0
        tgt = hd["mid"] + hd["d"] * 6.0
        cams.append({"id": "stretch_05_docks", "type": "persp", "fov_deg": 60.0,
                     "pos": [r(pos[0]), r(pos[1]), r(hd["z"] + 2.5)], "look_at": [r(tgt[0]), r(tgt[1]), r(hd["z"] + 2.0)],
                     "note": f"reference stretch: Kwadrat Park loading docks ({hd['n']} doors) from the yard, eye 2.5 m"})
    # Gate 3 street / roundabout views (r5 W-H3+ evidence: parked cars, shelters, bins, noise barriers) as editor
    # control cameras, copied from Data/Regions/<id>/gate3_cameras.json (scripts/gate3-segment.py) by id.
    g3 = pipeline.REGIONS / region_id / "gate3_cameras.json"
    if g3.exists():
        want = ("g3a_rondo_bie_approach", "g3a_eye_s0262", "g3b_eye_s1482", "g3b_rondo_putry_approach")
        for c in json.loads(g3.read_text(encoding="utf-8"))["cameras"]:
            if c["id"] in want:
                cams.append({"id": c["id"], "type": "persp", "fov_deg": c.get("fov_deg", 60.0),
                             "pos": c["pos"], "look_at": c["look_at"], "note": "gate3: " + c.get("note", "")})
    cams.append({"id": "ortho_putry", "type": "ortho", "center": [r(ctr[0]), r(ctr[1])], "size_m": 260.0,
                 "height": r(zc + 120), "note": "orthographic top view for overlay on the GUGiK orthophoto"})
    return cams


_names = {}


def graph_name(w, eid):
    if not _names:
        g = json.loads((pipeline.REGIONS / w.region["id"] / "roads.graph.json").read_text(encoding="utf-8"))
        for e in g["edges"]:
            _names[e["id"]] = e["attrs"].get("name", {}).get("v", "") or ""
    return _names.get(eid, "")


# --------------------------------------------------------------------------------------------
def preview_buildings(region_id, w, out: Path):
    fc = json.loads((pipeline.REGIONS / region_id / "buildings.geojson").read_text(encoding="utf-8"))
    ox, oy = w.origin
    items = []
    for f in fc["features"]:
        p = f["properties"]
        if p.get("is_roof_only"):
            continue
        for poly in f["geometry"]["coordinates"]:
            ring = np.array(poly[0]) - np.array([ox, oy])
            zb = float(np.min(w.hf.sample(ring[:, 0], ring[:, 1])))
            items.append({"id": f["id"], "ring": [[r(x, 2), r(y, 2)] for x, y in ring[:-1]], "z0": r(zb, 2),
                          "h": r(p.get("height_m") or 6.0, 2), "function": p.get("function")})
    out.write_text(json.dumps({"note": "render context only (extruded LoD1); not a game asset",
                               "buildings": items}, ensure_ascii=False, sort_keys=True), encoding="utf-8")


def preview_trees(region_id, w, zc, mask, out: Path):
    """Render-context vegetation: points scattered (fixed seed) in BDOT10k forest (OT_PTLZ_A) and shrub
    (OT_PTRK_A) polygons, kept >= 3 m from roads. Not a game asset: the game will use GUGiK 3D tree
    models (Modele 3D drzew 2023) — see docs/WORLD_GENERATION.md."""
    import pyogrio
    import shapely
    from scipy import ndimage
    sys.path.insert(0, str(REPO / "tools" / "worldgen"))
    from build_region import extract_from_zip, manifest_files
    t = w.region["teryt_powiat"]
    try:
        z = manifest_files(f"gugik-bdot10k-{t}")[0]
    except SystemExit:
        return 0
    if not z.exists():
        return 0
    gdir = REPO / "Data" / "raw" / "gugik" / f"bdot10k-{t}" / "gpkg"
    b = w.region["bbox"]
    box = (b["xmin"], b["ymin"], b["xmax"], b["ymax"])
    tile = shapely.box(*box)
    near_road = ndimage.binary_dilation(mask, iterations=3)
    rng = np.random.default_rng(20261109)
    ox, oy = w.origin
    pts = []
    for layer, spacing, kind in (("OT_PTLZ_A", 4.5, "forest"), ("OT_PTRK_A", 3.5, "shrub")):
        df = pyogrio.read_dataframe(extract_from_zip(z, f"__{layer}.gpkg", gdir), bbox=box)
        for tx in w.region.get("teryt_powiat_extra") or []:     # ADR 0208: tile across a powiat boundary
            import pandas as pd
            df = pd.concat([df, pyogrio.read_dataframe(extract_from_zip(
                manifest_files(f"gugik-bdot10k-{tx}")[0], f"__{layer}.gpkg",
                REPO / "Data" / "raw" / "gugik" / f"bdot10k-{tx}" / "gpkg"), bbox=box)], ignore_index=True)
        geom = shapely.intersection(shapely.union_all(df.geometry.values), tile)
        x0, y0, x1, y1 = geom.bounds
        gx, gy = np.meshgrid(np.arange(x0, x1, spacing), np.arange(y0, y1, spacing))
        P = np.column_stack([gx.ravel(), gy.ravel()]) + rng.uniform(-spacing * 0.45, spacing * 0.45, (gx.size, 2))
        P = P[shapely.contains_xy(geom, P[:, 0], P[:, 1])]
        for x, y in P:
            i, j = int(round(x - b["xmin"])), int(round(b["ymax"] - y))
            if not (0 <= j < zc.shape[0] and 0 <= i < zc.shape[1]) or near_road[j, i]:
                continue
            h = rng.uniform(13, 24) if kind == "forest" else rng.uniform(2.5, 5.0)
            pts.append([r(x - ox, 2), r(y - oy, 2), r(zc[j, i], 2), r(h, 1), 0 if kind == "forest" else 1])
    out.write_text(json.dumps({"note": "render context only; BDOT10k OT_PTLZ_A/OT_PTRK_A scatter, seed 20261109",
                               "columns": ["e", "n", "z", "h", "kind"], "trees": pts}), encoding="utf-8")
    return len(pts)


# --------------------------------------------------------------------------------------------
def _route_graph_step(region_id: str, enabled: bool, log) -> None:
    """GPS routing graph (KRTG) as a build_world step, right after the road export (ADR 0150 / M27):
    rebuilds game/Assets/_Project/UI/Resources/CabDisplay/Nav/<region>_route.bytes from roads.graph.json,
    incl. the reachability flags (off-reach components of the directed graph). Disabled by --no-route-graph."""
    if not enabled:
        log("route graph: skipped (--no-route-graph)")
        return
    from navgraph import build_route_graph as BRG
    BRG.main(["--region", region_id])
    log("route graph: rebuilt (KRTG, reachability flags) -> game/Assets/_Project/UI/Resources/CabDisplay/Nav/")


def rail_zone_parts(parts):
    """Road parts a level crossing spans: the `road` layer without the shoulder / verge strips of a kerbless edge."""
    return [p for p in parts if p.layer == "road" and p.mat not in RAIL_ZONE_EXCLUDE_MATS]


def _rail_plan(w, region_id):
    """streetscape.rail.Plan of a built road world (ADR 0217): tracks clipped to the tile, level crossings with the
    ground carriageways, authored `rail_crossing` overrides."""
    import shapely
    from shapely.geometry import LineString as _LS
    from streetscape import paved as PV_
    from streetscape import rail as RL
    rsrc = RL.load(region_id)
    if rsrc is None:
        raise RuntimeError(f"{region_id}: rail stage enabled but generated/rail_sources.json missing "
                           f"(run build_region.py --region {region_id})")
    bb = w.region["bbox"]
    tile_local = shapely.box(bb["xmin"] - w.origin[0], bb["ymin"] - w.origin[1], bb["xmax"] - w.origin[0],
                             bb["ymax"] - w.origin[1])
    ground_lines = []
    for c in w.net.chains:        # ground road centre lines (bridge stations dropped: no level crossing there)
        on = ~c.bridge if c.bridge is not None else np.ones(len(c.line.p), bool)
        for run in np.split(np.arange(len(on)), np.where(np.diff(on.astype(int)) != 0)[0] + 1):
            if len(run) >= 2 and on[run[0]]:
                ground_lines.append(_LS(c.line.p[run]))
    # ADR 0272 (REVIEW #138 P1-4): the crossing zone (panels, boom length, device offsets) follows the paved road, not
    # the ground shoulder / verge / ditch of a kerbless edge - those strips are footprint too and would widen the
    # crossing by the whole side profile. Kerbed roads have neither material in the footprint: their zone is unchanged.
    # Filtered HERE, so pass 1 (kerb cut, markings) and pass 2 (devices) plan the same crossing.
    return RL.Plan(rsrc, w.origin, tile_local, PV_.road_footprint_polygon(rail_zone_parts(w.buf.parts)), ground_lines,
                   overrides=pipeline.load_overrides(region_id))


def build(region_id: str, out_root: Path | None = None, verbose=True, route_graph: bool = True,
          refresh_restrictions: bool = False, terrain_lighting_snapshot: Path | None = None,
          terrain_lighting_plan: Path | None = None, terrain_seam_snapshot: Path | None = None,
          terrain_seam_plan: Path | None = None):
    if terrain_lighting_snapshot is not None and (terrain_lighting_plan is not None or refresh_restrictions):
        raise ValueError("terrain lighting collection must be separate from export and data refresh")
    if terrain_seam_snapshot is not None and any(option is not None for option in (
            terrain_seam_plan, terrain_lighting_snapshot, terrain_lighting_plan)):
        raise ValueError("collect terrain geometry before applying plans or collecting lighting")
    if terrain_seam_snapshot is not None and refresh_restrictions:
        raise ValueError("terrain seam collection must be separate from data refresh")
    t0 = time.time()
    log = (lambda *a: print(f"[world {time.time() - t0:6.1f}s]", *a)) if verbose else (lambda *a: None)
    # pass 1: geometry with the raw NMT -> bridge decks -> remove deck-contaminated NMT under them
    w0 = pipeline.build(region_id, collision=False)     # ADR 0281 K1a: pass 1 never reads the collision layer
    deck_parts = [p for p in w0.buf.parts if p.layer == "bridge" and not p.src.endswith(":parapet")]
    for p in deck_parts:
        p.footprint = True
    deck, deck_mask = CF.rasterise(deck_parts, w0.hf)
    thick = S.BRIDGE_DECK_THICKNESS + S.BRIDGE_KERB_H
    clean, bad = CF.clean_under_bridges(w0.hf.z, deck, deck_mask, thick)
    log(f"pass 1: deck nodes {int(deck_mask.sum())}, NMT nodes replaced under decks {int(bad.sum())}")
    hf = pipeline.P.Heightfield(clean, w0.hf.bbox, (w0.hf.ox, w0.hf.oy))
    # house plots (ADR 0114): planned once on the pass-1 geometry, so pass 2 can lower the kerbs at their driveways
    from streetscape import stage as SS0
    from streetscape import plots as PLT
    plot_plan = SS0.plan_plots(w0, region_id)
    log(f"plots planned: {len(plot_plan['plots'])}, kerb drops {len(plot_plan['drops'])}")
    # ADR 0268: level crossings are planned on the pass-1 geometry too, so pass 2 can cut the kerbs over the crossing
    # panels and the markings know the crossing stations (streetscape.rail_approach.attach)
    from streetscape import rail as RL
    from streetscape import rail_approach as RA
    rail0 = _rail_plan(w0, region_id) if RL.enabled(w0.region) else None
    rail_attach = {}
    # pass 2: final geometry on the cleaned ground model
    # ADR 0124: the kerbs of the house streets are 10 cm (apply_house_kerbs), then lowered at the driveways
    def _plot_side_edit(net):
        hk = PLT.apply_house_kerbs(net, plot_plan["plots"])
        log(f"house-street kerbs {PLT.HOUSE_KERB_M} m: {len(hk)} chains, {round(sum(hk.values()))} m of kerb")
        from streetscape import cycleways as CY          # ADR 0188: kerbs lowered where a cycle track crosses
        cyd = CY.crossing_drops(net, getattr(net, "cycle_items", []))
        log(f"cycle track kerb drops: {len(cyd)}")
        n_drops = PLT.apply_drops(net, plot_plan["drops"] + cyd)
        if rail0 is not None:
            rail_attach.update(RA.attach(net, rail0))
            log("rail crossings attached:", rail_attach)
        return n_drops
    w = pipeline.build(region_id, hf=hf, side_edit=_plot_side_edit, bridge_seams=w0.net.bridge_seams)
    w.plot_plan = plot_plan
    log(f"kerb drops applied: {w.stats.get('side_edit')}")
    w.stats["nmt_replaced_under_decks"] = int(bad.sum())
    log(f"network: {len(w.net.chains)} chains, {len(w.junctions)} junctions")
    mk_report = {}
    MK.build_markings(w.buf, w.net, w.junctions, w.ctx["points"], mk_report)
    log("markings", mk_report.get("markings"))
    DC.build(w.buf, w.net, w.junctions, mk_report)
    log("decals", mk_report.get("decals"))
    # seam-knw-s24: paint laid square to the axis at a seam point must not overhang the tile edge (meshing.seam_shear)
    _bb = w.region["bbox"]
    mk_report["markings_seam_clip"] = M.clip_layer_to_box(
        w.buf, "markings", (_bb["xmin"] - w.origin[0], _bb["ymin"] - w.origin[1],
                            _bb["xmax"] - w.origin[0], _bb["ymax"] - w.origin[1]))
    log("markings clipped to the tile box", mk_report["markings_seam_clip"])
    _pred = M.seam_clip_pred(w.net, w.junctions)          # stubs too short to shear fully onto the seam (meshing.seam_shear)
    if _pred is not None:
        w.stats["seam_clip_chains"] = M.clip_parts_to_box(
            w.buf, (_bb["xmin"] - w.origin[0], _bb["ymin"] - w.origin[1],
                    _bb["xmax"] - w.origin[0], _bb["ymax"] - w.origin[1]), _pred)
        log("seam-end chains clipped to the tile box", w.stats["seam_clip_chains"])

    # terrain conform (roads + paved areas) + streetscape (buildings, yards, furniture, vegetation)
    road_z, rmask = CF.rasterise([p for p in w.buf.parts if p.layer == "road"], w.hf)
    deck_parts = [p for p in w.buf.parts if p.layer == "bridge" and not p.src.endswith(":parapet")]
    for p in deck_parts:
        p.footprint = True
    deck, deck_mask = CF.rasterise(deck_parts, w.hf)
    for p in deck_parts:
        p.footprint = False
    w.walled_ramp_mask = walled_ramp_mask(w.net, w.hf)
    w.stats["walled_ramp_mask_nodes"] = int(w.walled_ramp_mask.sum())
    w.walled_fill_mask = walled_fill_mask(w.net, w.hf)
    w.stats["walled_fill_mask_nodes"] = int(w.walled_fill_mask.sum())
    from streetscape import stage as SS
    from streetscape import water as WT
    w.water = None
    if WT.enabled(w.region):          # ADR 0210: opt-in per region (region.yaml `water: {enabled: true}`)
        wsrc = WT.load(region_id)
        if wsrc is None:
            raise RuntimeError(f"{region_id}: water stage enabled but generated/water_sources.json missing "
                               f"(run build_region.py --region {region_id})")
        import shapely
        from streetscape import paved as PV_
        bb = w.region["bbox"]
        tile_local = shapely.box(bb["xmin"] - w.origin[0], bb["ymin"] - w.origin[1], bb["xmax"] - w.origin[0],
                                 bb["ymax"] - w.origin[1])
        w.water = WT.Plan(wsrc, w.origin, w.hf, tile_local,
                          PV_.road_footprint_polygon([p for p in w.buf.parts if p.layer == "road"]))
        from streetscape import water_banks as WB
        w.water.banks_doc = WB.load(region_id)          # ADR 0213 (None: banks as in ADR 0210)
        log("water plan:", len(w.water.report["bodies"]), "bodies,", w.water.report["water_nodes"], "nodes,",
            len(w.water.report["profiles"]), "centre lines")
    w.rail = None
    if RL.enabled(w.region):          # ADR 0217: opt-in per region (region.yaml `rail: {enabled: true}`)
        w.rail = _rail_plan(w, region_id)
        log("rail plan:", len(w.rail.tracks), "tracks,", len(w.rail.crossings), "level crossings")
        # ADR 0268: kerb cuts and markings were laid out on the pass-1 plan - both passes must see the same crossings
        if len(rail0.crossings) != len(w.rail.crossings) or any(
                float(np.hypot(*(np.asarray(a_["p"]) - np.asarray(b_["p"])))) > 0.5
                for a_, b_ in zip(rail0.crossings, w.rail.crossings)):
            raise RuntimeError(f"{region_id}: level crossings of pass 1 and pass 2 differ (rail_approach.attach)")
        w.rail.report["approach_attach"] = rail_attach
    st = SS.run(w, road_z, rmask, deck, deck_mask, thick, log)
    if w.water is not None:
        st["col"] = w.water.bank_colours(st["col"])
    zc, _dist, mask = st["zc"], st["dist"], st["mask"]
    w.stats["hero_docks"] = []
    for dk in st["docks"]:
        if "9962cca0" not in dk["id"] and not dk.get("hero"):
            continue
        p, q = (np.asarray(x, float) for x in dk["edge"])
        d = (q - p) / np.linalg.norm(q - p)
        nout = np.array([d[1], -d[0]])
        u0, u1 = dk["docks"][0]["u"], dk["docks"][-1]["u"]
        mid = p + d * (0.5 * (u0 + u1))
        w.stats["hero_docks"].append({"mid": mid, "d": d, "nout": nout, "z": dk["yard_z"], "n": len(dk["docks"])})
    log(f"terrain conformed: footprint {int(rmask.sum())} road + {int(mask.sum() - rmask.sum())} paved nodes")
    # hero viaducts (override kind: hero_bridge, ADR 0067): authored asset instead of the generic dressing / supports
    from streetscape import hero_bridge as HB
    on_ground_road = HB.keepout(w.hf, mask)      # ADR 0198: one definition, shared with qa/check_piers_vs_roads.py

    def zc_at(e, n):
        i = min(max(int(round(e - w.hf.x0)), 0), zc.shape[1] - 1)
        j = min(max(int(round(w.hf.y1 - n)), 0), zc.shape[0] - 1)
        return float(zc[j, i])
    bridge_overrides = pipeline.load_overrides(region_id)
    heroes = HB.plan(w, region_id, bridge_overrides, zc_at, on_ground_road, log)
    from streetscape import truss_bridge as TB      # ADR 0320: override kind truss_bridge (own piers / abutments)
    truss_chains = TB.chains_for(w.net, bridge_overrides)
    from streetscape import beam_bridge as BB
    beams, beam_report = BB.plan(w.net, bridge_overrides)
    validate_bridge_owners(heroes, truss_chains, beams)
    full_replacements = HB.chain_ids(heroes) | truss_chains.keys()
    for c in w.net.chains:
        if c.id not in full_replacements:
            beam = beams.get(c.id)
            M.build_bridge_supports(w.buf, c, w.hf, on_ground_road, w.bridges, skip_run=beam[1] if beam else None)
    hero_tris = HB.apply(w, heroes, st["instances"], log)
    if truss_chains:
        st["report"].update(TB.apply(w, bridge_overrides, zc_at, log, targets=truss_chains))
    from streetscape.paved import bilinear

    def bridge_ground(e, n):
        return float(bilinear(zc, w.hf, np.asarray(e), np.asarray(n)))

    if beam_report or beams:
        BB.apply(w, beams, beam_report, bridge_ground, log)
        st["report"]["beam_bridges"] = beam_report
    from streetscape import rail_bridge_silhouette as RBS
    rail_bridges = RBS.apply(w, bridge_overrides, bridge_ground)
    if rail_bridges:
        st["report"]["rail_bridge_silhouettes"] = rail_bridges
    # ADR 0117: W-beam where a ground carriageway passes a viaduct pier (hero columns + generic cylinders exist now)
    from streetscape import furniture as _FU
    _FU.pier_guardrails(_FU.Lin(w.buf, None), w.net, HB.pier_points(heroes, w.buf.parts), w.buf.parts,
                        st["report"]["furniture"])
    log("pier guardrails", st["report"]["furniture"].get("guardrails_pier"))
    if heroes:
        # HB.apply rebuilds the ribbons of the hero chains, kerbs included: the ones under a paved gore / on another
        # carriageway came back sunk 6 cm at asphalt level (28 kerb_on_carriageway at both ends of the Bieżeństwa
        # viaduct, grey strips on the lane at s 580-620; REVIEW 0077 #1, ADR 0093). Same cull as in pipeline.build.
        again = M.cull_sides_on_carriageway(w.buf)
        log("sides on carriageway culled after hero ribbons", again)
        w.stats["sides_on_carriageway_culled_hero"] = again
    from roads import gores as GO
    if heroes:
        w.stats["kerb_tris_dropped_in_fills_hero"] = GO.drop_kerbs_in_fills(w.buf, w.gore_plan)
    w.stats["gores"]["kerb_tris_in_fill"] = GO.kerbs_in_fills(w.buf, w.gore_plan)
    log("kerb triangles inside paved gore fills:", w.stats["gores"]["kerb_tris_in_fill"])
    log("hero bridges", {k: [x["id"] if isinstance(x, dict) else x for x in v] for k, v in w.stats["hero_bridges"].items()})
    from streetscape import pavements as PVM              # ADR 0237: sidewalk surface types (export material only)
    st["report"]["pavements"] = PVM.run(w, region_id, log)

    # ADR 0211 (replaces ADR 0206 keep_tunnel_cut): cut-and-cover slab, tunnel / retaining walls, ground on the slab;
    # holds the terrain down under it (zc in place). Regions without a tunnel road: ({}, None), nothing changes.
    tstats, low_cut = TN.build(w, region_id, zc, rmask, st["instances"],
                               json.loads((pipeline.REGIONS / region_id / "roads.graph.json").read_text(encoding="utf-8")),
                               log)
    if tstats:
        w.stats["tunnel"] = tstats
        log("tunnels (ADR 0211):", {k: v for k, v in tstats.items() if k != "walls"},
            "walls", [(x["side"], x["len_m"], x["h_max_m"]) for x in tstats["walls"]])

    # c-p1-s23 (REVIEW s20 gate3-phone P1-1): back-of-sidewalk flanges over open ground -> edging + grass batter
    w.stats["back_flange_batter"] = ({} if os.environ.get("WORLDGEN_NO_BACK_BATTER")       # debug A/B only
                                     else M.back_flange_batter(w.buf, mask, w.hf))
    log("back-of-sidewalk batters", w.stats["back_flange_batter"])

    half = w.region["bbox"]["width_m"] / 2
    e0 = w.region["bbox"]["xmin"] - w.origin[0]
    n0 = w.region["bbox"]["ymax"] - w.origin[1]
    from streetscape import grounding
    _lod_mask = mask if w.water is None else (mask | w.water.lod_mask())
    if w.rail is not None and w.rail.lod_mask() is not None:      # ADR 0217: coarse LoDs never above the ballast
        _lod_mask = _lod_mask | w.rail.lod_mask()
    lod_grids = CH.lod_grids(zc, _lod_mask, low_cut)
    if terrain_seam_snapshot is not None or terrain_seam_plan is not None:
        bb = w.region["bbox"]
        tile_seams = TS.snapshot(tuple(bb[k] for k in ("xmin", "ymin", "xmax", "ymax")), lod_grids)
        if terrain_seam_snapshot is not None:
            TS.write(terrain_seam_snapshot, {"region": region_id, "tile": tile_seams})
            log("terrain seam snapshot", terrain_seam_snapshot)
            return
        plan_bytes = terrain_seam_plan.read_bytes()
        TS.apply(json.loads(plan_bytes), region_id, tile_seams, lod_grids)
        terrain_seam_sha = hashlib.sha256(plan_bytes).hexdigest()
        log("terrain seam plan", terrain_seam_sha)
    grounding.reseat(st["instances"], zc, e0, n0, lod_grids)
    # ADR 0324: roadside sward of the kerbless sides - grass cards (layer banks), the ditch grass as terrain with damp
    # ground masks (streetscape.verge_flora). WORLDGEN_NO_VERGE_FLORA=1: debug A/B only.
    w.verge_flora = False
    if not os.environ.get("WORLDGEN_NO_VERGE_FLORA"):
        from streetscape import verge_flora as VF
        _vsecs = VF.sections(w.buf.parts)
        _vrep = {}
        def _zfn(e, n):      # r5: terrain height behind the gravel (shoulder-edge plants of a flat verge)
            return float(CH.sample_surface(zc, e0, n0, e, n))
        from streetscape import plots as _PLTk           # axis-driveway-s24: no tufts on the driveway crossings
        _keep = _PLTk.crossing_keepout(w.plot_plan) if getattr(w, "plot_plan", None) else None
        _posts = [(it["e"], it["n"]) for it in st.get("instances", [])
                  if str(it.get("p", "")).startswith(("guide_", "sign_"))]
        if VF.build(w.buf, _vsecs, _vrep, zfn=_zfn, keepout=_keep, posts=_posts):
            w.verge_flora = True
        _vrep["verge_flora"]["ditch_parts_to_terrain"] = VF.tag_for_terrain(_vsecs)
        st["col"] = VF.ditch_colours(st["col"], w.hf, _vsecs, _vrep["verge_flora"])
        w.stats["verge_flora"] = _vrep["verge_flora"]
        log("verge flora (ADR 0324)", w.stats["verge_flora"])
    # ADR 0334 r3: maize rows and baulk sward as cards (streetscape.field_crops; material verge_tufts, layer banks).
    # Rural tiles only (as the field plants and bales). WORLDGEN_NO_FIELD_CROPS=1: debug A/B only.
    if not os.environ.get("WORLDGEN_NO_FIELD_CROPS") and not str(region_id).startswith("bialystok-"):
        from streetscape import field_crops as FC
        _crep = {}
        _half = w.region["bbox"]["width_m"] / 2
        if FC.build(w.buf, st["col"], w.hf, st["zc"], w.origin, st["dist"], st["mask"], _crep,
                    chunk_fn=lambda e_, n_: chunk_of(e_, n_, _half)):
            w.verge_flora = True
        w.stats["field_crops"] = _crep["field_crops"]
        log("field crops (ADR 0334 r3)", w.stats["field_crops"])
    if not os.environ.get("WORLDGEN_NO_VERGE_FLORA"):
        st["col"] = VF.median_colours(st["col"], w.hf, w.origin, w.net.authored,
                                      st["report"]["furniture"]["guardrail_runs"], st["carriage"], w.stats, w.buf.parts)
        if "median_sward" in w.stats:
            log("median sward", w.stats["median_sward"])
    if "barn_yards" in st["report"]:
        from streetscape import barn_yards as BY
        barn_rep = st["report"]["barn_yards"]
        barn_rep.update(BY.emit_cards(w.buf, st["barn_cards"], zc, w.hf, lambda e, n: chunk_of(e, n, half),
                                     grids=lod_grids))
        log("barn yards (ADR 0238)", barn_rep)
    edge_normals, lighting_sha = {}, None
    bounds = w.region["bbox"]
    if terrain_lighting_snapshot is not None or terrain_lighting_plan is not None:
        strip = EL.snapshot(tuple(bounds[k] for k in ("xmin", "ymin", "xmax", "ymax")), lod_grids[1])
        if terrain_lighting_snapshot is not None:
            write_json(terrain_lighting_snapshot, {"region": region_id, "tile": strip})
            log("terrain lighting snapshot", terrain_lighting_snapshot)
            return
        plan_bytes = terrain_lighting_plan.read_bytes()
        edge_normals = EL.profiles(json.loads(plan_bytes), region_id, strip)
        lighting_sha = sha(plan_bytes)
        log("terrain lighting plan", lighting_sha)
    terrain = CH.build_chunks(zc, _lod_mask, e0, n0, bounds["width_m"], col=st["col"], grids=lod_grids,
                              edge_normals=edge_normals)
    log("terrain chunks", len(terrain))
    w.stats["verge_strips"] = merge_verge_into_terrain(terrain, w.buf.parts, half, st["col"], e0, n0)
    log("verge strips in terrain", w.stats["verge_strips"])
    if w.water is not None:
        w.water.sheet(w.buf, CH.CHUNK_M, log)
    if w.rail is not None:
        from scipy import ndimage as _nd
        # the profile stands on the smoothed ground that the terrain was levelled to (Plan.conform in the stage)
        _gg = w.rail.ground_grid if w.rail.ground_grid is not None else _nd.gaussian_filter(zc, RL.GROUND_SMOOTH_M)
        _ground = RL.grid_sampler(_gg, w.hf)
        _zc = RL.grid_sampler(zc, w.hf)
        _rz = RL.grid_sampler(road_z, w.hf, fallback=_zc)
        w.rail.build(w.buf, _ground, _rz, log)
        if w.rail.pedestrian_overrides:
            from streetscape import rail_pedestrian as RPed
            RPed.emit(w.buf, w.rail, _zc)
        log("rail bed QA", w.rail.bed_qa(_zc, _ground, _rz))
    _src_tally([p for p in w.buf.parts if not _is_verge(p)], half)
    mixed_sidewalks = st["report"]["pavements"].get("mixed_sidewalks", False)
    roads = assemble([p for p in w.buf.parts if not _is_verge(p)], LAYERS, half, mixed_sidewalks=mixed_sidewalks)
    log("road chunks", len(roads))

    out_root = out_root or (REPO / "Data" / "raw" / "derived" / region_id / "world")
    out_root.mkdir(parents=True, exist_ok=True)
    inst_by_chunk = {}
    for it in sorted(st["instances"], key=lambda t: (t["p"], t["e"], t["n"])):
        ci_, cj_ = chunk_of(np.array([it["e"]]), np.array([it["n"]]), half)
        inst_by_chunk.setdefault((int(ci_[0]), int(cj_[0])), []).append(it)
    props_meta = PR.export(st["codes"], st["boards"], props_library_dir(region_id, out_root))
    if w.rail is not None:             # ADR 0217: rail_bed.png beside the region's generated textures
        _pdr = props_library_dir(region_id, out_root)
        w.rail.export_textures((Path(_pdr).parent / "textures") if _pdr else (PR.ART / "textures"))
    if w.water is not None:            # ADR 0213: water_reeds.png beside the region's generated textures
        _pd = props_library_dir(region_id, out_root)
        w.water.export_textures((Path(_pd).parent / "textures") if _pd else (PR.ART / "textures"))
    if getattr(w, "verge_flora", False):     # ADR 0324: verge_tufts.png, same place
        from streetscape import verge_flora as VF
        _pd = props_library_dir(region_id, out_root)
        VF.export_textures((Path(_pd).parent / "textures") if _pd else (PR.ART / "textures"))
    # hero assets (art-source/world/landmarks), frame estimate: viaduct segments (ADR 0067), hero buildings (ADR 0070),
    # hero depot halls (ADR 0071)
    props_meta = {**props_meta, **hero_tris, **st.get("hero_tris", {})}
    chunks_meta = []
    if st.get("carriage") is not None:    # ADR 0347: carriageway polygon the clearance regression test reads
        import shapely
        out_root.mkdir(parents=True, exist_ok=True)
        (out_root / "road_carriage.wkt").write_text(shapely.simplify(st["carriage"], 0.03).wkt, encoding="utf-8", newline="\n")
    for key in sorted(terrain):
        ci, cj = key
        edge_mask = EL.chunk_mask(edge_normals, ci, cj, int(bounds["width_m"]) // CH.CHUNK_M)
        edge_extra = {"shared_terrain_edges": edge_mask} if edge_mask else {}
        glb = GLB(glb_materials(w.region))
        tri = {}
        for li, prims in sorted(terrain[key].items()):
            glb.add_mesh(f"terrain_lod{li}", prims, {"lod": li, "spacing_m": CH.LODS[li], **edge_extra})
            tri[f"terrain_lod{li}"] = int(sum(len(p["T"]) for p in prims))
        layers = roads.get(key, {})
        for layer, node in NODES:
            prims = layers.get(layer, [])
            if prims:
                glb.add_mesh(node, prims, {"layer": layer, "collision": layer == "collision"})
                tri[node] = int(sum(len(p["T"]) for p in prims))
        if layers.get("plots"):
            tri["plots_low"] = int(sum(len(p["T"]) for p in layers.get("plots_low", [])))
        if layers.get("banks"):
            tri["banks_low"] = int(sum(len(p["T"]) for p in layers.get("banks_low", [])))
        cells = sorted((cid, c) for cid, c in st["forest_hlod"].items() if c["chunk"] == key)
        cell_meta = []
        for cid, c in cells:
            ex = {"layer": "forest_hlod", "cell": cid, "bbox_local_m": c["bbox"], "trees": c["trees"],
                  "switch_m": {p_: pol["forest_hlod_m"] for p_, pol in LOD_POLICY.items()}}
            glb.add_mesh(f"forest_hlod_{cid}", c["prims"], ex)
            cell_meta.append({"id": cid, "bbox_local_m": c["bbox"], "tris": c["tris"], "trees": c["trees"],
                              "mix": c["mix"]})
        if cells:
            tri["forest_hlod"] = int(sum(c["tris"] for _, c in cells))
        data = glb.bytes({"region": region_id, "chunk": [ci, cj], "axes": GLTF_AXES})
        fn = f"chunk_{ci}_{cj}.glb"
        (out_root / fn).write_bytes(data)
        # Low/Medium variant: no 1 m terrain LOD, no detailed buildings (LOD1 prisms only)
        glb_lo = GLB(glb_materials(w.region), compact=True)
        for li, prims in sorted(terrain[key].items()):
            if li >= 1:
                glb_lo.add_mesh(f"terrain_lod{li}", prims, {"lod": li, "spacing_m": CH.LODS[li], **edge_extra})
        for layer, node in NODES:
            prims = layers.get({"plots": "plots_low", "banks": "banks_low"}.get(layer, layer), [])
            if prims and layer not in LOW_EXCLUDE:
                glb_lo.add_mesh(node, prims, {"layer": layer, "collision": layer == "collision"})
        for cid, c in cells:
            glb_lo.add_mesh(f"forest_hlod_{cid}", c["prims"], {"layer": "forest_hlod", "cell": cid,
                                                               "bbox_local_m": c["bbox"], "trees": c["trees"],
                                                               "switch_m": {p_: pol["forest_hlod_m"]
                                                                            for p_, pol in LOD_POLICY.items()}})
        data_lo = glb_lo.bytes({"region": region_id, "chunk": [ci, cj], "axes": GLTF_AXES, "variant": "low"})
        fn_lo = f"chunk_{ci}_{cj}.low.glb"
        (out_root / fn_lo).write_bytes(data_lo)
        allz = [p["V"][:, 2] for p in terrain[key][0]] + [p["V"][:, 2] for L in layers.values() for p in L]
        zz = np.concatenate(allz)
        inst = inst_by_chunk.get(key, [])
        ifn = f"instances_{ci}_{cj}.json"
        itext = json.dumps({"chunk": [ci, cj], "frame": "local E,N,U; yaw about U, rotates prototype +y",
                            "instances": inst}, sort_keys=True, separators=(",", ":"), ensure_ascii=False)
        (out_root / ifn).write_text(itext, encoding="utf-8", newline="\n")
        chunks_meta.append({
            "id": f"{ci}_{cj}", "file": f"Data/raw/derived/{region_id}/world/{fn}", "bytes": len(data),
            "sha256": sha(data),
            "bounds_local_m": {"e_min": e0 + ci * CH.CHUNK_M, "e_max": e0 + (ci + 1) * CH.CHUNK_M,
                               "n_min": n0 - (cj + 1) * CH.CHUNK_M, "n_max": n0 - cj * CH.CHUNK_M,
                               "z_min_evrf2007": r(zz.min(), 2), "z_max_evrf2007": r(zz.max(), 2)},
            "triangles": tri,
            "forest_cells": cell_meta,
            "materials": sorted({p["mat"] for L in layers.values() for p in L} | {"terrain_grass"}),
            "instances": {"file": f"Data/raw/derived/{region_id}/world/{ifn}", "count": len(inst),
                          "sha256": sha(itext.encode("utf-8"))},
            "low": {"file": f"Data/raw/derived/{region_id}/world/{fn_lo}", "bytes": len(data_lo),
                    "sha256": sha(data_lo)},
        })
    log("exported", len(chunks_meta), "GLB,", sum(c["bytes"] for c in chunks_meta) // 2**20, "MiB (High), ",
        sum(c["low"]["bytes"] for c in chunks_meta) // 2**20, "MiB (Low)")
    if route_graph and refresh_restrictions:
        from navgraph import build_route_graph as BRG
        BRG.main(["--region", region_id, "--refresh-restrictions", "--restrictions-only"])
        log("turn restrictions: refreshed from OSM PBF -> Data/Regions/<region>/turn_restrictions.json")
    _route_graph_step(region_id, route_graph, log)   # ADR 0150 / M27: after the road export

    gen = pipeline.REGIONS / region_id / "generated"
    srcs = {}
    for k in ("roads.graph.json", "terrain.json", "overrides.yaml", "generated/osm_context.json",
              "overrides.ortho_lanes.json"):          # ADR 0301 (None = no file)
        p = pipeline.REGIONS / region_id / k
        srcs[k] = sha256_text_lf(p) if p.exists() else None
    p = pipeline.REGIONS / region_id / "overrides.ortho_sidewalks.json"     # ADR 0349: key only where the file exists,
    if p.exists():                                                         # so the manifests of other tiles do not change
        srcs["overrides.ortho_sidewalks.json"] = sha256_text_lf(p)
    tm = json.loads((pipeline.REGIONS / region_id / "terrain.json").read_text(encoding="utf-8"))
    srcs["heightmap.r16 (Data/raw)"] = tm["sha256_r16"]
    manifest = {
        "schema": "truck-sim-pl/world-manifest/1", "region": region_id, "generator": GENERATOR_VERSION,
        "origin_epsg2180": {"x": w.origin[0], "y": w.origin[1]},
        "units": "metres; local E = x - origin.x, N = y - origin.y; heights absolute PL-EVRF2007-NH",
        "gltf_axes": GLTF_AXES,
        "chunk_size_m": CH.CHUNK_M,
        "terrain_lods": [{"lod": i, "spacing_m": s, "suggested_switch_m": [0, 120, 300, 700][i]}
                         for i, s in enumerate(CH.LODS)],
        "nodes": {"terrain_lod<k>": "terrain LODs (with skirts); COLOR_0 = ground masks (R dist to road/20 m, "
                                    "G forest floor, B unmown, A bare soil)",
                  "road": "ground-level road surfaces: carriageways, junction patches, kerbs, sidewalks; "
                          "TEXCOORD_1 = (lane coordinate, distance to carriageway edge m)",
                  "bridge": "bridge decks, soffits, parapets, abutments, piers (low confidence)",
                  "markings": "horizontal markings decal mesh (lift %.3f m, use depth offset)" % S.MARKING_LIFT,
                  "paved": "yards, parking lots, dock aprons, set-back paths + edging; TEXCOORD_1 = (distance to "
                           "the area edge m, distance to a building wall m)",
                  "buildings": "LOD0 buildings with openings, docks, roofs",
                  "buildings_lod1": "LOD1 prisms with the same wall materials",
                  "furniture": "linear furniture: fences, guard rails, noise barriers, retaining walls",
                  "wires": "power-line conductors as thin ribbons: TEXCOORD_0 = (side -1/+1, physical half width m), "
                           "COLOR_0 = tangent * 0.5 + 0.5; the engine re-expands them towards the camera to >= 1 px",
                  "forest_hlod_<i>_<j>": "forest HLOD cell (64 m): canopy + alpha-tested edge walls; draw it instead "
                                         "of the trees with instance field fc = <i>_<j> when the cell bbox is farther "
                                         "than lod_policy.<profile>.forest_hlod_m; textures: material extras "
                                         "texture_ref (art-source/world/vegetation/forest_*.png)",
                  "road_collision": "collision: smooth road surfaces (4 m stations, no flanges), paved areas, "
                                    "LOD1 buildings, fences/rails/walls; one primitive per surface material"},
        "instances": "Data/raw/derived/<id>/world/instances_<ci>_<cj>.json: point instances {p: prototype, e, n, z, "
                     "yaw [, sz scale z][, h/v/lean/ground_base_extend_m for trees]} of art-source/world/props/street_props.glb and "
                     "art-source/world/vegetation/trees.glb (+ trees_lod2.glb impostors)",
        "lod_policy": LOD_POLICY,
        "landmark_prototypes": landmark_prototypes(
            st["report"].get("hero_buildings", {}).get("applied", []),
            st["report"].get("hero_depots", {}).get("applied", []),
            w.stats["hero_bridges"]["applied"],
        ),
        "materials": MATERIALS if w.water is None else {**MATERIALS, **region_water_materials(w.region)},
        "chunks": chunks_meta, "sources_sha256": srcs,
        **({"terrain_seam_plan_sha256": terrain_seam_sha} if terrain_seam_plan is not None else {}),
        "overrides_applied": w.net.overrides_applied, "overrides_stale": w.net.overrides_stale,
    }
    if lighting_sha is not None:
        manifest["terrain_lighting_plan_sha256"] = lighting_sha
    if "median_sward" in w.stats:
        manifest["median_sward"] = w.stats["median_sward"]
        if w.stats["median_sward"]["verge_vertices"]:
            manifest["materials"] = {**manifest["materials"],
                                     "verge_grass": {**MATERIALS["verge_grass"], "facade_tint": True}}
    if mixed_sidewalks:
        manifest["materials"] = {**manifest["materials"],
                                 "sidewalk_paving": {**MATERIALS["sidewalk_paving"], "mixed_sidewalks": True},
                                 "curb_concrete": {**MATERIALS["curb_concrete"], "town_kerb": True, "set_tile": True}}
    if w.water is not None:
        srcs["generated/water_sources.json"] = sha256_text_lf(WT.sources_path(region_id))
        manifest["nodes"]["water"] = ("water sheet (ADR 0210): flat surface at the measured water level; UV0 = local "
                                      "metres (E, N); COLOR_0 = (shore distance / 8 m, depth / 1.5 m, flow E, flow N "
                                      "as 0.5 + 0.5 x unit vector)")
        manifest["water"] = {k: v for k, v in w.water.report.items() if k in ("carve", "sheet", "water_nodes", "banks", "seams")}
        if w.water.report.get("banks"):
            manifest["nodes"]["banks"] = ("reed / tall-herb belt on the banks (ADR 0213): alpha-clip ribbons along the shore "
                                          "(material water_reeds, Kamion/World PlotKit, COLOR_0 = foliage normal); the "
                                          "Low GLB carries the banks_low variant (fewer rows, 4 m segments)")
            srcs["water_banks.json"] = sha256_text_lf(pipeline.REGIONS / region_id / "water_banks.json")
        write_json(gen / "water_qa.json", {"schema": "truck-sim-pl/water-qa/1", "region": region_id,
                                           **w.water.report})
    if getattr(w, "verge_flora", False):     # ADR 0324
        from streetscape import verge_flora as VF
        manifest["materials"] = {**manifest["materials"], **VF.MATERIALS}
        manifest["nodes"].setdefault("banks", "roadside grass cards of kerbless road sides (ADR 0324, material "
                                              "verge_tufts, Kamion/World PlotKit, COLOR_0 = foliage normal); High GLB only")
        manifest["verge_flora"] = w.stats.get("verge_flora")
        if w.stats.get("field_crops"):      # ADR 0334 r3
            manifest["field_crops"] = w.stats["field_crops"]
    if region_id == "knyszyn":
        # D95: photo 9, fresh pale blocks with readable joints. Visual WORKING_VALUE;
        # keep the mountable 4 cm lip and every collision vertex from D94 unchanged.
        apron = dict(manifest["materials"]["apron_paving_light"])
        apron["color"] = [0.35, 0.35, 0.34]
        apron["ground_grime"] = {**apron["ground_grime"], "joint_dirt": 0.6}
        manifest["materials"] = {**manifest["materials"], "apron_paving_light": apron}

    if w.rail is not None:
        manifest["materials"] = {**manifest["materials"], **RL.RAIL_MATERIALS}
        srcs["generated/rail_sources.json"] = sha256_text_lf(RL.sources_path(region_id))
        for k, what in (("rail_lod0", "ballast + sleepers + rails (5 m stations)"),
                        ("rail_lod1", "ballast + rails (10 m stations), sleepers painted in the rail_bed tile"),
                        ("rail_lod2", "flat bed band (20 m stations), sleepers and rails painted in the tile")):
            manifest["nodes"][k] = (f"railway track bed (ADR 0217) {k[-4:]}: {what}; bed UV0 = (0.5 + lateral m / "
                                    f"{RL.RT.TEX_W_M} m from the track axis, along m / {RL.TILE_M} m); "
                                    "High GLB carries LoD0-2, Low GLB LoD1-2")
        manifest["nodes"]["rail_crossing"] = ("level-crossing panels at road height + %.3f m (ADR 0217); "
                                              "UV0 = local metres" % RL.PANEL_LIFT)
        manifest["rail"] = {"triangles": w.rail.report["triangles"], "track_km": w.rail.report["track_km"],
                            "crossings": len(w.rail.crossings), "markers": "generated/rail.json",
                            "conform": w.rail.report.get("conform"), "bed_qa": w.rail.report.get("bed_qa")}
        if w.rail.pedestrian_overrides:
            manifest["rail"]["pedestrian_crossings"] = len(w.rail.report.get("pedestrian_crossings", []))
        write_json(gen / "rail.json", w.rail.out_json(region_id))
    write_json(gen / "world_manifest.json", manifest)
    qa = qa_report(w, mk_report, mask)
    write_json(gen / "roads_qa.json", qa)
    cams = cameras(region_id, w)
    if region_id != SHARED_LIBRARY_REGION:
        from roads.control_camera_clearance import Clearance, camera_chunk, place

        def camera_geometry(i, j):
            layers = roads.get((i, j), {})
            meshes = ((layer, p["V"], p["T"]) for layer, prims in layers.items() for p in prims)
            return camera_chunk(meshes, inst_by_chunk.get((i, j), ()))

        bb = w.region["bbox"]
        bounds = np.array([[bb["xmin"], bb["ymin"]], [bb["xmax"], bb["ymax"]]]) - w.origin
        cams = place(cams, pipeline.effective_graph(region_id), w.origin, Clearance(bounds, zc, camera_geometry))
        unresolved = [c["id"] for c in cams if "unresolved" in c.get("clearance", {})]
        if unresolved:
            log("WARNING: unresolved VQA camera clearance:", ", ".join(unresolved))
    write_json(gen / "control_cameras.json", {"schema": "truck-sim-pl/control-cameras/1", "region": region_id,
                                              "frame": "local E,N,U (U absolute EVRF2007)", "cameras": cams})
    budget = mesh_budget(chunks_meta, inst_by_chunk, props_meta, cams)
    write_json(gen / "streetscape_qa.json", {"schema": "truck-sim-pl/streetscape-qa/1", "region": region_id,
                                             **st["report"], "hero_bridges": w.stats["hero_bridges"],
                                             "mesh_budget": budget})
    walls = CF.terrain_walls(w.buf.parts, zc, w.hf, mask=mask)
    log("terrain walls > %.2f m:" % walls["thresh_m"], walls["count"], "max", walls["max_m"])
    write_json(gen / "terrain_walls_qa.json", walls)
    from roads import consistency as CQ
    cq = CQ.check(w, st["instances"], region_id, pipeline)
    log("road consistency:", cq["count"], cq["by_kind"], "on route", cq["on_route"])
    write_json(gen / "road_consistency_qa.json", cq)
    if os.environ.get("WORLDGEN_DUMP_WALLS"):     # debug: ground parts + conformed terrain for offline wall analysis
        import pickle
        keep = [(p.layer, p.mat, p.src, p.V, p.T) for p in w.buf.parts if p.layer in ("road", "paved")]
        with open(os.environ["WORLDGEN_DUMP_WALLS"], "wb") as fh:
            pickle.dump({"parts": keep, "zc": zc, "mask": mask, "x0": w.hf.x0, "y1": w.hf.y1}, fh)
    np.save(out_root / "terrain_conformed.npy", zc.astype(np.float32))
    from streetscape import far_field as FF
    ff_qa = FF.build_far_field(region_id, out_root=out_root)
    manifest["far_field"] = ff_qa["tiers"]
    write_json(gen / "world_manifest.json", manifest)
    log("far_field:", {k: v["total_triangles"] for k, v in ff_qa["tiers"].items()})
    log("done")
    return w, manifest, qa


# --------------------------------------------------------------------------------------------
# LOD policy (WORKING_VALUE until measured on the Samsung A16 / Mali-G57 MC2, docs/06 §6):
#   High: terrain LOD0 < 330 m, LOD1 < 600 m, LOD2 beyond; buildings LOD0 < 700 m; trees LOD0 < 35 m,
#         LOD1 < 80 m, impostor < 1500 m; forest stands (trees with "fc") are replaced by their forest HLOD
#         cell when the cell bbox is > 120 m away (v3.1); props LOD0 < 120 m, LOD1 < 650 m.
#   Low : terrain LOD1 < 330 m, LOD2 < 600 m, LOD3 beyond; buildings LOD1; trees LOD1 < 35 m, impostor < 400 m,
#         culled beyond; forest HLOD 70-1000 m, culled beyond; linear furniture < 400 m.
#   Point props (ADR 0041 v4): the estimate mirrors InstanceImporter.Policy (instance_ends below) x the tier lodBias
#         (High 1.5, Low 0.5) exactly. The earlier blanket rule "props LOD0 < 120 m, LOD1 < 650 m" (High) predated the
#         per-family policy and counted bins / pallets / trailers that the engine culls at 45-180 m.
#   Vehicles (car_ / van_ / tractor_ / trailer_, REVIEW r6 W-N6): LOD switches x lodBias, cull FIXED at
#         VEHICLE_CULL_M on every tier, so Low shows the same vehicles as High (LOD2 / LOD1 instead of a cull).
# v3 had trees LOD0 < 80 m / LOD1 < 250 m and no forest HLOD (DK8 forest frame 8.2 M triangles on High).
VEHICLE_CULL_M = 300.0     # m, all tiers (WORKING_VALUE: a 4.4 m car is ~17 px long there on a 1080 p phone)
VEHICLE_PREFIX = ("car_", "van_", "tractor_", "trailer_")
# LOD0 floor of vehicles on every tier (ADR 0041 r8, REVIEW r7 N-14; WorldInstances.VehicleLod0MinM): Low drew the
# cars 8-12 m beside the route as LOD1. LOD0 ends at max(policy x lodBias, this).
VEHICLE_LOD0_MIN_M = 16.0


def landmark_prototypes(buildings, depots, bridges):
    """The importer uses these records to validate GLBs before replacing tile assets."""
    out = {}
    for entry in [*buildings, *depots, *bridges]:
        asset = entry["asset"]
        tris_count = len(entry["tris"])
        lod_count = entry.get("lod_nodes", tris_count)
        assert lod_count == tris_count, f"{asset}: lod_nodes={lod_count}, len(tris)={tris_count}"
        prototypes = entry["prototypes"] if "prototypes" in entry else [entry["prototype"]]
        for name in prototypes:
            out[name] = {"file": f"{asset}/{asset}.glb", "sha256": entry["glb_sha256"],
                         "lod_count": lod_count}
    return out


def validate_bridge_owners(heroes, trusses, beams):
    """Reject competing structural replacements before supports or authored spans are emitted."""
    owners = {}
    claims = [(c.id, h["override"]["id"]) for h in heroes for c in h["chains"]]
    claims.extend((chain, override["id"]) for chain, override in trusses.items())
    claims.extend((chain, override["id"]) for chain, (override, _) in beams.items())
    for chain, override_id in claims:
        if chain in owners:
            raise ValueError(f"bridge chain {chain}: competing replacements {owners[chain]} and {override_id}")
        owners[chain] = override_id


# LODs at lodBias 1 and shadow masks shared with InstanceImporter.
HERO_LOD_POLICY = json.loads((REPO / "art-source/world/landmarks/lod_policy.json").read_text(encoding="utf-8"))


def instance_ends(proto, nlods):
    """(LOD end distances at lodBias 1, fixed_cull) of a non-tree prototype: a copy of InstanceImporter.Policy
    (game/Assets/_Project/World/Import/InstanceImporter.cs) incl. its LOD-count reduction. Keep the two in sync."""
    if proto.startswith("fab_"):
        e = [12.0, 30.0, 65.0]
    elif proto.startswith("lamp_"):
        e = [60.0, 400.0]
    elif proto in ("pylon", "power_pole"):
        e = [80.0, 1500.0]
    elif proto.startswith(("sign_gantry_", "sign_cantilever_")):      # ADR 0127
        e = [100.0, 800.0]
    elif proto.startswith("board_OB_"):
        e = [50.0, 800.0]
    elif proto.startswith(("plate_", "board_", "sign_", "signal_")):
        e = [50.0, 250.0]
    elif proto.startswith(tuple(HERO_LOD_POLICY)):
        e = next(policy["ends_m"] for prefix, policy in HERO_LOD_POLICY.items() if proto.startswith(prefix))
    elif proto.startswith("bus_shelter") or proto.endswith("_gate"):      # ADR 0162: BKM 5 / 7 / 9 m, black
        e = [60.0, 300.0]
    elif proto.startswith("landmark_"):
        e = [650.0, 20000.0]
    elif proto.startswith(("car_", "van_")):
        e = [25.0, 85.0, VEHICLE_CULL_M]
    elif proto.startswith(("tractor_", "trailer_")):
        e = [40.0, VEHICLE_CULL_M]
    elif proto.startswith("bale_"):                   # ADR 0346: rural field bales (High: 52.5 / 510 m; Low: 17.5 / 170 m)
        e = [35.0, 340.0]
    else:
        e = [30.0, 120.0]
    if len(e) > nlods:
        e = [e[0]] + e[len(e) - nlods + 1:]
    return e[:nlods], proto.startswith(VEHICLE_PREFIX)


def instance_rule(proto, nlods, bias):
    """[[end m, tris key]] of a non-tree prototype on a tier with this lodBias (WorldInstances.LodAt)."""
    e, fixed = instance_ends(proto, nlods)
    n = len(e)
    rule = [[x * (1.0 if (fixed and k == n - 1) else bias), f"tris_lod{k}"] for k, x in enumerate(e)]
    if fixed and n > 1:
        rule[0][0] = max(rule[0][0], VEHICLE_LOD0_MIN_M)
    return rule


LOD_POLICY = {
    "High": {"terrain": [[330, 0], [600, 1], [1e9, 2]], "bld": 700,
             "tree": [[35, "tris_lod0"], [80, "tris_lod1"], [1500, "tris_lod2"]],
             "forest_hlod_m": 120, "forest_hlod_cull_m": 1e9,
             "lod_bias": 1.5, "furn": 1e9},
    "Low": {"terrain": [[330, 1], [600, 2], [1e9, 3]], "bld": 0,
            "tree": [[35, "tris_lod1"], [400, "tris_lod2"]], "forest_hlod_m": 70, "forest_hlod_cull_m": 1000,
            "lod_bias": 0.5, "furn": 400},
}


def _src_tally(parts, half):
    """Diagnostics (ADR 0221): with KAMION_SRC_TALLY=<file.json> write triangles per chunk and per
    `layer|material|source class` of the road layers (road, bridge, markings, paved), so a budget regression can be
    attributed to the generator stage that caused it. No effect on the build output."""
    import os
    import re
    dst = os.environ.get("KAMION_SRC_TALLY")
    if not dst:
        return
    out = {}
    for p in parts:
        if p.layer not in ("road", "bridge", "markings", "paved"):
            continue
        src = p.src or ""
        if "@" in src:
            cls = src.split("@", 1)[0]
        else:
            m = re.search(r":([a-z_]+)$", src)
            cls = m.group(1) if m else re.sub(r"[0-9a-fA-F-]{6,}|\d+", "#", src)[:24]
        c = p.V[p.T].mean(axis=1)
        ci, cj = chunk_of(c[:, 0], c[:, 1], half)
        for a, b in zip(ci.tolist(), cj.tolist()):
            d = out.setdefault(f"{int(a)}_{int(b)}", {})
            k = f"{p.layer}|{p.mat}|{cls}"
            d[k] = d.get(k, 0) + 1
    Path(dst).write_text(json.dumps(out, sort_keys=True, indent=0), encoding="utf-8")


def _bbox_dist(b, p):
    dx = max(b[0] - p[0], 0.0, p[0] - b[2])
    dy = max(b[1] - p[1], 0.0, p[1] - b[3])
    return math.hypot(dx, dy)


def mesh_budget(chunks_meta, inst_by_chunk, props_meta, cams):
    """Static triangles/materials per chunk + per-camera frame estimate (120 deg wedge around the view) with a
    breakdown by category (terrain, roads = road + bridge + markings + paved, furniture, buildings, trees per
    LOD, forest HLOD, props)."""
    props_meta = {**props_meta, **FD.prototype_stats()}
    tp = REPO / "art-source" / "world" / "vegetation" / "trees_meta.json"
    trees = json.loads(tp.read_text(encoding="utf-8"))["trees"] if tp.exists() else {}

    def itris(it, key):
        if it["p"].startswith("tree_"):
            m = trees.get(f"{it['p']}_{it.get('v', 0)}")
            return m.get(key, 0) if m else 0
        m = props_meta.get(it["p"]) or {}
        return m.get(key, m.get("tris_lod1", 0))

    per_chunk = []
    for ch in chunks_meta:
        t = ch["triangles"]
        stat0 = sum(t.get(k, 0) for k in ("road", "bridge", "markings", "paved", "plot_ground", "furniture", "wires"))
        stat = stat0 + t.get("plots", 0)
        ci, cj = (int(x) for x in ch["id"].split("_"))
        inst = inst_by_chunk.get((ci, cj), [])
        per_chunk.append({"chunk": ch["id"], "materials": len(ch["materials"]),
                          "tris_high_static": stat + t.get("terrain_lod0", 0) + t.get("buildings", 0),
                          "tris_low_static": stat0 + t.get("plots_low", t.get("plots", 0)) + t.get("terrain_lod1", 0) + t.get("buildings_lod1", 0),
                          "tris_forest_hlod": t.get("forest_hlod", 0),
                          "instances": len(inst), "trees": sum(1 for i in inst if i["p"].startswith("tree_"))})
    frames = []
    for cam in cams:
        if cam["type"] != "persp":
            continue
        pos = np.array(cam["pos"][:2])
        look = np.array(cam["look_at"][:2]) - pos
        look /= max(np.linalg.norm(look), 1e-9)
        res = {"camera": cam["id"]}
        for prof, pol in LOD_POLICY.items():
            cat = {}

            def add(k, v):
                cat[k] = cat.get(k, 0) + int(v)
            mats = set()
            for ch in chunks_meta:
                b = ch["bounds_local_m"]
                c = np.array([(b["e_min"] + b["e_max"]) / 2, (b["n_min"] + b["n_max"]) / 2])
                d = float(np.linalg.norm(c - pos))
                if d > 1600 or (d > 200 and float(np.dot((c - pos) / d, look)) < 0.5):
                    continue
                t = ch["triangles"]
                lod = next(l for lim, l in pol["terrain"] if d < lim)
                add("terrain", t.get(f"terrain_lod{lod}", 0))
                add("roads", sum(t.get(k, 0) for k in ("road", "bridge", "markings", "paved")))
                if t.get("water"):            # ADR 0210 (key only in regions with water)
                    add("water", t["water"])
                if t.get("banks"):            # ADR 0213: reed belt, chunk LOD0 / LOD1 (~ the furniture range)
                    add("water", (t["banks"] if prof == "High" else t.get("banks_low", 0)) if d < 500 else 0)
                add("furniture", (t.get("furniture", 0) + (t.get("plots", 0) if prof == "High" else t.get("plots_low", t.get("plots", 0)))
                                  + t.get("wires", 0)) if d < pol["furn"] else 0)
                add("buildings", t.get("buildings", 0) if d < pol["bld"] else t.get("buildings_lod1", 0))
                mats |= set(ch["materials"])
                far_cells = set()
                for fc in ch.get("forest_cells", []):
                    dfc = _bbox_dist(fc["bbox_local_m"], pos)
                    if dfc > pol["forest_hlod_m"]:
                        far_cells.add(fc["id"])
                        if dfc < pol["forest_hlod_cull_m"]:
                            add("forest_hlod", fc["tris"])
                ci, cj = (int(x) for x in ch["id"].split("_"))
                for it in inst_by_chunk.get((ci, cj), []):
                    if it.get("fc") in far_cells:
                        continue
                    di = math.hypot(it["e"] - pos[0], it["n"] - pos[1])
                    if di > 200 and float(np.dot((np.array([it["e"], it["n"]]) - pos) / di, look)) < 0.5:
                        continue
                    is_tree = it["p"].startswith("tree_")
                    if is_tree:
                        rule = pol["tree"]
                    else:
                        pm = props_meta.get(it["p"]) or {}
                        rule = instance_rule(it["p"], 3 if "tris_lod2" in pm else 2, pol["lod_bias"])
                    key = next((k for lim, k in rule if di < lim), None)
                    if key:
                        add(("trees_" + key[5:]) if is_tree else "props", itris(it, key))
            res[f"tris_{prof.lower()}"] = int(sum(cat.values()))
            res[f"by_category_{prof.lower()}"] = dict(sorted(cat.items()))
            res[f"materials_{prof.lower()}"] = len(mats)
        frames.append(res)
    return {"lod_policy": LOD_POLICY, "per_chunk": per_chunk, "frame_estimate": frames,
            "note": "frame estimate = chunks/instances within 1.6 km in a 120 deg wedge (everything within 200 m), "
                    "no occlusion culling; forest HLOD cells beyond forest_hlod_m replace their trees; "
                    "docs/06 par. 6 hypotheses: Low <= 400-600 k tris, High <= 1.5-2 M"}


def budget_from_disk(region_id: str, out_root: Path | None = None):
    """Recompute the mesh budget from the exported manifest + instance files (after a LOD policy change)."""
    gen = pipeline.REGIONS / region_id / "generated"
    man = json.loads((gen / "world_manifest.json").read_text(encoding="utf-8"))
    cams = json.loads((gen / "control_cameras.json").read_text(encoding="utf-8"))["cameras"]
    pm = json.loads(props_meta_path(region_id, out_root).read_text(encoding="utf-8"))["prototypes"]
    inst = {}
    for ch in man["chunks"]:
        ci, cj = (int(x) for x in ch["id"].split("_"))
        p = (out_root / Path(ch["instances"]["file"]).name) if out_root else REPO / ch["instances"]["file"]
        inst[(ci, cj)] = json.loads(p.read_text(encoding="utf-8"))["instances"]
    return mesh_budget(man["chunks"], inst, pm, cams)


def qa_report(w, mk_report, mask):
    from roads.geom import Polyline
    net = w.net
    chains = []
    dev_all = []
    for c in net.chains:
        if c.meta.get("absorbed"):
            continue
        raw = Polyline(c.raw)
        k = max(1, len(c.line.p) // 200)
        ctr = c.line.p if c.meta.get("center_offset") is None or len(c.meta["center_offset"]) != len(c.line.p)             else c.line.p - c.line.n * c.meta["center_offset"][:, None]     # authored placement is not a deviation
        dev = [abs(raw.project(p)[1]) for p in ctr[::k]]
        dev_all += dev
        secs = [net.sec_list[i] for i in np.unique(c.sec_idx)]
        st = w.profiles["chains"][c.id]
        chains.append({
            "id": c.id, "length_m": r(c.length, 1), "highway": sorted({s.highway for s in secs}),
            "width_m": sorted({s.width for s in secs}), "width_src": sorted({s.width_src for s in secs}),
            "lanes": sorted({s.lanes for s in secs}), "max_grade": st["max_grade"],
            "grade_limit": st["grade_limit_difficult"], "profile_rms_vs_nmt_m": st["rms_vs_nmt_m"],
            "bridge_m": st["bridge_m"], "axis_smoothing_dev_max_m": r(max(dev), 2),
            "sidewalk_frac": r(np.mean([c.side[sd]["w"].mean() > 0.5 for sd in "LR"]), 2),
            "overrides": sorted({s.provenance.get("authored_override") for s in secs} - {None}),
        })
    dev_all = np.array(dev_all)
    pstats = w.stats["patch"]
    over = [c for c in chains if c["max_grade"] > c["grade_limit"]]
    return {
        "schema": "truck-sim-pl/roads-qa/1", "region": w.region["id"],
        "summary": {
            "chains": len(chains), "junctions": len(w.junctions),
            "junction_patches": {k: v for k, v in pstats.items() if not k.endswith("_ids")},
            "junctions_repaired": pstats.get("repaired_ids", []),
            "junctions_earclip": pstats.get("earclip_ids", []),
            "roundabout_junctions": sum(1 for j in w.junctions if j.roundabout),
            "signalised_junctions": sum(1 for j in w.junctions if j.signalized),
            "emergency_signal_junctions": sorted(j.id for j in w.junctions if getattr(j, "emergency_signals", False)),
            "grade_over_limit": [c["id"] for c in over],
            "axis_smoothing_deviation_m": {"p50": r(np.percentile(dev_all, 50), 3),
                                           "p95": r(np.percentile(dev_all, 95), 3),
                                           "max": r(dev_all.max(), 3)},
            "footprint_nodes": int(mask.sum()),
            "nmt_nodes_replaced_under_decks": w.stats.get("nmt_replaced_under_decks", 0),
            "markings": mk_report.get("markings", {}),
            "markings_overlap_removed_tris": mk_report.get("overlap_removed_tris", 0),
            "decals": mk_report.get("decals", {}),
            "crossings_snapped": mk_report.get("crossings_snapped", 0),
            "crossings_merged": mk_report.get("crossings_merged", 0),
            "crossings_p11": mk_report.get("crossings_p11", 0),
            "through_lines": mk_report.get("through_lines", {}),
            "painted_zones": mk_report.get("painted_zones", []),
            "gore_p21": mk_report.get("gore_p21", {}),                     # ADR 0293
            "authored_paint": mk_report.get("authored_paint", []),          # ADR 0095
            "paint_clear_tris": mk_report.get("paint_clear_tris", {}),
            "paint_erased_in_zones_tris": mk_report.get("paint_erased_in_zones_tris", 0),
            "crossings_skipped": mk_report.get("crossings_skipped", []),
            "crossings_in_junction": mk_report.get("crossings_in_junction", []),
            "bridges": w.bridges,
            "walled_ramps": w.profiles.get("walled_ramps", []),
            "profile_ties": w.profiles.get("profile_ties", []),          # ADR 0146
            "median_fills": w.stats.get("median_fills", []),
            "clearance_by_class_m": S.CLEARANCE_BY_CLASS,
            "fork_tapers": w.stats.get("fork_tapers", []),
            "fork_abreast": w.stats.get("fork_abreast", []),
            "seam_tapers": w.stats.get("seam_tapers", []),             # ADR 0275
            "bridge_seams": w.stats.get("bridge_seams", []),
            "seam_shoulders": w.stats.get("seam_shoulders", {}),
            "sides_on_carriageway_culled": w.stats.get("sides_on_carriageway_culled", {}),
            # review s23 D18 P1: `built` / `notes` of every compact roundabout (ADR 0218 5c, 0274) - a silent failure of
            # the centre island or of the outline must show in the QA file, not only in a render
            "compact_roundabouts": w.stats.get("compact_roundabouts", []),
            "verge_strips": w.stats.get("verge_strips", {}),
            "fork_shifts": w.stats.get("fork_shifts", []),
            "gores": w.stats.get("gores", {}),
            "overrides_applied": net.overrides_applied, "overrides_stale": net.overrides_stale,
            "low_confidence": [
                "bridge deck heights interpolated between abutments (NMT = ground under deck); piers by rule",
                "sidewalks inferred from parallel OSM footways (≤ 1.4 m from the sidewalk centre line)",
                "kerb returns: WORKING_VALUE radii by class (standards.CURB_RADIUS)",
                "carriageway width: BDOT10k clamped to PTB2022 §17 ranges, else class standard",
            ],
        },
        "junction_notes": {j.id: j.notes for j in w.junctions if j.notes},
        "chains": chains,
    }


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--region", required=True)
    lighting_mode = ap.add_mutually_exclusive_group()
    lighting_mode.add_argument("--terrain-lighting-snapshot", type=Path,
                               help="collect final terrain edge strips and exit before exporting products")
    lighting_mode.add_argument("--terrain-lighting-plan", type=Path,
                               help="export terrain normals from a shared batch plan")
    context_mode = ap.add_mutually_exclusive_group()
    context_mode.add_argument("--context", action="store_true", help="re-extract generated/osm_context.json first")
    context_mode.add_argument("--context-only", action="store_true", help="refresh context and exit before building meshes")
    ap.add_argument("--check-route", action="store_true", help="check start/via/end connectivity and exit")
    ap.add_argument("--budget-only", action="store_true",
                    help="recompute mesh_budget in streetscape_qa.json from the exported files (no rebuild)")
    ap.add_argument("--no-route-graph", action="store_true",
                    help="skip the GPS routing-graph rebuild (KRTG, ADR 0150) after the road export")
    ap.add_argument("--refresh-restrictions", action="store_true",
                    help="refresh Data/Regions/<id>/turn_restrictions.json from OSM PBF before building KRTG")
    seam_mode = ap.add_mutually_exclusive_group()
    seam_mode.add_argument("--terrain-seam-snapshot", type=Path,
                           help="write final terrain LOD edge samples and exit before exporting world products")
    seam_mode.add_argument("--terrain-seam-plan", type=Path,
                           help="export terrain edges from the shared batch plan")
    a = ap.parse_args()
    if any((a.terrain_lighting_snapshot, a.terrain_lighting_plan, a.terrain_seam_snapshot, a.terrain_seam_plan)) and (
            a.context or a.context_only or a.budget_only or a.check_route or a.refresh_restrictions):
        ap.error("terrain seam and lighting modes require a separate run from context, restrictions, route and budget tools")
    if a.terrain_seam_snapshot and (a.terrain_lighting_snapshot or a.terrain_lighting_plan):
        ap.error("collect terrain geometry before applying plans or collecting lighting")
    if a.check_route:
        try:
            _, _, path = control_route_path(a.region)
        except ValueError as exc:
            ap.exit(1, f"{exc}\n")
        print(f"{a.region}: trasa OK ({len(path)} węzłów)")
        return
    if a.budget_only:
        gen = pipeline.REGIONS / a.region / "generated"
        qa = json.loads((gen / "streetscape_qa.json").read_text(encoding="utf-8"))
        qa["mesh_budget"] = budget_from_disk(a.region)
        write_json(gen / "streetscape_qa.json", qa)
        for f in qa["mesh_budget"]["frame_estimate"]:
            print(f["camera"], f["tris_high"], f["tris_low"])
        return
    if a.context or a.context_only:
        from roads import context
        reg = pipeline.load_region(a.region)
        b = reg["bbox"]
        ctx = context.extract((b["xmin"], b["ymin"], b["xmax"], b["ymax"]))
        p = pipeline.REGIONS / a.region / "generated" / "osm_context.json"
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_text(json.dumps(ctx, ensure_ascii=False, sort_keys=True, separators=(",", ":")) + "\n",
                     encoding="utf-8", newline="\n")
        # ADR 0166: a new region has no streetscape_sources.json yet (the C file was written once by hand);
        # extract it only when missing, or refresh OSM power ways in-place when schema bumps.
        from streetscape import sources as SSRC
        ss_path = pipeline.REGIONS / a.region / "generated" / "streetscape_sources.json"
        if not ss_path.exists():
            SSRC.write(a.region, SSRC.extract(reg))
        else:
            ss_data = SSRC.load(a.region)
            if ss_data.get("schema") != SSRC.SCHEMA:
                SSRC.write(a.region, SSRC.refresh_power_ways(reg, ss_data))
        from streetscape import cycleways as CY          # ADR 0188: generated/osm_cycleways.json
        CY.write(a.region, CY.extract(reg))
        if a.context_only:
            return
    build(a.region, route_graph=not a.no_route_graph, refresh_restrictions=a.refresh_restrictions,
          terrain_lighting_snapshot=a.terrain_lighting_snapshot, terrain_lighting_plan=a.terrain_lighting_plan,
          terrain_seam_snapshot=a.terrain_seam_snapshot, terrain_seam_plan=a.terrain_seam_plan)


if __name__ == "__main__":
    main()
