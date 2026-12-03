"""Engine material table for streetscape surfaces (glTF base factors + metadata).

Linear albedo / roughness = WORKING_VALUE placeholders in the ranges of docs/06 §3 (measured albedo of
concrete 0.25-0.40, asphalt 0.05-0.12, painted steel, galvanised steel 0.45-0.6 metal, vegetation 0.05-0.2),
to be replaced by the calibrated table. `surface` = physics surface type; `texture_set` names the tiling
texture set of the engine material (art-source/world/textures, procedural, see docs/WORLD_GENERATION.md).
The Blender control renders build equivalent procedural shaders (tools/blender/world/render_control.py).
"""

from .sign_norms import FOIL_TYPE_2_WHITE_RATIO


def _set_mean(name, default):
    """Mean linear albedo of a generated texture set (materials_spec.json), so a calibrated set gets tint 1."""
    import json
    from pathlib import Path
    p = Path(__file__).resolve().parents[3] / "art-source" / "world" / "materials" / "materials_spec.json"
    try:
        return [round(float(x), 3) for x in json.loads(p.read_text(encoding="utf-8"))["sets"][name]["albedo"]["mean_rgb_linear"]]
    except (OSError, KeyError, ValueError):
        return default


def _hero_thuja_shell_tint():
    """ADR0070 r7: hero-only alias; all global route hedge colours stay unchanged."""
    import json
    from pathlib import Path
    p = Path(__file__).resolve().parents[3] / "art-source/world/landmarks/fire_station_jrg2/atlas_layout.json"
    try:
        return json.loads(p.read_text(encoding="utf-8"))["atlas"]["thuja_shell_tint_linear"]
    except (OSError, KeyError, ValueError):
        return [1.76558, 1.55454, 2.45559]  # default shared leaf palette / procedural covered-shell mean


M = {
    # paved areas
    "yard_paving": {"color": [0.26, 0.255, 0.245], "rough": 0.85, "surface": "paving_stones", "texture_set": "paving_20x10_grey"},
    "yard_concrete": {"color": [0.30, 0.297, 0.288], "rough": 0.85, "surface": "concrete", "texture_set": "concrete_cast_5m_joints"},
    "yard_slabs": {"color": [0.27, 0.267, 0.258], "rough": 0.85, "surface": "concrete", "texture_set": "concrete_slab_3x1.5"},
    "yard_asphalt": {"color": [0.081, 0.08, 0.079], "rough": 0.9, "surface": "asphalt", "texture_set": "asphalt_worn"},
    "yard_gravel": {"color": [0.20, 0.19, 0.17], "rough": 0.95, "surface": "gravel", "texture_set": "gravel_compacted"},
    "path_asphalt": {"color": [0.081, 0.08, 0.079], "rough": 0.9, "surface": "asphalt", "texture_set": "asphalt_worn"},
    # B-055 / K64-002–004: the runway has no visible repair patches. Linear tint is a WORKING_VALUE.
    "runway_asphalt": {"color": [0.12, 0.119, 0.116], "rough": 0.88, "surface": "asphalt",
                       "texture_set": "asphalt_sma_fresh"},
    "cycle_red": {"color": [0.20, 0.06, 0.05], "rough": 0.88, "surface": "asphalt", "texture_set": "paving_red"},
    # ADR 0188 (updated M65): asphalt surfaces of cycle tracks (DDR). Set `asphalt_tint` = the asphalt_worn scan as a
    # neutral modulation map (engine albedo = 2 x colour x map): the normal, roughness, cracks and grime are those of
    # the grey asphalt, only the colour differs.
    # - `cycle_asphalt`: warm dark-grey asphalt of standard DDRs (all DDRs in bialystok-dojlidy including Kuronia
    #   P11-001 and Mickiewicza/Kuronia P11-063, plus the grey DDRs in bialystok-industrial-c). Calibrated in the Low
    #   overcast render of P11-001 against the photo's DDR / carriageway / sidewalk ratios (M65 §2.1 / §5 A: DDR sRGB
    #   ~109/104/101 vs carriageway 87/87/88 and sidewalk 129/123/113). WORKING_VALUE.
    # - `cycle_asphalt_red`: weathered red-brown / burgundy asphalt of the Rondo Putry / Andersa cycle tracks in
    #   bialystok-industrial-c (11 OSM ways verified on GUGiK 0.08 m 2024 orthophoto and Mapillary, M65 §2.1 / §5 A).
    #   WORKING_VALUE.
    # - `cycle_crossing_red`: thin red thermoplastic / resin surfacing of the 25 verified red P-11 cycle crossings
    #   (9 in Dojlidy including P11-056 Dywizjonu 303, 16 in Region C; M65 §2.2 / §5 B). WORKING_VALUE.
    "cycle_asphalt": {"color": [0.160, 0.151, 0.145], "rough": 0.9, "surface": "asphalt",
                      "texture_set": "asphalt_tint", "uv": "planar", "ground_grime": {"damp_darkening": 0.22}},
    "cycle_asphalt_red": {"color": [0.220, 0.138, 0.130], "rough": 0.9, "surface": "asphalt",
                          "texture_set": "asphalt_tint", "uv": "planar", "ground_grime": {"damp_darkening": 0.22}},
    "cycle_crossing_red": {"color": [0.134, 0.093, 0.093], "rough": 0.88, "surface": "asphalt",
                           "texture_set": "asphalt_tint", "uv": "planar", "decal": True, "depth_offset_m": 0.003},
    # buildings
    "hall_wall_grey": {"color": [0.46, 0.47, 0.46], "rough": 0.5, "metal": 0.2, "texture_set": "sandwich_ribbed"},
    "hall_wall_silver": {"color": [0.40, 0.42, 0.43], "rough": 0.45, "metal": 0.4, "texture_set": "sandwich_ribbed"},
    "hall_wall_white": {"color": [0.55, 0.56, 0.55], "rough": 0.5, "metal": 0.2, "texture_set": "sandwich_ribbed"},
    "hall_wall_ivory": {"color": [0.52, 0.47, 0.36], "rough": 0.5, "metal": 0.2, "texture_set": "sandwich_ribbed"},
    "hall_plinth": {"color": [0.25, 0.25, 0.24], "rough": 0.9, "texture_set": "concrete_precast"},
    "hall_flashing": {"color": [0.045, 0.05, 0.055], "rough": 0.5, "metal": 0.3},
    "roof_membrane": {"color": [0.07, 0.07, 0.07], "rough": 0.85, "vertex_color": True, "roof_felt": True},
    "skylight": {"color": [0.55, 0.57, 0.58], "rough": 0.3},
    "reveal_hall": {"color": [0.30, 0.31, 0.31], "rough": 0.6},
    # ADR 0091: reveals are painted white with the insulation (was 0.40 warm grey = the wall tone, so the opening
    # had no outline); plaster_grey 0.36 -> 0.62 and plaster_white 0.60 -> 0.76: at 0.36 the wall read 92-98 sRGB under
    # an overcast sky of 238 ("dark concrete", review s9: +25-35 levels asked = albedo x 1.7 at gamma 2.2); facade
    # greys are light paints of LRV ~60, whites ~75-85 (WORKING_VALUE until the owner's photos)
    "reveal_plaster": {"color": [0.60, 0.59, 0.56], "rough": 0.85},
    "plaster_light": {"color": [0.52, 0.50, 0.46], "rough": 0.9, "texture_set": "plaster"},
    # Supraśl, reference Commons 01/03/04. Tints are WORKING_VALUE.
    "suprasl_lime": {"color": [0.64, 0.61, 0.55], "rough": 0.91, "texture_set": "plaster",
                     "macro": [8.0, 0.12]},
    "suprasl_zendrowka": {"color": [0.191, 0.083, 0.068], "rough": 0.9, "texture_set": "brick",
                          "set_tile": True},
    "suprasl_gilt": {"color": [0.54, 0.33, 0.09], "rough": 0.48},
    "plaster_grey": {"color": [0.62, 0.62, 0.61], "rough": 0.9, "texture_set": "plaster"},
    "plaster_beige": {"color": [0.50, 0.44, 0.34], "rough": 0.9, "texture_set": "plaster"},
    "plaster_cream": {"color": [0.55, 0.48, 0.33], "rough": 0.9, "texture_set": "plaster"},
    "plaster_pastel_blue": {"color": [0.36, 0.42, 0.47], "rough": 0.9, "texture_set": "plaster"},
    # ADR 0167: saturated light blue render / cladding of the EC outbuilding and the Kwadrat pavilion (albedo from
    # Commons cm92458760 against its white window frames; WORKING_VALUE). Authored frontages only (no __far variant).
    # ADR 0171 (review s17-0167 P2: render (42,60,75) against (58,81,113)-(100,140,180) on the photo): albedo x 1.35-1.5,
    # shifted to blue: [0.09, 0.19, 0.31] -> below. WORKING_VALUE.
    "plaster_blue": {"color": [0.12, 0.26, 0.46], "rough": 0.9, "texture_set": "plaster"},
    # ADR 0171: blue-grey cladding of the Kwadrat pavilion (CC0 photo cm109685822). hall_plinth (neutral 0.25) read
    # (172,168,155) = beige-grey on the sunlit side wall; target about (105,125,155) sunlit at the same exposure
    # (display linear / albedo = 1.65 measured on that wall). WORKING_VALUE. Authored frontages only (no __far variant).
    "plaster_slate_blue": {"color": [0.09, 0.13, 0.20], "rough": 0.9, "texture_set": "plaster"},
    # set_tile (ADR 0067): the NF brick set is 1.506 m, at the shader default 4 m a course read as 20 cm (r10 r1 render)
    # ADR 0091: saturation -28 % (linear chroma about the luminance: [0.26, 0.10, 0.07] -> below; on screen -20 %), `macro` =
    # [size m, strength] of the macro tone drift (importer default for modulation sets 64 m / 0.06): lots of brick
    # from different firings differ every few metres
    "brick_red": {"color": [0.224, 0.109, 0.087], "rough": 0.9, "texture_set": "brick", "set_tile": True,
                  "macro": [48.0, 0.18]},
    # plinths (cokół): render in two tones, `splash_h` = splash / soil zone height (m) of Kamion/World PBR _SPLASH
    # (the plinth covers the zone the plaster_* walls had it in, so r10 showed no splash at all)
    # ADR 0094: one plinth tone again (plinth_grey stays defined but unused: every material is a draw per chunk on
    # both LODs - review s9 "draws Low +3...5 %"), 0.16 -> 0.20; the tone variation of a plinth now comes from the
    # splash zone that follows the terrain (buildings_mesh: plinth UV0.v = metres above the ground at the wall)
    "plinth_dark": {"color": [0.20, 0.20, 0.195], "rough": 0.9, "texture_set": "plaster", "splash_h": 0.5},
    "plinth_grey": {"color": [0.25, 0.25, 0.24], "rough": 0.9, "texture_set": "plaster", "splash_h": 0.5},
    # pitched roofs (ADR 0091; sets split by covering in ADR 0316), set_tile = real course size
    "roof_tiles_red": {"color": [0.20, 0.075, 0.05], "rough": 0.75, "texture_set": "roof_tiles", "set_tile": True},
    # ADR 0316 (D93 pkt 2 "dachy czytaja sie jako rowna krata"): every covering has its own set now -
    #   roof_tiles_red      ceramic S-tile (esowka), set `roof_tiles` rewritten (4.2 m, clustered tone, hollows)
    #   roof_tiles_brown    flat interlocking tile (zakladkowa, cement / engobed), set `roof_zakladkowa`
    #   roof_karp_red       plain tile (karpiowka) in the scale pattern, set `roof_karpiowka`; the colour of
    #                       roof_tiles_red, so LOD1 can draw it with that material (no extra LOD1 draw)
    #   roof_cement_grey    grey cement interlocking tile of old Podlasie houses (override only), set `roof_zakladkowa`
    #   roof_metal_graphite pressed metal tile sheet: the lattice set of ADR 0091 under its real name `roof_metal_tile`
    "roof_tiles_brown": {"color": [0.11, 0.065, 0.045], "rough": 0.8, "texture_set": "roof_zakladkowa", "set_tile": True},
    "roof_karp_red": {"color": [0.20, 0.075, 0.05], "rough": 0.8, "texture_set": "roof_karpiowka", "set_tile": True},
    "roof_cement_grey": {"color": [0.150, 0.145, 0.132], "rough": 0.9, "texture_set": "roof_zakladkowa", "set_tile": True},
    "roof_metal_graphite": {"color": [0.055, 0.057, 0.06], "rough": 0.5, "texture_set": "roof_metal_tile", "set_tile": True},
    # knyszyn-look-s23: grey roof sheet (corrugated / standing-seam steel, fibre cement), by override only
    # (orthophoto-read roofs, buildings_mesh.ROOF_OVERRIDES). Review 2026-11-17 P1-1: at 0.30 WITHOUT tint_linear (the
    # name missed the _TINT_LINEAR prefixes, so 0.30 was written as an sRGB tint) it rendered sRGB 178-211 in sun and
    # read as snow. Now tint_linear (prefix "roof_sheet_") and 0.15: owner drone photo 10 (local only) has grey sheet
    # house roofs at sRGB 121-137 next to white walls at ~210 (ratio ~0.6 -> ~145 next to the 239 plaster of the game).
    # WORKING_VALUE. P2-1: the corrugated set (CC0 corrugated_iron_03, 2 m) instead of the painted roof-tile courses;
    # mesh V runs up the slope, so the ribs run down it as on a real sheet roof.
    # Owner 2026-11-17 (s23b, after the 0.15 renders: sRGB 135-152 in sun): "za jasne" -> 0.105, WORKING_VALUE.
    "roof_sheet_grey": {"color": [0.105, 0.108, 0.112], "rough": 0.55, "metal": 0.2, "texture_set": "trapezoid_sheet",
                        "set_tile": True},

    "glass": {"color": [0.03, 0.035, 0.04], "rough": 0.05},
    "window_frame": {"color": [0.6, 0.6, 0.58], "rough": 0.5},
    "window_sill": {"color": [0.45, 0.45, 0.45], "rough": 0.4, "metal": 0.6},
    "door_steel": {"color": [0.30, 0.31, 0.32], "rough": 0.5, "metal": 0.4},
    "door_glass": {"color": [0.04, 0.045, 0.05], "rough": 0.05},
    "garage_door": {"color": [0.42, 0.42, 0.40], "rough": 0.5, "metal": 0.4, "texture_set": "sectional_door"},
    "dock_door": {"color": [0.42, 0.43, 0.44], "rough": 0.45, "metal": 0.4, "texture_set": "sectional_door"},
    "dock_shelter": {"color": [0.025, 0.025, 0.025], "rough": 0.7},
    "paint_yellow": {"color": [0.60, 0.42, 0.02], "rough": 0.5},
    "steel_checker": {"color": [0.30, 0.30, 0.30], "rough": 0.5, "metal": 0.8},
    "hazard_stripes": {"color": [0.5, 0.4, 0.05], "rough": 0.5, "texture_set": "hazard_stripes_45deg"},
    "rubber_black": {"color": [0.02, 0.02, 0.02], "rough": 0.85},
    "plate_white": {"color": [0.7, 0.7, 0.68], "rough": 0.5},
    "dock_digits": {"color": [1, 1, 1], "rough": 0.5, "texture": "dock_digits"},
    "dock_light": {"color": [0.05, 0.05, 0.05], "rough": 0.5},
    "steel_painted": {"color": [0.12, 0.13, 0.13], "rough": 0.5, "metal": 0.5},
    "canopy_fascia": {"color": [0.6, 0.6, 0.6], "rough": 0.5},
    # furniture
    "concrete_base": {"color": [0.30, 0.30, 0.28], "rough": 0.9},
    "steel_galv": {"color": [0.42, 0.43, 0.43], "rough": 0.55, "metal": 0.9},
    # B-087: proxy for shielding of the arched column from its own analytic pool (WORKING_VALUE).
    "steel_lamp_arc": {"color": [0.42, 0.43, 0.43], "rough": 0.55, "metal": 0.9, "street_lamp_direct": 0.25},
    "steel_galv_dark": {"color": [0.30, 0.31, 0.31], "rough": 0.6, "metal": 0.9},
    # HV lattice tower (ADR 0127): weathered hot-dip zinc is dull and reads dark against any sky (Mapillary
    # 3678296072299092); metal 0.9 mirrored the overcast dome, so the tower was as bright as the sky behind it.
    "pylon_steel": {"color": [0.115, 0.12, 0.12], "rough": 0.8, "metal": 0.2},
    # back of an overhead direction board: plain grey sheet, no rivet dots at 2-8 m width (review s11-0125 P1)
    "board_back": {"color": [0.21, 0.22, 0.22], "rough": 0.6, "metal": 0.3},
    "luminaire_housing": {"color": [0.12, 0.12, 0.13], "rough": 0.5, "metal": 0.5},
    "steel_painted_grey": {"color": [0.22, 0.23, 0.23], "rough": 0.6, "metal": 0.3},
    "luminaire_old": {"color": [0.30, 0.31, 0.30], "rough": 0.55, "metal": 0.2},
    "lamp_glass_sodium": {"color": [0.42, 0.33, 0.20], "rough": 0.25},
    "lamp_glass": {"color": [0.35, 0.35, 0.33], "rough": 0.2},
    "plate_back": {"color": [1, 1, 1], "rough": 0.5, "metal": 0.6, "texture": "plate_back"},
    "signal_housing": {"color": [0.03, 0.03, 0.03], "rough": 0.6},
    "signal_backplate": {"color": [0.02, 0.02, 0.02], "rough": 0.7},
    # ADR 0193 (M66, Dz.U. 2019 poz. 2311 zał. 3 pkt 3.3.5.6, s. 715, rys. 10.28): white border of the black contrast plate
    "signal_border": {"color": [0.55, 0.55, 0.54], "rough": 0.4},
    "signal_red_on": {"color": [0.9, 0.05, 0.02], "rough": 0.3, "emissive": [6.0, 0.3, 0.1]},
    "signal_red_off": {"color": [0.12, 0.02, 0.02], "rough": 0.3},
    "signal_yellow_off": {"color": [0.15, 0.10, 0.02], "rough": 0.3},
    "signal_yellow_on": {"color": [0.95, 0.60, 0.03], "rough": 0.3, "emissive": [5.0, 2.6, 0.1]},
    "signal_green_on": {"color": [0.05, 0.9, 0.5], "rough": 0.3, "emissive": [0.2, 5.0, 2.5]},
    "signal_green_off": {"color": [0.02, 0.10, 0.06], "rough": 0.3},
    "shelter_roof": {"color": [0.15, 0.16, 0.16], "rough": 0.5, "metal": 0.4},
    "shelter_glass": {"color": [0.05, 0.06, 0.06], "rough": 0.05},
    "bench_wood": {"color": [0.18, 0.11, 0.06], "rough": 0.8},
    "gate_boom": {"color": [0.6, 0.6, 0.6], "rough": 0.5, "texture_set": "boom_red_white"},
    "fence_green": {"color": [0.03, 0.09, 0.05], "rough": 0.5, "metal": 0.3},
    "fence_anthracite": {"color": [0.05, 0.055, 0.06], "rough": 0.5, "metal": 0.3},
    "monument_notice": {"color": [1.0, 1.0, 1.0], "rough": 0.9, "texture_set": "plaster", "facade_tint": True},
    "fence_galv": {"color": [0.40, 0.41, 0.41], "rough": 0.55, "metal": 0.9},
    "fence_green_mesh": {"color": [0.03, 0.09, 0.05], "rough": 0.5, "texture": "fence_mesh", "alpha_cutoff": 0.5},
    "fence_anthracite_mesh": {"color": [0.05, 0.055, 0.06], "rough": 0.5, "texture": "fence_mesh", "alpha_cutoff": 0.5},
    "fence_galv_mesh": {"color": [0.40, 0.41, 0.41], "rough": 0.55, "texture": "fence_mesh", "alpha_cutoff": 0.5},
    "concrete_plinth": {"color": [0.30, 0.30, 0.28], "rough": 0.9},
    # prefabricated concrete fence (ADR 0081): calibrated strip atlas, UV0 = atlas metres (facade_atlas.fence_uv);
    # posts and caps use the post strip of the same atlas (one draw)
    "concrete_fence": {"color": _set_mean("fence_concrete", [0.30, 0.29, 0.27]), "rough": 0.9,
                       "texture_set": "fence_concrete", "set_tile": True},
    # building cell atlas (ADR 0081; ADR 0348: sky_occ.y 0.9 -> 0.35 so smooth glass panes catch live sky reflection
    # instead of killing 90 % of horizontal reflections into black squares; matte frames have rough >= 0.40)
    # plaza-barn-fix-s24 (ADR 0238 d. r3): facade_tint on the atlas - the weathered leaves and frames of the rural barn
    # doors carry a COLOR_0 tint (a = 1); every other atlas vertex has no COLOR_0 (a = 0 -> exact no-op in WorldPBR,
    # Acc.flush / WorldMeshBake fill a = 0), same material -> 0 extra draws; the building meshes of those chunks
    # already carry COLOR_0 for the plaster tint, so no new vertex stream either
    "facade_atlas": {"color": _set_mean("facade_atlas", [0.30, 0.30, 0.29]), "rough": 0.5, "texture_set": "facade_atlas",
                     "set_tile": True, "sky_occ": [0.5, 0.35], "facade_tint": True},
    "concrete_wall": {"color": [0.30, 0.30, 0.28], "rough": 0.9},
    "barrier_post": {"color": [0.40, 0.41, 0.41], "rough": 0.55, "metal": 0.9},
    # ADR 0060 (r7 N-2, D42 Mapillary 2018-07 / 2024-07 at g3b_eye_s1482 / s1632, reference only): the absorbing
    # cassettes along Andersa / Putry are dark powder-coated (anthracite / moss-green class), read near-black under the
    # glass panes; 0.30 read as a light grey wall. WORKING_VALUE (no RAL plate seen).
    "noise_panel": {"color": [0.05, 0.06, 0.055], "rough": 0.6, "metal": 0.1, "texture_set": "noise_cassette"},
    # ADR 0069 noise barriers after Mapillary p38/p40 (2024, overcast): cassettes 36-40 sRGB next to a plinth of 105
    # sRGB on the same vertical face -> linear ratio 0.135 x concrete_plinth 0.30 = 0.04; 0.07 keeps the cassette
    # relief readable on Low overcast (0.17 + metal 0.3 read near-black in r5). Posts 98/108/100 sRGB (green-grey).
    # ADR0086: with the corrected linear upload, the old bug-tuned .068/.072/.070
    # rose from 28/29/28 to 57/59/56 in High overcast (route-putry-entry-signs).
    # Candidate linear albedo below targets the photo's 36–40 display levels;
    # screen appearance calibration only, not a physical measurement of the paint.
    # ADR0101 (r2): that compared absolute levels with a brighter summer photo; the measured quantity is the
    # cassette/plinth ratio on one face (p40: 0.34-0.38). Back to the measured 0.04 (hue of the old .068/.072/.070),
    # checked as a ratio to the plinth on 2 cameras (tools/worldgen/qa/tint_ratio.py).
    "noise_panel_dark": {"color": [0.039, 0.041, 0.040], "rough": 0.7, "metal": 0.05, "texture_set": "noise_cassette"},
    # ADR 0159 (REVIEW s14-0146 / s16 P1 "slupki mietowe"): 0.17 / 0.21 / 0.18 read pale mint in clear light. Mapillary
    # 494288258686575 (back-lit): posts near black; 810525063224609 (sunlit): mid grey with a green cast. Linear
    # 0.05 / 0.058 / 0.054 (sRGB ~0.25). Also the paint of the deck barrier `dark_rails`. WORKING_VALUE
    "noise_post": {"color": [0.050, 0.058, 0.054], "rough": 0.55, "metal": 0.3},
    # ADR 0139 (review s13-0127 P2): posts and rails of the tall glazed screens along al. Tysiąclecia are dark green
    # (Mapillary 1801374876712141: posts 55-80 / 66-95 / 66-100 sRGB against the sky, cassette band 33-37), not the
    # light green-grey of the Andersa / Putry barriers. Used through the zone key `post_mat`. WORKING_VALUE
    "noise_post_dark": {"color": [0.055, 0.080, 0.066], "rough": 0.6, "metal": 0.2},
    # ADR 0293 (style `clear`): posts and panel frames of the clear city screens read light grey to white on the open
    # photos (Commons cm106568383 / cm106790713 overcast and sunlit, Mapillary 1032387041872194): galvanised / RAL 9006
    # class aluminium. Linear 0.42 (sRGB ~0.68) with a little metal; WORKING_VALUE (no measured plate)
    "noise_post_light": {"color": [0.42, 0.43, 0.43], "rough": 0.45, "metal": 0.35},
    "car_sill": {"color": [0.035, 0.033, 0.03], "rough": 0.8},
    # contact shadow / AO patch under parked vehicles (ADR 0050): Kamion/World Vehicle Contact, parameters per
    # prototype from the LOD0 node extras ("contact", life_props.contact_spec)
    "vehicle_contact": {"color": [1.0, 1.0, 1.0], "rough": 1.0, "shader": "vehicle_contact"},
    "wire": {"color": [0.11, 0.11, 0.105], "rough": 0.5, "shader": "wire"},   # weathered aluminium conductor, ribbon
    "concrete_pole": {"color": [0.33, 0.33, 0.31], "rough": 0.9},
    "insulator": {"color": [0.5, 0.5, 0.5], "rough": 0.3},
    "paint_white_reflective": {"color": [0.7, 0.7, 0.7], "rough": 0.4},
    "cabinet_grey": {"color": [0.35, 0.36, 0.35], "rough": 0.6},
    # static life props (streetscape.life_props): vehicles, yard props, gate kit
    # r10 (ADR 0078): "paint" = [base-coat metal, flake tilt, pearl, base-coat roughness] for the _CARPAINT layer of
    # Kamion/World PBR (clear coat = "rough"). Types, WORKING_VALUE (no Polish register of paint types): silver, grey
    # and blue metallic (aluminium flake), black pearl (mica, blue-violet at grazing angles), white and red solid
    # (white is the no-surcharge base colour of most ranges; the vans' whites are solid fleet paint).
    # r10b: dark paints lifted (black 0.018 -> 0.035, blue 0.03 / 0.05 / 0.12 -> 0.045 / 0.085 / 0.21, grey 0.13 -> 0.16):
    # under the ADR 0080 overcast the old values rendered as black silhouettes (review 0080 P1 #2); the Mapillary
    # crops in artifacts/cars-r9/refs show black / dark grey bodies clearly above the tyres. WORKING_VALUE.
    "car_paint_silver": {"color": [0.42, 0.43, 0.44], "rough": 0.28, "metal": 0.6, "texture_set": "car_grime_clean",
                         "paint": [0.85, 0.30, 0.0, 0.50]},
    "car_paint_grey": {"color": [0.16, 0.165, 0.17], "rough": 0.26, "metal": 0.5, "texture_set": "car_grime_clean",
                       "paint": [0.75, 0.28, 0.0, 0.50]},
    "car_paint_black": {"color": [0.035, 0.035, 0.038], "rough": 0.2, "metal": 0.3, "texture_set": "car_grime_clean",
                        "paint": [0.55, 0.22, 0.8, 0.45], "pearl_tint": [1.6, 1.9, 3.2], "flake_lift": 0.025},
    "car_paint_white": {"color": [0.68, 0.68, 0.66], "rough": 0.3, "texture_set": "car_grime_clean",
                        "paint": [0.0, 0.0, 0.0, 0.5]},
    "car_paint_white2": {"color": [0.62, 0.63, 0.62], "rough": 0.36, "texture_set": "car_grime_clean",
                         "paint": [0.0, 0.0, 0.0, 0.5]},
    "car_paint_blue": {"color": [0.045, 0.085, 0.21], "rough": 0.24, "metal": 0.4, "texture_set": "car_grime_clean",
                       "paint": [0.70, 0.30, 0.0, 0.48]},
    "car_paint_red": {"color": [0.32, 0.03, 0.025], "rough": 0.28, "metal": 0.2, "texture_set": "car_grime_clean",
                      "paint": [0.0, 0.0, 0.0, 0.5]},
    "car_paint_green": {"color": [0.035, 0.07, 0.045], "rough": 0.35, "metal": 0.4, "texture_set": "car_grime"},
    "car_paint_beige": {"color": [0.36, 0.32, 0.24], "rough": 0.4, "metal": 0.3, "texture_set": "car_grime"},
    "car_glass": {"color": [0.012, 0.014, 0.016], "rough": 0.65},     # opaque (LOD1 / LOD2): does not mirror the sky
    # LOD0 car glazing: dark tint, alpha blended (importer: "blend"), the dark interior shows through
    # v4 (REVIEW r6 W-N8): transmission 0.35 per face onto the dark interior (both faces drawn), thinner dust film
    "car_glass_tint": {"color": [0.010, 0.016, 0.016], "rough": 0.05, "alpha": 0.65, "blend": True, "shader": "car_glass",
                       "dust": 0.35, "privacy_alpha": 0.80, "reflect": 1.0, "lens_alpha": 0.10},
    # road film overlays of car LOD0 / LOD1 (ADR 0041 par. 8): alpha texture x per-level alpha, three dirt levels
    # v4: darker grey-brown, lower alpha (the salt-pale level 3 at alpha 1.0 read as beige paint on red / dark cars)
    "car_dirt_1": {"color": [0.15, 0.13, 0.10], "rough": 1.0, "alpha": 0.45, "blend": True, "texture": "car_dirt"},
    "car_dirt_2": {"color": [0.16, 0.14, 0.11], "rough": 1.0, "alpha": 0.62, "blend": True, "texture": "car_dirt"},
    "car_dirt_3": {"color": [0.18, 0.165, 0.135], "rough": 1.0, "alpha": 0.78, "blend": True, "texture": "car_dirt"},
    "car_lamp": {"color": [0.045, 0.047, 0.05], "rough": 0.12, "metal": 0.5},     # smoked lamp housing behind the lens
    # alloy under brake dust (v4: 0.115 rendered as a black disc on LOD1 at 12-45 m on Low, read as "no rim")
    # ADR0089 WORKING_VALUE: neutral brake dust/rubber, old luminance retained; dark dish stays rim_dark/car_trim.
    "rim_dusty": {"color": [0.25, 0.25, 0.25], "rough": 0.58, "metal": 0.45},
    "tyre_dusty": {"color": [0.046, 0.046, 0.046], "rough": 0.95},
    # r10 (ADR 0078): LOD0 car tyres with the tread / sidewall texture (modulation, mean ~0.78; colour raised to match)
    "car_tyre": {"color": [0.033, 0.033, 0.033], "rough": 0.85, "texture": "car_tyre"},
    "car_tyre_dusty": {"color": [0.060, 0.060, 0.060], "rough": 0.95, "texture": "car_tyre"},
    "car_interior": {"color": [0.022, 0.022, 0.024], "rough": 0.9},
    "rim_dark": {"color": [0.05, 0.05, 0.052], "rough": 0.6, "metal": 0.5},
    "rim_steel": {"color": [0.07, 0.07, 0.072], "rough": 0.55, "metal": 0.6},
    # fictional Polish plates (life_cars.plate_atlas, REVIEW r6 W-N9): one atlas cell per prototype, LOD1 the far cell
    "car_plate": {"color": [1.0, 1.0, 1.0], "rough": 0.45, "texture": "car_plates"},
    "car_trim": {"color": [0.025, 0.025, 0.025], "rough": 0.6},
    "car_light_head": {"color": [0.5, 0.5, 0.5], "rough": 0.1},
    "car_light_tail": {"color": [0.22, 0.010, 0.012], "rough": 0.12},
    "reflector_red": {"color": [0.4, 0.02, 0.02], "rough": 0.2},
    "tyre": {"color": [0.025, 0.025, 0.025], "rough": 0.85},
    "rim": {"color": [0.50, 0.51, 0.52], "rough": 0.36, "metal": 0.7},
    # r12 (ADR 0092): "rough" of a curtain is now applied by the importer (mean roughness of the set scaled to it; before
    # the set's 0.64 was used whatever stood here). Matt PVC-coated fabric 0.82, the silver (aluminised) tarp 0.72;
    # metallic 0 (WORKING_VALUE, judged on the dock renders: no horizon line on a tarp in the shade of the hall).
    # ADR0086: explicit working pigments preserve ADR0092/s9 accepted matte curtain appearance.
    # Previous values were tuned through Unity Color double-gamma; these are their linear GPU values.
    "trailer_curtain_grey": {"color": [0.03310477, 0.03630648, 0.03630648], "rough": 0.82, "texture_set": "curtain_folds", "set_tile": True},
    "trailer_curtain_blue": {"color": [0.00232198, 0.00489631, 0.0173891], "rough": 0.82, "texture_set": "curtain_folds", "set_tile": True},
    "trailer_curtain_white": {"color": [0.26327341, 0.27383842, 0.26327341], "rough": 0.82, "texture_set": "curtain_folds", "set_tile": True},
    "trailer_curtain_red": {"color": [0.02721178, 0.00350102, 0.00270898], "rough": 0.82, "texture_set": "curtain_folds", "set_tile": True},
    "trailer_curtain_green": {"color": [0.00350102, 0.00719441, 0.00489631], "rough": 0.82, "texture_set": "curtain_folds", "set_tile": True},
    "trailer_curtain_silver": {"color": [0.10653922, 0.11280479, 0.11280479], "rough": 0.72, "texture_set": "curtain_folds", "set_tile": True},
    "trailer_box_white": {"color": [0.31854678, 0.33034371, 0.31854678], "rough": 0.45,
                          "texture_set": "box_panel", "set_tile": True},
    # ADR 0122: opt-in static cab film; reuse the prepared maps and existing paint pass.
    "tractor_paint_white": {"color": [0.66, 0.66, 0.64], "rough": 0.3, "texture_set": "car_grime_clean", "yard_paint": True, "paint": [0.0, 0.0, 0.0, 0.5]},
    "tractor_paint_silver": {"color": [0.40, 0.41, 0.42], "rough": 0.3, "metal": 0.6, "texture_set": "car_grime_clean", "yard_paint": True, "paint": [0.6, 0.0, 0.0, 0.5]},
    "tractor_paint_blue": {"color": [0.025, 0.06, 0.16], "rough": 0.3, "metal": 0.3, "texture_set": "car_grime_clean", "yard_paint": True, "paint": [0.3, 0.0, 0.0, 0.5]},
    "tractor_paint_red": {"color": [0.30, 0.025, 0.02], "rough": 0.3, "metal": 0.2, "texture_set": "car_grime_clean", "yard_paint": True, "paint": [0.2, 0.0, 0.0, 0.5]},
    "tractor_paint_green": {"color": [0.03, 0.08, 0.05], "rough": 0.3, "metal": 0.3, "texture_set": "car_grime_clean", "yard_paint": True, "paint": [0.3, 0.0, 0.0, 0.5]},
    "tractor_paint_black": {"color": [0.02, 0.02, 0.022], "rough": 0.3, "metal": 0.3, "texture_set": "car_grime_clean", "yard_paint": True, "paint": [0.3, 0.0, 0.0, 0.5]},
    "container_rust": {"color": [0.17, 0.06, 0.04], "rough": 0.75, "texture_set": "container_corrugation"},
    "container_blue": {"color": [0.05, 0.09, 0.16], "rough": 0.7, "texture_set": "container_corrugation"},
    "container_grey": {"color": [0.22, 0.23, 0.23], "rough": 0.7, "texture_set": "container_corrugation"},
    "container_green": {"color": [0.06, 0.11, 0.07], "rough": 0.7, "texture_set": "container_corrugation"},
    "container_beige": {"color": [0.36, 0.31, 0.22], "rough": 0.7, "texture_set": "container_corrugation"},
    "container_white": {"color": [0.55, 0.55, 0.53], "rough": 0.7, "texture_set": "container_corrugation"},
    "container_frame": {"color": [0.06, 0.06, 0.06], "rough": 0.7, "metal": 0.4},
    "container_doors": {"color": [0.20, 0.20, 0.19], "rough": 0.7, "metal": 0.3},
    "coupling_red": {"color": [0.35, 0.03, 0.02], "rough": 0.5},
    "coupling_yellow": {"color": [0.55, 0.40, 0.02], "rough": 0.5},
    "trailer_front": {"color": [0.40, 0.41, 0.41], "rough": 0.5, "metal": 0.3},
    "trailer_front_dark": {"color": [0.075, 0.08, 0.085], "rough": 0.5, "metal": 0.3},
    "trailer_alu": {"color": [0.45, 0.46, 0.46], "rough": 0.4, "metal": 0.9},
    "trailer_doors": {"color": [0.50, 0.51, 0.50], "rough": 0.45, "metal": 0.3},
    "trailer_chassis": {"color": [0.03, 0.03, 0.032], "rough": 0.6, "metal": 0.5},
    "trailer_strap": {"color": [0.10, 0.10, 0.10], "rough": 0.6, "metal": 0.4},
    "reefer_unit": {"color": [0.48, 0.49, 0.48], "rough": 0.5},
    "reefer_grille": {"color": [0.03, 0.03, 0.03], "rough": 0.6, "texture_set": "louvre_slats"},   # r12: slats (importer stripes)
    "pallet_wood": {"color": [0.36, 0.28, 0.18], "rough": 0.9, "texture_set": "euro_pallet_side"},
    "pallet_foil": {"color": [0.45, 0.45, 0.43], "rough": 0.3},
    "cardboard": {"color": [0.35, 0.25, 0.14], "rough": 0.9},
    "bin_plastic_green": {"color": [0.03, 0.10, 0.05], "rough": 0.6},
    "bin_plastic_grey": {"color": [0.10, 0.10, 0.10], "rough": 0.6},
    "bin_plastic_yellow": {"color": [0.55, 0.40, 0.03], "rough": 0.6},
    "bin_plastic_blue": {"color": [0.03, 0.07, 0.20], "rough": 0.6},
    "skip_paint": {"color": [0.45, 0.32, 0.03], "rough": 0.7, "metal": 0.2},
    "skip_inside": {"color": [0.12, 0.09, 0.05], "rough": 0.9},
    "rubble": {"color": [0.22, 0.20, 0.17], "rough": 0.95},
    "cone_base": {"color": [0.02, 0.02, 0.02], "rough": 0.8},
    "cone_orange": {"color": [0.70, 0.15, 0.02], "rough": 0.6},
    "booth_panel": {"color": [0.45, 0.46, 0.45], "rough": 0.5, "metal": 0.3, "texture_set": "sandwich_ribbed"},
    "booth_glass": {"color": [0.03, 0.035, 0.04], "rough": 0.05},
    "barrier_housing": {"color": [0.55, 0.40, 0.03], "rough": 0.5, "metal": 0.3},
    # facade kit (streetscape.buildings_mesh)
    "downpipe": {"color": [0.30, 0.31, 0.31], "rough": 0.45, "metal": 0.7},
    # ADR 0094: soffit boarding under the eaves and verges of houses (white-grey PVC / painted boards). sky_occ x = 0:
    # the ambient of a face that looks down is not halved (ADR 0060) - with the halving a white soffit read 72 sRGB
    # under an overcast sky next to a wall of 140, a graphite one 24 ("black sail", review s9 P1-4)
    "soffit_boards": {"color": [0.55, 0.54, 0.51], "rough": 0.85, "sky_occ": [0.0, 0.0]},
    "gutter": {"color": [0.30, 0.31, 0.31], "rough": 0.45, "metal": 0.7},
    # DW678: silver hall palette on vertical profiled sheet. Sheet module is a WORKING_VALUE.
    "hall_wall_profiled_silver": {"color": [0.40, 0.42, 0.43], "rough": 0.45, "metal": 0.4,
                                 "texture_set": "trapezoid_sheet", "panel_m": [1.0, 6.0]},
    "hall_wall_graphite": {"color": [0.08, 0.085, 0.09], "rough": 0.5, "metal": 0.3, "texture_set": "trapezoid_sheet"},
    "hall_wall_accent_blue": {"color": [0.06, 0.12, 0.20], "rough": 0.5, "metal": 0.3, "texture_set": "trapezoid_sheet"},
    "hall_wall_accent_red": {"color": [0.22, 0.05, 0.04], "rough": 0.5, "metal": 0.3, "texture_set": "trapezoid_sheet"},
    "hall_wall_accent_green": {"color": [0.05, 0.13, 0.09], "rough": 0.5, "metal": 0.3, "texture_set": "trapezoid_sheet"},
    "canopy_steel": {"color": [0.20, 0.21, 0.22], "rough": 0.45, "metal": 0.6},
    "canopy_glass": {"color": [0.25, 0.27, 0.27], "rough": 0.1},
    "roof_vent": {"color": [0.40, 0.41, 0.41], "rough": 0.5, "metal": 0.8},
    "panel_concrete": {"color": [0.30, 0.29, 0.27], "rough": 0.9, "texture_set": "large_panel_joints"},
    "balcony_slab": {"color": [0.30, 0.30, 0.28], "rough": 0.9},
    "balcony_panel": {"color": [0.35, 0.36, 0.36], "rough": 0.6, "metal": 0.3, "texture_set": "trapezoid_sheet"},
    "plaster_accent_terracotta": {"color": [0.42, 0.20, 0.12], "rough": 0.9, "texture_set": "plaster"},
    "plaster_accent_green": {"color": [0.26, 0.33, 0.24], "rough": 0.9, "texture_set": "plaster"},
    "plaster_accent_ochre": {"color": [0.52, 0.38, 0.16], "rough": 0.9, "texture_set": "plaster"},
    "plaster_accent_grey": {"color": [0.20, 0.21, 0.22], "rough": 0.9, "texture_set": "plaster"},
    # D-17.11 / ADR 0287: wood_siding = horizontal boards from the CC0 scan raw_plank_wall (1.87 m tile, board pitch
    # 0.093 m measured). set_tile: at the shader default 4 m the boards would come out 2.1x too wide (0.20 m)
    # knyszyn-r24 (ADR 0289 'Recenzja s24'): sampled at the scan's own 1.87 m the boards were 0.093 m wide and ~0.3-1.2 m
    # long with staggered butt joints - from the street (look_dom_klattow, 18 m) the wall read as a floor / pallet wall,
    # not as siding. set_tile_m [6.0, 2.6]: along the wall x3.2 (boards ~1-4 m, joints 3.2x sparser; grain and knots
    # stretched along the board), across x1.39 (board pitch 0.093 -> 0.129 m). WORKING_VALUE (no measured board width of
    # Knyszyn houses in the repo; typical horizontal siding 0.12-0.18 m UNVERIFIED).
    "wood_planks": {"color": [0.22, 0.15, 0.09], "rough": 0.85, "texture_set": "wood_siding", "set_tile": True,
                    "set_tile_m": [6.0, 2.6]},
    "wood_planks_green": {"color": [0.08, 0.14, 0.10], "rough": 0.85, "texture_set": "wood_siding", "set_tile": True,
                          "set_tile_m": [6.0, 2.6]},
    # ADR 0298 (knyszyn-p2-s24, review 2026-11-18 N5 "surowa jasna sosna"): owner photo 7 (Rynek, local only) shows the
    # wooden houses PAINTED - oxide red-brown and graphite / blue-grey boards - not raw pine. Linear tints read by eye off
    # that photo in overcast light (red ~ sRGB 128/58/44, graphite ~ 78/84/90), WORKING_VALUE. Same wood_siding set.
    "wood_planks_red": {"color": [0.216, 0.042, 0.025], "rough": 0.8, "texture_set": "wood_siding", "set_tile": True,
                        "set_tile_m": [6.0, 2.6]},
    "wood_planks_graphite": {"color": [0.076, 0.088, 0.102], "rough": 0.8, "texture_set": "wood_siding", "set_tile": True,
                             "set_tile_m": [6.0, 2.6]},
    # ADR 0295 (review 2026-11-18 P1-1): painted boards round the openings of a boarded house (surrounds, head
    # boards). Aged white oil paint, well under the soffit boarding (0.55) the review called "plastic white":
    # WORKING_VALUE, no photo of a Knyszyn wooden house in the repo. Only buildings_mesh.wood_surround uses it.
    "wood_trim_white": {"color": [0.40, 0.39, 0.35], "rough": 0.75},
    # ADR 0305 (klattow-s24): Dom Klattow, Koscielna, Knyszyn - owner photos klattow-01..05 (local reference only).
    # Tints read by eye off those photos against the lit white wall, WORKING_VALUE until the owner's review:
    # - log_wall_white: limewashed hewn logs (set log_whitewash: courses, caulked joints, shakes, worn foot; one tile
    #   = the wall height, so set_tile is the set's own 4.0 x 2.2 m). Old limewash is a little greyer than fresh render
    #   (plaster_white 0.76).
    # - wood_planks_white: white-painted boards (vertical gable boarding, corner / barge / fascia boards) - set
    #   boards_painted, whose rows sit on the joints of wood_siding (same UV rules as every wood_planks*).
    # - wood_planks_stain: red-brown stained softwood of the porch and the picket fence (photo ~ sRGB 150/95/60 in sun).
    # - wood_trim_brown: dark brown painted window joinery and surrounds (flat colour: members are 3-9 cm wide).
    # - roof_tiles_old: old ceramic S-tile (esowka), weathered orange-brown with dark and mossy tiles (set
    #   roof_tiles_old: the moss / lichen hue is in the modulation map).
    # - fieldstone_plinth: fieldstone footing (set fieldstone).
    # Round 1 of ADR 0305 (High clear, editor): the lit street wall clipped to white (0.66 -> 0.60); wood_siding under
    # a white tint read as grey weathered boards -> its own painted-board set at the same row joints; roof_tiles with
    # a macro drift stayed an even pale orange grid (lit sRGB ~185/125/85 for linear 0.165/0.074/0.036; the photo has
    # ~175/92/58 with dark and mossy tiles) -> its own old-tile set (per-tile tone, moss, lichen) and a deeper tint;
    # the stain read light tan (170/115/75; photo ~150/90/55).
    "log_wall_white": {"color": [0.60, 0.595, 0.565], "rough": 0.9, "texture_set": "log_whitewash", "set_tile": True},
    "wood_planks_white": {"color": [0.60, 0.595, 0.565], "rough": 0.8, "texture_set": "boards_painted", "set_tile": True,
                          "set_tile_m": [6.0, 2.6]},
    "wood_planks_stain": {"color": [0.125, 0.055, 0.026], "rough": 0.8, "texture_set": "wood_siding", "set_tile": True,
                          "set_tile_m": [6.0, 2.6]},
    "wood_trim_brown": {"color": [0.050, 0.027, 0.017], "rough": 0.6},
    "roof_tiles_old": {"color": [0.145, 0.047, 0.021], "rough": 0.85, "texture_set": "roof_tiles_old", "set_tile": True,
                       "macro": [6.0, 0.16]},        # ADR 0316: was [9.0, 0.10]; the set is 4.2 m now
    # Round 3 (klattow-r3-s24): a little darker and warmer (photo 05: a low grey-brown band, no pale mortar net).
    "fieldstone_plinth": {"color": [0.215, 0.200, 0.172], "rough": 0.9, "texture_set": "fieldstone", "set_tile": True},
    # ADR 0305: timber granary by the presbytery (owner photo klattow-02): unpainted, weathered honey-brown logs - the
    # log_whitewash set as a neutral modulation map under a wood tint, stretched to 4.6 x 2.55 m so one tile covers the
    # 2.45 m wall (courses 0.23-0.28 m); weathered silver-grey wooden shingles (set wood_shingles). WORKING_VALUE.
    # Round 3 (klattow-r3-s24): the honey tint (0.33 / 0.21 / 0.115) rendered orange-tan in the sun; the photo shows
    # old logs weathered grey-brown (~ sRGB 120 / 105 / 90 under an overcast sky) -> log_wall_raw 0.185 / 0.160 / 0.135 (run 2 of round 3 with 0.185 / 0.160 / 0.135 read cold grey - visual-critic P1; run 3: 0.235 / 0.172 / 0.118),
    # and the posts, braces, beams and deck of the lamus in the same weathered tone (wood_planks_weathered, the
    # wood_siding scan) instead of the brown wood_planks. WORKING_VALUE.
    "log_wall_raw": {"color": [0.235, 0.172, 0.118], "rough": 0.9, "texture_set": "log_whitewash", "set_tile": True,
                     "set_tile_m": [4.6, 2.55]},
    "wood_planks_weathered": {"color": [0.215, 0.168, 0.125], "rough": 0.88, "texture_set": "wood_siding", "set_tile": True,
                              "set_tile_m": [6.0, 2.6]},
    "roof_shingles_grey": {"color": [0.195, 0.196, 0.192], "rough": 0.9, "texture_set": "wood_shingles", "set_tile": True},
    "chimney_brick": {"color": [0.20, 0.092, 0.07], "rough": 0.9, "texture_set": "brick", "set_tile": True},
    # behaton (I-shaped interlocking blocks) in truck yards (streetscape.paved)
    "yard_behaton": {"color": [0.23, 0.228, 0.22], "rough": 0.85, "surface": "paving_stones", "texture_set": "behaton_i_grey"},
    # decals on roads (markings layer, depth offset like the markings)
    "decal_oil": {"color": [0.02, 0.02, 0.02], "rough": 0.35, "decal": True, "texture_set": "oil_stain_alpha"},
    "decal_tyre": {"color": [0.018, 0.018, 0.017], "rough": 0.55, "decal": True, "texture_set": "tyre_scrub_alpha"},
    # ADR 0323: bitumen crack sealant (roads.decals.seal_cracks): the tyre-band strip material, nearly opaque
    # (0.62 x 1.5 at strength >= 1.5). r1 used decal_tyre itself (alpha <= 0.675): the bands read as hairlines.
    # r3: rough 0.9 -> strip smoothness 0.10 (importer: (1 - rough) / 0.42 x the 0.42 of the tyre strip). At the tyre
    # strip's 0.42 the bands mirrored the sun / sky and read LIGHTER than the asphalt (render r2, route_s1141).
    "decal_seal": {"color": [0.022, 0.022, 0.021], "rough": 0.9, "decal": True, "decal_alpha": 0.62},
    "marking_yard": {"color": [0.46, 0.46, 0.45], "rough": 0.7, "surface": "paint", "decal": True},   # worn yard paint on light pavers; 0.36 (r7) dropped line/paver contrast 1.54 -> 1.14 (review r7 part 2), back to 0.46
    "drain_grate": {"color": [0.035, 0.033, 0.03], "rough": 0.6, "decal": True, "procedural": "grate"},  # cast iron
    "decal_patch": {"color": [0.062, 0.062, 0.06], "rough": 0.85, "decal": True, "texture_set": "asphalt_patch"},
    # authored yard wear (streetscape.yard_wear, ADR 0071 r11). Relaid paving = the yard's own block set in another
    # tone (new blocks lighter, re-sanded oily ones darker; world-planar, so the bond runs through the patch edge);
    # soil washed against kerbs and wall feet is drawn with decal_tyre bands (no material of its own).
    # Sealant = bitumen in the saw cuts of the induction loops at the gate. Worn dock apron: darker, soiled cast
    # concrete with the 16 m crack layer (`cracks` = strength). WORKING_VALUE colours.
    # B-087: the patch on the orthophoto is barely lighter than the yard. Keep the tint changes small under street lighting.
    "decal_yard_patch_light": {"color": [0.237, 0.235, 0.227], "rough": 0.85, "decal": True, "texture_set": "behaton_i_grey"},
    "decal_yard_patch_dark": {"color": [0.223, 0.221, 0.213], "rough": 0.85, "decal": True, "texture_set": "behaton_i_grey"},
    "decal_sealant": {"color": [0.02, 0.02, 0.02], "rough": 0.4, "decal": True},
    "yard_concrete_worn": {"color": [0.235, 0.232, 0.223], "rough": 0.85, "surface": "concrete",
                           "texture_set": "concrete_cast_5m_joints", "cracks": 0.7},
    # bridges (roads.meshing bridge_style overrides; CC0 photos of the Andersa viaducts, docs/REFERENCES.md)
    # hero depot hall Kwadrat Park (ADR 0071, streetscape.hero_depot; colours read off CC0 photos by Rakoon, Commons:
    # light grey horizontally profiled sheet, vermilion window / louvre frames and portals, glass-block strip lights)
    # r11 (review 2026-11-10 A3 / A7): `weather` = splash zone above the ground (UV0.y = metres above the facade
    # ground) + run-off streaks under the coping and the strip-window sills (TEXCOORD_1 of make_depot.py), like the
    # generated hall walls. 0.62 -> 0.56: the wall, the sky and the apron were one light grey (WORKING_VALUE; the CC0
    # photo 20210904_101250 shows the sheet clearly darker than the overcast sky).
    # r12 (ADR 0092): `panel_m` = cladding module of the set [panel length, course height] m: the macro tone drift is
    # quantised to it (one tone per panel + a butt joint line) instead of a smooth noise
    # ADR0101 (r2): under the linear _Tint contract (0086) 0.56 doubled the GPU albedo and the sunlit gate facade
    # clipped (252 sRGB, ribs lost). 0.37/0.38/0.38 (WORKING_VALUE) is checked as hall/sky ratio on a lit and a
    # shaded camera (overcast 0.6-0.88 like the CC0 photos, clear without clip; tools/worldgen/qa/tint_ratio.py).
    "kp_wall": {"color": [0.37, 0.38, 0.38], "rough": 0.5, "metal": 0.1, "texture_set": "sandwich_ribbed", "weather": True,
                "panel_m": [6.0, 1.0]},
    "kp_accent": {"color": [0.50, 0.075, 0.035], "rough": 0.55, "metal": 0.2},
    "kp_glass_block": {"color": [0.27, 0.29, 0.30], "rough": 0.3},
    "kp_roof_white": {"color": [0.52, 0.52, 0.50], "rough": 0.8},
    # hero viaduct asset (ADR 0067, streetscape.hero_bridge): strip atlas on a CC0 scan (colour = atlas mean, so the
    # calibrated-set tint is 1), railing infill + galvanised steel, light crushed stone of the centre island
    # ADR 0144 (REVIEW s14-0123 P2-5): ground_bounce = ground albedo x form factor for down-facing normals - the
    # soffit is lit by the light the carriageway and the crushed stone throw back (photos: light grey concrete), not
    # by the lower hemisphere of the sky probe (render: black-green). WORKING_VALUE, tuned on the soffit / asphalt
    # ratio of the photo pairs (ADR 0144 table).
    "viaduct_concrete": {"color": _set_mean("viaduct_concrete", [0.369, 0.324, 0.276]), "rough": 0.85,
                         "surface": "concrete", "texture_set": "viaduct_concrete", "set_tile": True,
                         "ground_bounce": [0.42, 0.41, 0.39], "sky_occ": [0.0, 0.0]},
    # ADR 0123: cast_shadows false - the six alpha-tested bars of the deck railing drew a checkerboard on the cap at the
    # Low shadow resolution (REVIEW s10-0117 P1-1); real 12 mm bars throw hairline shadows the road barrier covers
    "viaduct_steel": {"color": [1.0, 1.0, 1.0], "rough": 0.9, "metal": 0.0, "texture": "viaduct_steel",
                      "alpha_cutoff": 0.5, "cast_shadows": False},
    # ADR 0144 (REVIEW s14-0123 P2-3 / s14-0128 P1-2), all WORKING_VALUE (photos are not reflectance measurements):
    #  - the bed of the centre island reads as light warm crushed stone on Mapillary 2818555625124739 /
    #    1398898753813071, the render as grey-brown compacted ground: linear albedo x 1.30 and warmer
    #    (was [0.30, 0.285, 0.26], mean 0.282 -> mean 0.366), grain x 1.75 (set_tile_m 7 m for the 4 m scan tile:
    #    0-31.5 mm stones read as 0-55 mm crushed stone);
    #  - the gravel of an authored island nose (roads.gores, COLOR_0.r) is old dirty gravel, darker and browner than
    #    the paving beside it (Mapillary 320326319617139): vertex_grime -> albedo about 0.72 x the old one
    #    (grime x tone, tone = 0.6 + 0.8 x set mean 0.2 = 0.76 -> [0.235, 0.20, 0.165]);
    #  - vertex_weed: dry weed green between the stones along the kerbs (COLOR_0.g).
    "island_gravel": {"color": [0.41, 0.37, 0.318], "rough": 0.95, "surface": "gravel",
                      "texture_set": "gravel_compacted", "set_tile_m": [7.0, 7.0],
                      "vertex_grime": [0.31, 0.265, 0.218, 0.0], "vertex_weed": [0.075, 0.095, 0.035]},
    "bridge_fascia_red": {"color": [0.30, 0.05, 0.04], "rough": 0.7},
    # ADR 0320 (truss_bridge, Tykocin): aluminium-grey paint of the trusses, blue of the footway edge beam and the
    # railing frame, off-white pickets. WORKING_VALUE read off Commons "Tykocin Most drogowy 02 / 05 / 09" (Zala,
    # CC BY-SA 4.0, reference only; photos are not reflectance measurements). Old brushed paint: rough, barely metallic.
    # ADR 0320 monuments: patinated bronze (dark brown-green, satin), grey granite block (flamed, not mirror-polished),
    # weathered sandstone of the Czarniecki monument in Tykocin (Commons cs152250554 / cs35733636, reference only).
    # WORKING_VALUE: no reflectance measurement.
    # ADR 0325 (Knyszyn king, Commons cs128805425 / cs7518515 / cs20127375, reference only): the bronze reads blue-grey
    # under the sky and brown in the shade - dark metallic base, a rougher, greener, less metallic patina for the fur,
    # the ruff and the hollows, and a lighter rubbed tone for the crown, the chains and the face. Grey speckled granite
    # of the plinth, honed (not mirror). WORKING_VALUE: no reflectance measurement.
    # Set bronze_cast_tint: modelled planes, grain, rain streaks and oxide (roughness 0.3-0.8, metal mask in MaskMap.r
    # scaled by set_metal); mesh UV0 = metres round the figure / up it (knyszyn_king_0325.build).
    # r3 (Unity High / clear, figure in the shade of the park limes): at metal 0.85 the bronze was a blue-black mirror of
    # the sky with white chains; an old outdoor bronze is mostly oxide - lower metal share, lighter base.
    # ADR 0331 ("Brąz i patyna"): the ADR 0325 r3 bronze ([0.16, 0.145, 0.125], metal 0.45) rendered nearly uniform
    # charcoal-black under the park limes: linear F0 was too dark and neutral, so cool sky ambient washed out the warm
    # bronze hue. Real aged outdoor cast bronze has warm olive-brown metallic reflectance (high metal, medium smoothness),
    # brighter warm rubbed bronze on convexities (nose, forehead, beard, crown rims, fold ridges) and dark matte
    # greenish copper-carbonate/sulphate patina in cavities and drips under the ruff (COLOR_0 -> _BRONZE_PATINA).
    # All values WORKING_VALUE calibrated visually against Commons cs20127375 / cs7518515.
    "monument_bronze": {
        "color": [0.26, 0.21, 0.140], "rough": 0.48, "metal": 0.72,
        "texture_set": "bronze_cast_tint", "set_tile": True, "set_metal": 0.72, "set_smooth": 0.88,
        "bronze_patina": {
            "patina_color": [0.065, 0.125, 0.090], "patina_strength": 0.85,
            "rubbed_color": [0.44, 0.34, 0.205], "rubbed_strength": 0.78,
            "patina_smooth": 0.18, "rubbed_smooth": 0.56, "rubbed_metal": 0.85, "ao_strength": 0.46,
        },
    },
    "monument_bronze_patina": {
        "color": [0.195, 0.172, 0.122], "rough": 0.65, "metal": 0.46,
        "texture_set": "bronze_cast_tint", "set_tile": True, "set_metal": 0.46, "set_smooth": 0.70,
        "bronze_patina": {
            "patina_color": [0.060, 0.132, 0.092], "patina_strength": 0.90,
            "rubbed_color": [0.36, 0.285, 0.180], "rubbed_strength": 0.58,
            "patina_smooth": 0.16, "rubbed_smooth": 0.48, "rubbed_metal": 0.75, "ao_strength": 0.50,
        },
    },
    "monument_bronze_rubbed": {
        "color": [0.28, 0.225, 0.150], "rough": 0.40, "metal": 0.78,
        "texture_set": "bronze_cast_tint", "set_tile": True, "set_metal": 0.78, "set_smooth": 0.88,
        "bronze_patina": {
            "patina_color": [0.065, 0.125, 0.090], "patina_strength": 0.68,
            "rubbed_color": [0.42, 0.325, 0.200], "rubbed_strength": 0.75,
            "patina_smooth": 0.20, "rubbed_smooth": 0.56, "rubbed_metal": 0.86, "ao_strength": 0.44,
        },
    },
    "monument_granite": {"color": [0.215, 0.215, 0.22], "rough": 0.38, "texture_set": "granite_honed_tint",
                         "set_tile": True, "splash_h": 0.25},
    # ADR 0325: stone setts of Plac Czarnieckiego in Tykocin (art-source/world/materials/_src/sets_plaza.py). The lattice
    # set carries its own colours (tint 1 at the set mean); the neutral row set is tinted red (border band) or granite
    # grey (walks around the lawns). Mesh UV0 in metres (paved.py: plaza `uv_frame` / dominant axis of the strip).
    "plaza_sett_lattice": {"color": _set_mean("sett_lattice_tykocin", [0.245, 0.215, 0.205]), "rough": 0.85,
                           "surface": "paving_stones", "texture_set": "sett_lattice_tykocin", "set_tile": True,
                           "macro": [28.0, 0.16]},
    "plaza_sett_red": {"color": [0.205, 0.114, 0.088], "rough": 0.85, "surface": "paving_stones",
                       "texture_set": "sett_rows_tint", "set_tile": True, "macro": [24.0, 0.16]},
    "plaza_sett_grey": {"color": [0.235, 0.232, 0.224], "rough": 0.85, "surface": "paving_stones",
                        "texture_set": "sett_rows_tint", "set_tile": True, "macro": [24.0, 0.22]},
    "monument_sandstone": {"color": [0.30, 0.275, 0.235], "rough": 0.9, "texture_set": "plaster", "splash_h": 0.6},
    "monument_gilt": {"color": [0.55, 0.40, 0.10], "rough": 0.4, "metal": 0.8},
    # ADR 0320 dopisek (tykocin-plaza-s24): Czarniecki monument in Tykocin as a hero asset. The stone is weathered
    # sandstone: the modulation set carries grain, pits and thin rain tails, the asset's COLOR_0 (facade_tint: albedo *=
    # 2 * rgb) carries the baked large-scale weathering - crust in the hollows, run-off under the ledges, lichen, the
    # paler renewed block. Colour WORKING_VALUE against Commons 01 / 08 (sunlit stone; a photo is not an albedo).
    "monument_sandstone_aged": {"color": [0.37, 0.335, 0.265], "rough": 0.92, "texture_set": "sandstone_weathered_tint",
                                "set_tile": True, "facade_tint": True},
    # benches and planter boxes of the square: dark stained softwood, per-board wear in COLOR_0 (bleached grey, replaced
    # pale boards, rubbed seat edge). Starts with "wood_planks" on purpose (tint_linear like every board material).
    "wood_planks_bench": {"color": [0.105, 0.066, 0.040], "rough": 0.78, "texture_set": "wood_siding", "set_tile": True,
                          "set_tile_m": [3.0, 2.6], "facade_tint": True},
    # flower mass of the planters (begonias at the monument, petunias on the edges): foliage set, blossom / leaf colour
    # per vertex in COLOR_0 (tint = 2 * rgb, so the base sits between red, green and purple). plaza-barn-fix-s24: base
    # moved toward red (0.25, 0.08, 0.15 -> 0.30, 0.07, 0.12): carmine begonia = (0.48, 0.008, 0.036) linear with the
    # BEGONIA tint, leaf = (0.03, 0.067, 0.018) - no grey-violet mix (WORKING_VALUE against Commons 01 / 08)
    "planter_flowers": {"color": [0.30, 0.07, 0.12], "rough": 0.95, "texture_set": "hedge_foliage", "facade_tint": True},
    "truss_steel": {"color": [0.40, 0.41, 0.41], "rough": 0.62, "metal": 0.15},
    "bridge_steel_oxide": {"color": [0.17, 0.10, 0.066], "rough": 0.82, "metal": 0.12},
    # piers, abutments and footway slabs of the truss bridge: the precast-concrete modulation set projected in world
    # metres like bridge_concrete (viaduct_concrete carries the red cornice paint of the Andersa viaduct: r1 render)
    "truss_concrete": {"color": [0.27, 0.265, 0.25], "rough": 0.88, "surface": "concrete",
                       "texture_set": "concrete_precast", "uv": "planar"},
    "truss_rail_blue": {"color": [0.035, 0.16, 0.42], "rough": 0.55, "metal": 0.1},
    "truss_picket": {"color": [0.58, 0.59, 0.58], "rough": 0.6, "cast_shadows": False},
    "bridge_fascia_green": {"color": [0.07, 0.17, 0.10], "rough": 0.7},
    "pier_yellow": {"color": [0.46, 0.40, 0.17], "rough": 0.85},
    # transparent noise screens (PMMA / laminated glass, viaduct decks): clear sheet with a faint green edge tint, sky
    # reflection, road-spray film on the lowest ~0.9 m (Kamion/World Car Glass; UV0 v = 1 at the foot -> -0.25 at the
    # top, roads.meshing). Review r6 W-N2: the flat 0.55/0.60/0.60 alpha 0.22 sheet read as solid mint. WORKING_VALUE
    # ADR 0127 (review s11-0125 P1: at alpha 0.10 the sheet made no plane): alpha stays; "screen" switches the shader
    # to the free-standing sheet model - horizon sky in grazing reflections, a uniform matt film of aged PMMA (haze)
    # and, on the viaduct screens (noise_glass_lined, Mapillary 494288258686575), printed horizontal lines every
    # ~0.1 m: stripe = [lines per UV0 v unit (v spans 1.25 over the 2.75 m sheet -> 22), strength, duty]. WORKING_VALUE
    "noise_glass": {"color": [0.030, 0.042, 0.040], "rough": 0.04, "alpha": 0.10, "blend": True, "shader": "car_glass",
                    "dust": 0.75, "screen": {"horizon_sky": 0.85, "haze": 0.10}},
    # ADR 0139 (review s13-0127 P1: "milky blind"): the photo's sheet is clear - clouds and lamp posts show through
    # it - and its lines are thin, dense and faint: ~50 lines over the 2.75 m sheet of the nearest bay (period
    # ~0.055 m -> 44 per v unit), each a few mm wide. Film 0.06 -> 0.02, line strength 0.45 -> 0.30, duty 0.25 ->
    # 0.12, film colour darker (`haze_color`, linear; default 0.21: a grey print instead of a sunlit white veil). Mean extra opacity of the
    # sheet 0.17 -> 0.056. WORKING_VALUE read off Mapillary 494288258686575.
    "noise_glass_lined": {"color": [0.030, 0.042, 0.040], "rough": 0.04, "alpha": 0.10, "blend": True,
                          "shader": "car_glass", "dust": 0.75,
                          # ADR 0159 (REVIEW s14-0146 / s16 P1): at strength 0.30 the printed lines aliased into a
                          # raster between the posts on Low - the screen read as a mesh fence (494288) and as a
                          # light fence against the trees (810896: dark on the photo). Strength 0.30 -> 0.10
                          # (the lines are real - Mapillary 494288258686575 - but faint). WORKING_VALUE
                          "screen": {"horizon_sky": 0.85, "haze": 0.02, "stripe": [44.0, 0.10, 0.12],
                                     "haze_color": [0.14, 0.145, 0.145]}},
    # authored plantings (streetscape.plantings, review r6 W-N12): red berberis hedge, island bed soil / bark mulch.
    # Linear albedo WORKING_VALUE from the CC0 Bieżeństwa photo (hedge vs asphalt luminance ratio, overcast).
    # Clipped hedges = opaque dark core (interior shade + stems, hedge_foliage set) + alpha leaf shell + loose shoot
    # cards (streetscape.hedge_textures, colours in the texture, sRGB; ADR 0049 addendum). Core albedo ~0.4 x leaf.
    "hedge_berberis": {"color": [0.052, 0.017, 0.015], "rough": 0.90, "surface": "grass", "texture_set": "hedge_foliage"},
    "hedge_privet": {"color": [0.020, 0.030, 0.012], "rough": 0.85, "surface": "grass", "texture_set": "hedge_foliage"},
    "hedge_hornbeam": {"color": [0.026, 0.036, 0.014], "rough": 0.85, "surface": "grass", "texture_set": "hedge_foliage"},
    "hedge_thuja": {"color": [0.016, 0.028, 0.012], "rough": 0.85, "surface": "grass", "texture_set": "hedge_foliage"},
    # Use the importer's alpha-clipped URP Lit path. PlotKit reads garden-tree tint from UV1, which hedge furniture
    # meshes may omit. In a PC High control render, PlotKit produced saturated red/blue until UV1 was supplied.
    **{f"hedge_{kind}_{sp}": {"color": [1.0, 1.0, 1.0], "rough": 0.9 if sp == "privet" else 0.97,
                              "texture": f"hedge_{kind}_{sp}", "alpha_cutoff": 0.5}
       for kind in ("shell", "sprig") for sp in ("berberis", "privet", "hornbeam", "thuja")},
    "bed_soil": {"color": [0.17, 0.13, 0.095], "rough": 0.9, "surface": "grass", "texture_set": "soil_bed"},
    # roundabout centre under the viaduct: loose grey-beige river stones / coarse gravel on a slope (Mapillary CC BY-SA
    # 201270605169291 / 2818555625124739, 2020-08, D42, reference only; ADR 0060). Set gravel_compacted (no pebble set
    # yet), lighter than a road shoulder. WORKING_VALUE.
    "bed_stones": {"color": [0.22, 0.21, 0.195], "rough": 0.95, "surface": "gravel", "texture_set": "gravel_compacted"},
    # sign gantry (streetscape.life_props.sign_gantry)
    # ADR 0127: weathered zinc, mostly dielectric look - with metal 0.9 the lattice mirrored the overcast sky and had no
    # contrast against it (review s11-0125 P1). WORKING_VALUE against Mapillary 3281350541967811 (sun) / 275528677534382.
    "gantry_steel": {"color": [0.25, 0.26, 0.26], "rough": 0.7, "metal": 0.3},
    # hero fire station asset (ADR 0070, streetscape.hero_building): atlas on CC0 scans (colour = atlas mean, so the
    # calibrated-set tint is 1), alpha-tested fence / gate / lettering
    "fire_station": {"color": _set_mean("fire_station", [0.30, 0.33, 0.39]), "rough": 0.8,
                     "surface": "concrete", "texture_set": "fire_station"},
    "fire_station_alpha": {"color": [1.0, 1.0, 1.0], "rough": 0.6, "texture": "fire_station_alpha",
                           "alpha_cutoff": 0.5},
    "fire_station_thuja_shell": {"color": _hero_thuja_shell_tint(), "rough": 0.97,
                                 "texture": "hedge_shell_thuja", "alpha_cutoff": 0.5},
    # landmarks
    "chimney_concrete": {"color": [0.40, 0.40, 0.38], "rough": 0.9},
    "chimney_red": {"color": [0.35, 0.05, 0.04], "rough": 0.85},
    "chimney_white": {"color": [0.62, 0.62, 0.60], "rough": 0.85},
    # collision
    "collision_vehicle": {"color": [1, 0, 1], "rough": 1.0, "surface": "steel", "collision": True},
    "collision_building": {"color": [1, 0, 1], "rough": 1.0, "surface": "concrete", "collision": True},
    "collision_fence": {"color": [1, 0, 1], "rough": 1.0, "surface": "steel", "collision": True},
    "collision_steel": {"color": [1, 0, 1], "rough": 1.0, "surface": "steel", "collision": True},
    # v3.1 facade palette additions (buildings_mesh.BLOCK_WALLS / OFFICE_WALLS, WORKING_VALUE colours)
    "plaster_yellow": {"color": [0.58, 0.50, 0.28], "rough": 0.9, "texture_set": "plaster"},
    "plaster_peach": {"color": [0.58, 0.42, 0.32], "rough": 0.9, "texture_set": "plaster"},
    "plaster_sage": {"color": [0.40, 0.45, 0.36], "rough": 0.9, "texture_set": "plaster"},
    "plaster_white": {"color": [0.76, 0.76, 0.74], "rough": 0.9, "texture_set": "plaster"},
    "plaster_band_grey": {"color": [0.26, 0.27, 0.27], "rough": 0.9, "texture_set": "plaster"},
    # retaining walls of the raised ramps (roads.profile.mark_walled_ramps): block-faced concrete
    "ramp_wall_blocks": {"color": [0.34, 0.33, 0.31], "rough": 0.9, "texture_set": "concrete_blocks_split", "set_tile": True},
    # ADR 0159 after4: reinforced-earth facing panels of the Biezenstwa ramps (bridge_style `wall_mat`): smooth light
    # precast concrete (Mapillary 751431972202262, sunlit: lighter than the split blocks). Colour WORKING_VALUE.
    "ramp_wall_panels": {"color": [0.42, 0.42, 0.40], "rough": 0.85, "texture_set": "concrete_panels_wall", "set_tile": True},
    "ramp_wall_putry": {"color": [0.36, 0.36, 0.34], "rough": 0.87, "texture_set": "concrete_panels_putry",
                       "set_tile": True},
    # ADR 0338: cast-in-place retaining walls of road cuttings / cut-and-cover tunnels (roads/tunnels.py WALL_MAT).
    # UV0 = metres (u along, v up from the footing): the set carries dylatacje co 6 m, weep stains, the damp foot
    # band; TEXCOORD_1 = (u m, 1 + m below the wall top) feeds _RUNOFF (zacieki pod krawędzią / pod płytą),
    # `splash_h` the shader's extra soil band at the foot. Colour WORKING_VALUE (same class as ramp_wall_panels).
    "retaining_wall": {"color": [0.42, 0.415, 0.395], "rough": 0.88, "texture_set": "retaining_wall_cast",
                       "set_tile": True, "splash_h": 0.55, "runoff": True, "runoff_strength": 1.3},
    # far-field backdrop beyond the 2x2 km region border (ADR 0085, streetscape.far_field): one merged submesh per
    # cardinal sector with linear albedo in COLOR_0.rgb, window-mode flag in COLOR_0.a (1 = block/office grid,
    # 0.75 = ribbon windows, 0 = windowless wall/roof/plinth/chimney/pylon), and bay x storey coordinates in TEXCOORD_1.
    "far_field_buildings": {"color": [1.0, 1.0, 1.0], "rough": 0.88, "base": "plaster_white", "vertex_color": True,
                            "window_grid": {"pitch_m": 3.0, "win_w": 0.48, "sill": 0.30, "head": 0.82,
                                            "uv": "TEXCOORD_1"},
                            "glass_color": [0.032, 0.038, 0.046]},
}

# ADR 0081 (r10 r2): Kamion/World PBR declares _Tint as a Color property, so Unity converts the value written by the
# importer from sRGB to linear a second time: every modulation material rendered at about colour ^ 2.2 (measured on
# the r1 renders: plaster_grey 0.36 -> 0.095, plaster_cream [0.55, 0.48, 0.33] -> [0.19, 0.15, 0.09]; an untextured
# material of 0.16 came out LIGHTER than the 0.36 wall above it). `tint_linear` makes the importer write the tint
# gamma-encoded so the shader multiplies by the linear colour of this table. Scoped to the building envelope (walls,
# roofs, doors) - the materials this task renders and reviews; the other modulation materials keep the look they
# were reviewed with until the lead switches the flag on globally (open point in the ADR).
_TINT_LINEAR = ("plaster_", "plinth_", "panel_concrete", "brick_red", "chimney_brick", "hall_wall_", "hall_plinth", "suprasl_",
                "roof_tiles_", "roof_metal_", "roof_sheet_", "wood_planks", "garage_door", "dock_door", "balcony_panel",
                "log_wall_", "fieldstone_", "roof_shingles_", "roof_karp_", "roof_cement_")
for _k, _v in M.items():
    if _k.startswith(_TINT_LINEAR) and "texture_set" in _v:
        _v["tint_linear"] = True
    # ADR 0091: the plaster scan is 2 m of wall; at the shader default (4 m) its trowel marks came out twice their size
    # and read as a coarse relief from the street (r11 r2 render) - same fix as brick in ADR 0081
    if _v.get("texture_set") == "plaster":
        _v["set_tile"] = True
        # ADR 0094: the walls' splash zone (0.6 m) was hidden behind the plinth (0.45-0.9 m); 1.2 m leaves a faint
        # soiled band above the plinth (-10 % at 0.6 m, 0 at 1.2 m) - the tone variation of a facade comes from here
        # and from the run-off streaks, not from the plaster tile (review s9 P1-2). WORKING_VALUE.
        if _k.startswith("plaster_"):
            _v["splash_h"] = 1.2
            # ADR 0348: opt-in per-face / per-gable plaster shade modulation via COLOR_0 (a=0 -> exact no-op on
            # existing tiles without vertex colours, +0 draws / +0 materials).
            _v["facade_tint"] = True
        elif _k == "plinth_dark":
            _v["facade_tint"] = True

# ADR 0081 (r10 r2): run-off streaks under the attic coping also on the render / panel walls of flat-roofed blocks
# and offices (LOD0 only; the wall-top TEXCOORD_1 comes from buildings_mesh, the importer enables _RUNOFF)
for _k, _v in M.items():
    if (_k.startswith("plaster_") or _k == "panel_concrete") and "texture_set" in _v:
        _v["runoff"] = True

# LOD1 far facade materials <wall>__far_<kind> (buildings_mesh.lod1_wall): the wall colour + a window grid the
# shader draws from TEXCOORD_1 (one unit = one window bay x one storey; extras.window_grid in those units).
# Keep in sync with buildings_mesh.FAR_GRID / BLOCK_WALLS / OFFICE_WALLS (test_far_facade_materials).
SKY_OCC_STRUCT_X = 0.5
FAR_GRID = {"block": {"pitch_m": 3.0, "win_w": 0.50, "sill": 0.32, "head": 0.84},
            "office": {"pitch_m": 3.0, "win_w": 0.50, "sill": 0.26, "head": 0.71},
            "ribbon": {"pitch_m": 3.0, "win_w": 1.00, "sill": 0.26, "head": 0.71}}
_FAR_WALLS = {"block": ["plaster_cream", "plaster_grey", "plaster_pastel_blue", "plaster_light", "plaster_yellow",
                        "plaster_peach", "plaster_sage", "panel_concrete", "plaster_accent_terracotta",
                        "plaster_accent_green", "plaster_accent_ochre", "plaster_accent_grey",
                        "plaster_white"],              # ADR 0238: white blocks (typology.BLOCK_WALLS)
              "office": ["plaster_light", "plaster_grey", "plaster_beige", "plaster_white", "brick_red"]}
# klattow-r3-s24: chunk knyszyn 1_4 has an authored ribbon frontage on a plaster_peach wall (frontage.py far_kind);
# without the entry the manifest named a material the table did not hold and the Unity import of the tile failed
# ([WORLD_MATERIAL] plaster_peach__far_ribbon: missing material) on main 8ad119ad9.
_FAR_WALLS["ribbon"] = _FAR_WALLS["office"] + ["plaster_peach"]
for _k, _ws in _FAR_WALLS.items():
    for _w in _ws:
        if _w in M:
            # ADR 0081: the window zone is drawn from the storey rows of the facade_far set (modulation: wall colour x
            # neutral map, UV0 = row atlas metres, streetscape.facade_atlas.FAR_*), not from a shader grid
            M[f"{_w}__far_{_k}"] = {"color": M[_w]["color"], "rough": M[_w]["rough"], "base": _w,
                                    "texture_set": "facade_far", "set_tile": True, "tint_linear": True,
                                    "sky_occ": [SKY_OCC_STRUCT_X, 0.9]}

# Sky occlusion (ADR 0060, review r7 N-2 "no dark accents"): the engine lights the world with the sky SH and a sky
# reflection probe and has no screen-space AO, so (a) faces looking down (deck soffits, eaves, canopy and balcony
# undersides, the head of window reveals) were lit by a ground that is in fact shaded by the same structure, and
# (b) glazing mirrored the bright horizon where a real window sees the street, trees and the buildings opposite.
# [x, y] = Kamion/World Surface / PBR _SkyOcc: x scales the ambient of down-facing faces by 1 - x * max(-n.y, 0),
# y scales near-horizontal reflections (R.y < 0.45) by up to 1 - y. WORKING_VALUE, judged against the CC0 Bieżeństwa
# photo (soffit / fascia ~20 % luma at overcast vs ~30 % before). Not on cars, ground, vegetation, decals or
# collision (cars belong to the vehicle look work; ground faces up).
SKY_OCC_GLASS = [0.0, 0.9]   # r8 after4: 0.6 left glazing at ~40 % luma (target 0.03-0.06 lin.)
SKY_OCC_STRUCT = [0.5, 0.0]
_NO_SKY_OCC = ("car_", "collision_", "decal_", "marking", "hedge_", "lamp_glass", "signal_", "tyre", "rim",
               "trailer_", "tractor_", "vehicle_", "wire", "bed_soil", "noise_glass")
_GLASSY = ("glass", "door_glass", "booth_glass", "shelter_glass", "canopy_glass", "skylight")


def _sky_occ(k, v):
    if k.startswith(_NO_SKY_OCC) or v.get("collision") or v.get("decal") or "surface" in v and v["surface"] in (
            "grass", "asphalt", "paving_stones", "gravel", "sett"):
        return None
    if k in _GLASSY or "window_grid" in v:
        return SKY_OCC_GLASS if k in _GLASSY else [SKY_OCC_STRUCT[0], SKY_OCC_GLASS[1]]
    return SKY_OCC_STRUCT


for _k, _v in M.items():
    _so = _sky_occ(_k, _v)
    if _so is not None:
        _v.setdefault("sky_occ", _so)


# ADR 0097 (zabudowa r5; additive block - the table above is shared with ADR 0086 / 0098, so the building changes of
# this round are applied here, in place, after it):
# - review 0094 P2-e "szczyt 251/241/210 (R przy klipie)" in High clear: plaster_cream albedo -8 % (the review's own
#   alternative to an exposure change, which belongs to the lighting work, ADR 0098). In place: the LOD1 far
#   materials share the colour list.
# - review 0094 P1-a / P2-g "rozbryzgu nie widać": the plinth 0.20 -> 0.24 (dark mineral plaster; the shader's splash
#   multiplier is fixed, so a lighter base is what makes 8-10 sRGB levels of splash) and its splash zone 0.5 -> 0.8 m.
#   WORKING_VALUE both.
M["plaster_cream"]["color"][:] = [round(c * 0.92, 4) for c in M["plaster_cream"]["color"]]
M["plinth_dark"]["color"][:] = [0.24, 0.24, 0.235]
M["plinth_dark"]["splash_h"] = 0.8
# ADR 0102: additive, furniture-only atlas bindings; existing shared pigments and the linear tint contract stay intact.
for _kind, _base in (("galv", "steel_galv"), ("grey", "steel_painted_grey"),
                     ("concrete", "concrete_pole"), ("bollard", "steel_painted")):
    M[f"furniture_{_kind}"] = {**M[_base], "texture": f"furniture_{_kind}"}
M["furniture_footing"] = {**M["concrete_base"], "texture": "furniture_concrete"}



# ADR 0107 (zabudowa r6; additive block, same rule as the ADR 0097 block above):
# - review 0097 P1-e "spody i boki płyt balkonowych 38-40 sRGB przy ścianie 100-150": the slab was raw concrete 0.30
#   with the ambient of its underside halved (SKY_OCC_STRUCT). Balcony slabs of the insulated blocks are rendered and
#   painted with the facade (light grey / off-white underside on the CC0 Putry photos, refs/cm121537425): albedo 0.52,
#   and no halving of the down-facing ambient (like soffit_boards, ADR 0094) - the ground SH term is already the dark
#   side of the ambient. WORKING_VALUE, target: underside >= 55-60 % of the wall luminance at overcast.
M["balcony_slab"]["color"][:] = [0.52, 0.515, 0.50]
M["balcony_slab"]["sky_occ"] = [0.0, 0.0]
# - review 0097 P2-n "dachówka: regularne pasy, jednolity ton": the 1.4 m roof_tiles set repeats its 7 x 4 tiles; a
#   macro tone drift of 7 m / 0.16 (importer `macro` = [size m, strength], as on brick_red: lots, weathering, moss on
#   the north slope) breaks the repeat over a slope. Tile roofs only - a pressed metal sheet is one tone. WORKING_VALUE.
#   ADR 0316: also the plain and the cement tile; the new sets are 4.2 m with clustered tone, the drift stays.
for _k in ("roof_tiles_red", "roof_tiles_brown", "roof_karp_red", "roof_cement_grey"):
    M[_k]["macro"] = [7.0, 0.16]

# weathering-s24 (ADR 0238 / 0348 addendum; critic s24 wave 11 "dachy zbyt czyste"): `roof_weather` = Kamion/World PBR
# _ROOF_WEATHER on the pitched coverings: [tile width m, course m, half-offset courses 0/1, odd-tile strength, moss,
# dirt runs, lichen]. The tile grid is the grid of the set (art-source/world/materials/_src/sets_roof.py: S-tile 21 rolls
# x 12 courses, karpiowka 23 x 28 half-offset, zakladkowa 18 x 12 half-offset, all on 4.2 m), so an odd tile is a whole
# tile. Metal / sheet: no tile grid, little moss (a film of dust and runs). The weathering itself is driven by COLOR_0
# of the covering, written only in regions that opt in (`facade_rules: roof_weathering: true`); everywhere else the
# keyword runs on a = 0 and changes nothing. Strengths WORKING_VALUE (refs Data/raw/refs/posesje, tykocin-rynek-commons).
ROOF_WEATHER = {
    "roof_tiles_red": [0.2, 0.35, 0, 1.0, 1.0, 1.0, 1.0],
    "roof_tiles_old": [0.2, 0.35, 0, 0.7, 0.8, 0.9, 0.8],       # the set already carries per-tile tone and moss
    "roof_karp_red": [4.2 / 23, 4.2 / 28, 1, 1.0, 1.0, 1.0, 1.0],
    "roof_tiles_brown": [4.2 / 18, 0.35, 1, 0.6, 1.0, 1.0, 1.0],   # factory tone: fewer odd tiles
    "roof_cement_grey": [4.2 / 18, 0.35, 1, 0.8, 1.2, 1.0, 1.2],
    "roof_metal_graphite": [0.0, 0.0, 0, 0.0, 0.15, 0.8, 0.0],
    "roof_sheet_grey": [0.0, 0.0, 0, 0.0, 0.25, 1.0, 0.3],
    "roof_shingles_grey": [0.0, 0.0, 0, 0.0, 1.2, 0.8, 1.0],
}
for _k, _v in ROOF_WEATHER.items():
    M[_k]["roof_weather"] = [round(float(x), 5) for x in _v]

# weathering-s24 (critic s24 wave 11 "zużycie i osadzenie 5/10: cokoły bez rozprysków, brak ciemniejszego pasa na styku
# ściana-grunt"): `splash_band` = [height m, strength, spatter] of the ground-contact band of Kamion/World PBR _SPLASH -
# a darker, browner band with a ragged top over the last 0.2-0.4 m above the terrain (UV0.v of plinths = metres above
# the terrain at the wall), soil specks thrown up by the rain (Medium+) and a damp line in the last 7 cm. Material only
# (no mesh change, +0 draws). WORKING_VALUE.
SPLASH_BAND = {"plinth_dark": [0.32, 0.85, 1.0], "plinth_grey": [0.32, 0.85, 1.0], "fieldstone_plinth": [0.28, 0.7, 0.8],
               "hall_plinth": [0.25, 0.7, 0.8], "brick_red": [0.3, 0.6, 0.8], "panel_concrete": [0.3, 0.6, 0.8]}
for _k, _v in SPLASH_BAND.items():
    M[_k]["splash_band"] = _v
M["fieldstone_plinth"].setdefault("splash_h", 0.5)      # _SPLASH on (the band lives in it)
for _k, _v in M.items():
    if (_k.startswith(("plaster_", "log_wall_", "wood_planks")) and "__" not in _k and "texture_set" in _v
            and "splash_band" not in _v):
        _v["splash_band"] = [0.3, 0.75, 1.0]
        _v.setdefault("splash_h", 1.2 if _k.startswith("plaster_") else 0.5)


# ADR 0114 (zabudowa r7, house plots; additive block):
# - `plot_kit`: ONE alpha-clip atlas (streetscape.plot_kit, colours in the texture, sRGB) for every fence / gate /
#   garden plant of the single-family plots, so a chunk full of plots is one draw. Matt (rough 0.85, no metal): the
#   galvanised mesh of ADR 0107 (metal 0.9, albedo 0.40) clipped to white under the overcast sky (review 0107 P1-r7-b).
# - `plot_lawn`: the mown lawn inside a plot, a draped surface of the grass_verge set. Lighter and yellower than the
#   rough grass outside the fence (WORKING_VALUE, refs P13 / P19 / C04: a lawn reads ~1.3x the luminance of the
#   unmown verge next to it).
# ADR 0124: `vertex_color` - COLOR_0 selects hard surface (a = 0, rgb * 2 = ageing tint) / foliage (a = 1, rgb = normal);
# `shader` - the importer swaps URP Lit for Kamion/World PlotKit (two-sided panels lit correctly, plants as volumes).
M["plot_kit"] = {"color": [1.0, 1.0, 1.0], "rough": 0.85, "texture": "plot_kit", "alpha_cutoff": 0.5, "vertex_color": True,
                 "shader": "Kamion/World PlotKit"}
M["plot_lawn"] = {"color": [0.150, 0.200, 0.060], "rough": 0.95, "surface": "grass", "texture_set": "grass_verge"}

# ADR 0120, furniture-only alias: the shallow lamp footing keeps the concrete-base pigment,
# but no longer samples the dirty ground line of the entire concrete pole atlas (review I3).
# Existing material identity/slot count, linear tint and tiling rules stay unchanged.
M["furniture_footing"] = {**M["furniture_footing"], "texture": "furniture_footing"}

# ADR 0120: one existing material identity. Only panel_fence COLOR_0 markers activate this detail;
# gates and noise-wall plinths retain the unmarked path. No texture_set/_Tile/_Tint contract changes.
M["concrete_plinth"] = {**M["concrete_plinth"], "furniture_plinth_detail": {
    "texture": "furniture_plinth", "tile_m": 1.0, "dirt_h": 0.25, "dirt_strength": 0.55}}

# ADR0118 r1: asphalt-only overrides of the road material table (MATERIALS.update(M)).
# WORKING_VALUE: judged against local photo wheel/centre ratio 0.67, not measured physical albedo.
# No road generator/geometry change; fresh SMA deliberately has no old-road damage opt-in.
M["road_asphalt"] = {"color": [0.081, 0.08, 0.079], "rough": 0.9, "surface": "asphalt",
                     "texture_set": "asphalt_worn",
                     "asphalt_wear": {"tone": 0.90, "wheel_darkening": 0.45, "low_cracks": 1.0,
                                      "low_photo_detail": 0.75}}
# WORKING_VALUE: a 25 mm bituminous saw-cut seal, fresh darker fill and aged lighter aggregate.
# UV0 is normalised by yard_wear before chunking; base/normal textures still use world metres.
# build #3 P2 (DW671 t=2541/3221): aged patches measured 1.47x the surrounding road in linear luminance (sRGB 128 vs
# 107) - the road carries _ROADWEAR darkening (tone 0.90, wheel paths, drip band) that the decal does not. Tones
# lowered so an old repair sits within a few % of the road and a fresh one reads darker. WORKING_VALUE.
# ADR 0323 (critic wave 6 pkt 2.2): overband 25 -> 60 mm mean (hand-poured, 30-90 mm in the shader), darker; a fresh
# repair clearly darker than the road (0.60), an old one near it (0.82). WORKING_VALUE.
# r3: aged 0.82 x the importer's age tint 1.29 put an old repair exactly on the road tone (render r2: 273 patches in
# the tile, none readable); 0.55 / 0.68 -> old repair ~0.75 x the road, fresh ~0.47 x.
# road-patches-s24 (critic wave 11 pkt 2): the overband is 2-4 cm (width 0.032 x 0.70-1.00 in the shader), straddles
# the cut and is composited with its own opacity (it used to fade on the alpha ramp of the patch edge); a little darker.
M["decal_patch"]["asphalt_patch_seam"] = {"width_m": 0.032, "darkening": 0.80,
                                         "fresh_tone": 0.55, "aged_tone": 0.68}
M["decal_patch"]["asphalt_wear"] = {"low_photo_detail": 0.75}
# Restore authored wheel wear (0099 halved it in C#). Keep all coefficients visible here.
# Glyphs share the transverse encoding: their readability is an explicit visual control, not a claimed fix.
from roads.standards import MARKING_LIFT as _ASPHALT_PAINT_LIFT
M["marking_white"] = {"color": [0.55, 0.55, 0.54], "rough": 0.65, "surface": "paint",
                      "texture_set": "asphalt_worn", "decal": True, "depth_offset_m": _ASPHALT_PAINT_LIFT,
                      "paint": {"wheel_wear": 0.85, "age_wear": 0.25, "dirt": 0.38, "line_w_m": 0.12,
                                "fresh_surface_from_road": True, "asphalt_underlay": True,
                                "fresh_wheel_scale": 0.0, "fresh_age_scale": 0.0,
                                "fresh_dirt_scale": 1.0, "fresh_underlay_scale": 0.9375},
                      "asphalt_wear": {"tone": 0.90, "wheel_darkening": 0.45, "low_cracks": 1.0,
                                       "low_photo_detail": 0.75, "wheel_polish": 0.6, "drip_band": 0.22}}
# WORKING_VALUE: 0.85 legacy opacity × 1.15 = 0.9775, only for roads.decals traffic-stop stains.
# Private-yard/gate/bus oil retains UV1.x=0 and the previous material response.
M["decal_oil"]["traffic_opacity_scale"] = 1.15
# ADR 0194 (REVIEW s19-0179 P2 "jasne rozmyte splaty"): oil soaked into asphalt stays matt; the atlas cores carried
# smoothness ~0.5 on a flat decal normal, so the overcast sky reflected off them at grazing angles. Smoothness of an old
# stain / the freshest film (asphalt_worn = 0.09) and a coverage gamma < 1 for a denser core. WORKING_VALUE.
M["decal_oil"]["oil_look"] = {"smooth_aged": 0.10, "smooth_fresh": 0.22, "coverage_gamma": 0.7}
# ADR 0194: yard grime follows the traffic (paved UV1 = distance to area edge, to a building wall): damp / oily pools
# along dock walls (trucks stand) and edges (water, fines), the open middle swept clean. Threshold offsets on the
# ADR 0060 macro pool (0.62 = ~16 % of the area). WORKING_VALUE, judged on the chase / route_s1066 frames.
_GRIME_TRAFFIC = {"open_clean": 0.07, "busy_damp": 0.04, "wall_zone_m": 18.0}
for _k in ("yard_paving", "yard_concrete", "yard_slabs", "yard_asphalt", "yard_behaton", "yard_concrete_worn"):
    if _k in M:
        M[_k] = {**M[_k], "grime_traffic": dict(_GRIME_TRAFFIC)}


def _underdeck_pier_paint(default):
    """ADR 0119: opt-in pigment for the existing DK8 pier material only."""
    import json
    import math
    from pathlib import Path
    path = Path(__file__).resolve().parents[3] / "Data/Regions/bialystok-industrial-c/viaduct_underdeck.json"
    try:
        paint = json.loads(path.read_text(encoding="utf-8")).get("pier_paint", {})
        color = paint.get("color_linear")
        if paint.get("enabled") is True and isinstance(color, list) and len(color) == 3:
            if all(isinstance(c, (int, float)) and not isinstance(c, bool) and math.isfinite(c) and 0 <= c <= 1 for c in color):
                return list(color)
    except (OSError, ValueError, TypeError):
        pass
    return default


M["pier_yellow"]["color"] = _underdeck_pier_paint(M["pier_yellow"]["color"])


def _underdeck_pier_weather():
    """ADR 0119: reuse existing concrete modulation/splash/runoff behind a data flag."""
    import json
    import math
    from pathlib import Path
    path = Path(__file__).resolve().parents[3] / "Data/Regions/bialystok-industrial-c/viaduct_underdeck.json"
    try:
        cfg = json.loads(path.read_text(encoding="utf-8"))
        paint = cfg.get("pier_paint", {})
        if cfg.get("set", {}).get("paint_weathering") is True and paint.get("enabled") is True:
            height = float(paint.get("splash_h_m", .8))
            if math.isfinite(height) and .1 <= height <= 1.5:
                return {"texture_set": "concrete_precast", "splash_h": height, "runoff": True}
    except (OSError, ValueError, TypeError):
        pass
    return {}


M["pier_yellow"].update(_underdeck_pier_weather())

# ADR0120 r2: explicit road-sign assembly recipe; face IDs come from current props metadata.
M["plate_back"] = {**M["plate_back"], "furniture_sign_fronts": {
    "gain": 800.0,  # uncalibrated display coefficient, WORKING_VALUE
    "type_2_gain": 800.0 * FOIL_TYPE_2_WHITE_RATIO,  # WORKING_VALUE, ratio of white minima at one test angle
}}

# ADR0118 r2: material-only road aliases; geometry belongs to roads/ (Claude).
# WORKING_VALUE: mineral film on kerbs, dry footway joints without oily-looking pools.
# Reuse existing Mask.B and macro on kerbs, existing _GRIME fetch on the footway.
# Yard paving / behaton and Kwadrat materials retain their original defaults.
M["curb_concrete"] = {"color": [0.28, 0.278, 0.27], "rough": 0.85, "surface": "concrete_kerb",
                      "texture_set": "kerb_concrete_1m",
                      "kerb_wear": {"joint_dirt": 0.35, "mineral_film": 0.16, "film_threshold": 0.55}}
M["sidewalk_paving"] = {"color": [0.26, 0.255, 0.245], "rough": 0.85, "surface": "paving_stones",
                        "texture_set": "paving_20x10_grey",
                        "ground_grime": {"damp_darkening": 0.18, "damp_threshold": 0.65,
                                         "joint_dirt": 0.45, "damp_gloss": 0.15}}

# The gate's entry island also uses sidewalk_paving. Exclude the whole separately owned
# Kwadrat site, not merely its yard material IDs. Conservative local-E/N envelope:
# authored points E=493.4..765, N=-551..-343 plus entry node (627.592,-585.783),
# with a buffer for the gate / kerb returns. Read-only source: regional overrides / graph.
# These are scope bounds, not a survey of the site. No override/mesh/hero asset is edited.
for _asphalt_ground_id in ("curb_concrete", "sidewalk_paving"):
    M[_asphalt_ground_id]["ground_wear_exclude_local_en"] = [400.0, -700.0, 850.0, -250.0]

# ADR 0237 (research R6 pavements-kerbs): surface types of footways beside `sidewalk_paving` (grey 20 x 10 blocks).
# streetscape.pavements chooses the type per piece of footway; the wear parameters are those of sidewalk_paving.
# - `sidewalk_slabs`: 35 x 35 cm concrete slabs (R6-025; set sidewalk_slab_35, CC0 scan scaled to 35 cm, ADR 0063).
#   Colour = the set's calibrated mean (tint 1).
# - `sidewalk_paving_red`: red-brown 20 x 10 concrete blocks. Set paving_20x10_tint = the grey block scan as a neutral
#   modulation map (engine albedo = 2 x colour x map), so joints, relief and per-block tone are those of the grey
#   blocks. Colour: WORKING_VALUE from frame F38 (owner photo P11-063, Mickiewicza, overcast): reddest pixels of the
#   strip sRGB 97/76/75 against the grey concrete edging 84/82/82 beside it (R/G 1.28 vs 1.02); one frame, 20 m away,
#   JPEG - to be judged in the render of camera photo_P11-063.
# - `cycle_red` (cycle paths BDOT10k says are laid in blocks): was a flat colour (0.20, 0.06, 0.05) because its set
#   `paving_red` never existed in materials_spec.json; now the same red blocks.
_FOOTWAY_GRIME = M["sidewalk_paving"]["ground_grime"]
M["sidewalk_slabs"] = {"color": [0.27, 0.267, 0.258], "rough": 0.85, "surface": "paving_stones",
                       "texture_set": "sidewalk_slab_35", "ground_grime": dict(_FOOTWAY_GRIME)}
M["sidewalk_paving_red"] = {"color": [0.26, 0.125, 0.11], "rough": 0.85, "surface": "paving_stones",
                            "texture_set": "paving_20x10_tint", "uv": "planar", "ground_grime": dict(_FOOTWAY_GRIME)}
M["cycle_red"] = {"color": [0.26, 0.125, 0.11], "rough": 0.85, "surface": "asphalt",
                  "texture_set": "paving_20x10_tint", "uv": "planar", "ground_grime": dict(_FOOTWAY_GRIME)}

# ADR 0349 (dopisek neon-paving-s24): maska zmienności kostki chodnikowej (domyślne parametry stosowane w
# WorldPbrMaterials.cs dla sidewalk_paving / sidewalk_paving_red / sidewalk_slabs bez modyfikacji extras w GLB
# istniejących kafli), pas płytek ostrzegawczych przy przejściach oraz kontrastowa kostka na zjazdach do posesji.
# Kolory i wagi efektów: WORKING_VALUE (oceniane w renderach clear/overcast High przed|po).
PAVING_VARIATION_DEFAULT = {
    "batch_strength": 0.15, "stain_strength": 0.18, "joint_boost": 0.36,
    "patch_strength": 0.90, "weed_strength": 0.72, "weed_edge_m": 0.45, "block_jitter": 0.13,
}
M["sidewalk_tactile"] = {
    "color": [0.44, 0.32, 0.06], "rough": 0.88, "surface": "paving_stones",
    "texture_set": "paving_20x10_tint", "decal": True, "depth_offset_m": _ASPHALT_PAINT_LIFT,
    "tactile": {"tile_m": 0.25, "pitch_m": 0.05, "dome_r_m": 0.014, "relief": 0.85},
}
M["driveway_paving_red"] = {
    "color": [0.15, 0.094, 0.084], "rough": 0.86, "surface": "paving_stones",
    "texture_set": "paving_20x10_tint", "uv": "planar", "decal": True, "depth_offset_m": 0.006,
    "ground_grime": dict(_FOOTWAY_GRIME),
    "paving_variation": {**PAVING_VARIATION_DEFAULT, "patch_strength": 0.0, "weed_strength": 0.35},
}


# ADR 0129 (G3-B frontage round 2, review 0126 P2; additive block, parameters of the existing Kamion/World PBR
# material - no shader change, no new pass):
# - `showroom_glass`: the full-height panes of a showroom. The shared `glass` (windows) cuts 90 % of the horizon
#   reflection (SKY_OCC_GLASS: a window sees the street) - right for a punched window, a black box for a 29 x 3.5 m
#   shopfront (review: "czarne pudło z czarną kratą"). Here the horizon cut is 70 %: the existing fresnel term mirrors
#   the sky as a gradient (brighter towards the head of the pane, where the reflected ray climbs), the base is a
#   touch lighter and bluer (a lit interior behind the glass). WORKING_VALUE, judged against strudel 2024
#   (469512365899192, 1020363345994649): glazing clearly lighter than the black fascia over it.
# - `frontage_galv`: hot-dip galvanised lattice / flag masts, matt: `downpipe` (metal 0.7) and `steel_galv`
#   (metal 0.9) mirror the overcast sky to white (review: "nogi jasnobiałe", same finding as ADR 0114 plot_kit).
# s13 (first render of round 2): at 0.045 albedo the pane still read black on Low-overcast - seen square-on the
# reflected ray is horizontal (R.y ~ 0, fresnel ~ 0), so the environment term adds nothing whatever the horizon cut.
# The sky mirrored in the pane is therefore carried by the diffuse term: a light blue-grey base that follows the
# ambient probe (grey under overcast, blue under a clear sky). Photo strudel 1020363345994649 (2024): glazing
# about as light as the low sky, far lighter than the fascia (0.05) and the grey walls (0.20). WORKING_VALUE.
M["showroom_glass"] = {"color": [0.26, 0.31, 0.37], "rough": 0.05, "sky_occ": [0.0, 0.70]}
M["frontage_galv"] = {"color": [0.27, 0.28, 0.285], "rough": 0.7, "sky_occ": [0.0, 0.0]}

# ADR0153: opt-in only, preserving every existing material definition and shader.
# The palette stores source linear colours + metal/smoothness; no new Low pass.
M["vehicle_lod_details"] = {"color": [1.0, 1.0, 1.0], "rough": 0.6, "vehicle_lod_atlas": True}


# ADR 0162 (furniture after research G5 / G3; additive block, no existing entry changed):
# - shelter_paint: the BKM shelter atlas (furniture_textures.shelter_atlas: RAL 3020 / graphite frame swatches, bench
#   wood, timetable sheet, information board, D-15 rack) - one opaque slot for the whole frame. Powder coat: matt-satin.
# - shelter_glass_clear: tempered glass panes are clear (G5-001: "szyby ze szkła bezpiecznego"; the old shelter_glass
#   was an opaque near-black sheet) - the noise-screen clear-sheet model, little haze, no printed lines. WORKING_VALUE.
#   The smoked multiwall polycarbonate roof ("poliwęglan komórkowy dymiony") is a swatch of the same atlas.
# - paint_ral1012 / paint_ral3020: U-12a / U-12 / U-5a (ZDM standard 2018, G5-010); linear values of the public sRGB
#   conversions in furniture_textures (RAL1012_SRGB, RAL3020_SRGB), slightly weathered. WORKING_VALUE.
M["shelter_paint"] = {"color": [1.0, 1.0, 1.0], "rough": 0.55, "texture": "bus_shelter_atlas"}
# ADR 0162 d. props-fix-s24: alpha 0.10 -> 0.22 and a lighter blue-grey base: seen from 60-300 m (LOD1 of the BKM shelter) the 10 % sheet
# vanished and only the red frame stayed (review s24 wave 11, P1 7 "wiata jako czerwony kontur"); a clear pane reads as
# a faint sky-tinted surface with the bench and the timetable behind it. WORKING_VALUE.
M["shelter_glass_clear"] = {"color": [0.060, 0.080, 0.085], "rough": 0.04, "alpha": 0.22, "blend": True,
                            "shader": "car_glass", "dust": 0.5, "screen": {"horizon_sky": 0.85, "haze": 0.06}}
M["paint_ral1012"] = {"color": [0.52, 0.42, 0.06], "rough": 0.5}
M["paint_ral3020"] = {"color": [0.55, 0.012, 0.009], "rough": 0.5}
# ADR 0268 (REVIEW s22 0217 visual P2-11): drive cabinet of a level-crossing barrier - sun-faded orange instead of the
# saturated cone_orange (WORKING_VALUE read off Mapillary 1832769196903759 / 1569863873404925, reference only)
M["drive_cabinet_faded"] = {"color": [0.50, 0.21, 0.07], "rough": 0.75}
for _k in ("shelter_paint", "paint_ral1012", "paint_ral3020"):
    M[_k].setdefault("sky_occ", SKY_OCC_STRUCT)
M["shelter_glass_clear"].setdefault("sky_occ", SKY_OCC_GLASS)


# ADR 0183 (additive): red-white blocking posts with chains (streetscape.chain_bollards) - ONE alpha-clip atlas for
# the post, its eyelets and both chains, colours in the texture (sRGB). Satin foil / paint, no metal (WORKING_VALUE).
M["chain_bollard"] = {"color": [1.0, 1.0, 1.0], "rough": 0.5, "texture": "chain_bollard", "alpha_cutoff": 0.5,
                      "sky_occ": SKY_OCC_STRUCT}
# ADR 0185 (Dojlidy, review 0179 P1; additive block, no existing entry changed):
# - hall_wall_smooth: flat-faced sandwich panels laid horizontally (set sandwich_smooth: courses of 1.15 m, no
#   baked streaks) with butt joints every 6 m and one tone per panel (`panel_m`, the shader of ADR 0092). The rule
#   cladding (sandwich_ribbed sampled at the 4 m default, 10 % streak noise in the albedo) read as a grid of blocks
#   on the north hall of the Kuronia plant (CC0 photo P11-094: 16 courses, vertical joints at the column grid).
#   Colour = hall_wall_white (accepted in ADR 0179). `hall_wall_` prefix: wall-top TEXCOORD_1, run-off, splash zone.
# - cladding_vertical_grey: flat panels laid vertically, 1.0 m wide (set cladding_vertical), the light silver grey
#   office block at Kuronia 3 (CC0 photo P11-001). Not a hall_wall_* name: an office wall has no wall-top UV1 on
#   LOD1, so the run-off layer is switched on by `runoff` like on the plaster walls. Colour 0.33 (r1 at 0.47 read
#   white): measured with artifacts/dojbld-0185/measure.py, long wall of the block / white hall across the street =
#   129 / 140 sRGB on the photo (linear 0.85), 107 / 113 in render r3 (0.89). WORKING_VALUE.
M["hall_wall_smooth"] = {"color": [0.55, 0.56, 0.55], "rough": 0.45, "metal": 0.2, "texture_set": "sandwich_smooth",
                         "set_tile": True, "tint_linear": True, "panel_m": [6.0, 1.15], "sky_occ": SKY_OCC_STRUCT}
M["cladding_vertical_grey"] = {"color": [0.33, 0.335, 0.34], "rough": 0.45, "metal": 0.2,
                               "texture_set": "cladding_vertical", "set_tile": True, "tint_linear": True,
                               "runoff": True, "splash_h": 0.6, "sky_occ": SKY_OCC_STRUCT}
for _k in ("office", "ribbon"):
    M[f"cladding_vertical_grey__far_{_k}"] = {
        "color": M["cladding_vertical_grey"]["color"], "rough": 0.45, "base": "cladding_vertical_grey",
        "texture_set": "facade_far", "set_tile": True, "tint_linear": True, "sky_occ": [SKY_OCC_STRUCT_X, 0.9]}
# ADR 0242 (Dojlidy, review s20-0185 P1-1 / P1-4; additive, no existing entry changed except the new key below):
# - cladding_cassette_grey: cassette panels with dominant HORIZONTAL joints (review: joints every ~1 m, vertical
#   butt joints every 3-4 m) for the office block at Kuronia 3 - the existing set sandwich_smooth (courses of
#   1.15 m) with `panel_m` 3.5 m, colour of cladding_vertical_grey (measured in ADR 0185). No new texture set.
#   Module 3.5 x 1.15 m = WORKING_VALUE (the review reads the photo as "ok. 1 m" / "ok. 3-4 m").
# - `runoff_strength` (new optional key, WorldPbrMaterials): multiplier of the run-off layer strength of ONE
#   material. hall_wall_smooth 0.25 (WORKING_VALUE of review s20-0185 P1-4: the plant hall is new and clean on the
#   photo; the hashed halls keep 1). hall_wall_smooth is used by region bialystok-dojlidy only (test_dojbld_0185).
M["hall_wall_smooth"]["runoff_strength"] = 0.25
M["cladding_cassette_grey"] = {"color": [0.33, 0.335, 0.34], "rough": 0.45, "metal": 0.2,
                               "texture_set": "sandwich_smooth", "set_tile": True, "tint_linear": True,
                               "panel_m": [3.5, 1.15], "runoff": True, "runoff_strength": 0.5, "splash_h": 0.6,
                               "sky_occ": SKY_OCC_STRUCT}
for _k in ("office", "ribbon"):
    M[f"cladding_cassette_grey__far_{_k}"] = {
        "color": M["cladding_cassette_grey"]["color"], "rough": 0.45, "base": "cladding_cassette_grey",
        "texture_set": "facade_far", "set_tile": True, "tint_linear": True, "sky_occ": [SKY_OCC_STRUCT_X, 0.9]}

# ADR 0337 (critic build #5 pkt 10): weathered matte hot-dip galvanised steel for road sign posts (Ø60.3 mm).
# Raw `steel_galv` (metal 0.9) mirrors the sky/horizon and drops diffuse shading to 10 %, making a 60 mm post
# lose contrast against rural green fields and overcast skies. Oxidised hot-dip zinc (metal 0.42, rough 0.62,
# WORKING_VALUE) keeps a sunlit metallic edge and a clear shaded side, reusing the existing `furniture_galv`
# texture for subtle zinc grain and ground-line splash (no new texture, 1 slot on sign_post = +0 draws).
# ADR 0337 (critic build #5 pkt 10; sign wear addendum): weathered matte hot-dip galvanised steel vs grey-white
# paint and U-channel profile on municipal roads via `Kamion/Furniture Post` per-instance MPB (+0 draws).
M["sign_post_galv"] = {"color": [0.36, 0.37, 0.38], "rough": 0.62, "metal": 0.42,
                       "texture": "furniture_galv", "sky_occ": SKY_OCC_STRUCT,
                       "shader": "Kamion/Furniture Post"}

# ADR 0346: round straw and wrapped silage bales on rural fields of the ADR 0334 mosaic (streetscape.field_bales).
# Single opaque atlas (`field_bale_atlas`) shared by both prototypes and both LODs (1 material = 0 extra materials
# between variants). Rough 0.80: matt straw without specular glare and soft field-dusted stretch film. WORKING_VALUE.
M["field_bale"] = {"color": [1.0, 1.0, 1.0], "rough": 0.80, "texture": "field_bale_atlas"}

# Wave 14 P2: existing ribbed normals, panel joints and runoff atlas, plus vertex tint.
# Panel size follows the sandwich_ribbed set. Dirt and tint strengths are WORKING_VALUE.
for _hk in ("hall_wall_grey", "hall_wall_silver", "hall_wall_white", "hall_wall_ivory"):
    M[_hk].update({"set_tile": True, "panel_m": [6.0, 1.0], "macro": [32.0, 0.16],
                   "splash_h": 1.15, "splash_band": [0.38, 0.85, 1.0], "facade_tint": True})
for _hk in ("hall_wall_profiled_silver", "hall_wall_graphite", "hall_wall_accent_blue", "hall_wall_accent_red", "hall_wall_accent_green"):
    M[_hk].update({"set_tile": True, "macro": [28.0, 0.14],
                   "splash_h": 1.0, "splash_band": [0.38, 0.78, 1.0], "facade_tint": True})
M["hall_plinth"].update({"splash_h": 0.75, "splash_band": [0.35, 0.88, 1.0], "facade_tint": True})
M["plinth_dark"].update({"splash_band": [0.38, 0.92, 1.0]})
M["plinth_grey"].update({"splash_band": [0.38, 0.90, 1.0], "facade_tint": True})
M["panel_concrete"].update({"splash_h": 1.25, "splash_band": [0.38, 0.85, 1.0], "macro": [24.0, 0.15], "facade_tint": True})
for _pk, _pv in M.items():
    if _pk.startswith("plaster_") and "__" not in _pk and "texture_set" in _pv:
        _pv.update({"splash_band": [0.38, 0.88, 1.0], "facade_tint": True})
        _pv.setdefault("macro", [24.0, 0.12])
    elif "__far_" in _pk:
        _pv["facade_tint"] = True
M["reveal_plaster"]["facade_tint"] = True
M["reveal_hall"]["facade_tint"] = True
M["hall_flashing"]["facade_tint"] = True  # also the shopfront reveal; untouched vertices carry alpha 0

# B-056: local P11-005 palette (WORKING_VALUE), using the existing sheet and plaster sets.
M["hall_wall_kuronia_grey"] = {**M["hall_wall_graphite"], "color": [0.132, 0.135, 0.127]}
M["plaster_kuronia_ivory"] = {**M["plaster_white"], "color": [0.85, 0.76, 0.58]}

# Matte graphite sheet on the Grajewo church and belfry. Same tiling maps as
# the shared roof sheet, with lower specular response on the steep spire.
M["grajewo_roof_graphite"] = {
    "color": [0.061, 0.063, 0.066], "metal": 0.08, "rough": 0.72,
    "set_metal": 0.08, "set_smooth": 0.48, "set_tile": True,
    "sky_occ": SKY_OCC_STRUCT, "texture_set": "trapezoid_sheet",
}
M["grajewo_plaster"] = {
    **M["plaster_yellow"], "color": [0.49, 0.365, 0.185],
    "macro": [16.0, 0.08], "runoff": True, "splash_band": [0.35, 0.85, 1.0], "splash_h": 0.85,
}
M["grajewo_lamp_opal"] = {"color": [0.55, 0.51, 0.41], "rough": 0.56}

# Site-specific bridge finishes (WORKING_VALUE from Commons). Keep shared
# truss, viaduct and guardrail palettes stable.
M.update({
    "bokiny_rail_grey": {"color": [0.11, 0.12, 0.12], "rough": 0.82, "metal": 0.18},
    "bokiny_handrail_oxide": {"color": [0.20, 0.093, 0.042], "rough": 0.86, "metal": 0.06},
    "bokiny_joint_steel": {"color": [0.205, 0.20, 0.18], "rough": 0.72, "metal": 0.18},
    "bokiny_joint_gap": {"color": [0.025, 0.024, 0.022], "rough": 0.94},
    "bridge_concrete_formed": {"color": [0.235, 0.228, 0.214], "rough": 0.88, "surface": "concrete",
                               "texture_set": "retaining_wall_cast", "set_tile": True, "sky_occ": SKY_OCC_STRUCT},
    "bridge_concrete_damp": {"color": [0.125, 0.121, 0.105], "rough": 0.92, "surface": "concrete",
                              "texture_set": "retaining_wall_cast", "set_tile": True, "sky_occ": SKY_OCC_STRUCT},
    "bridge_concrete_revetment": {"color": [0.23, 0.224, 0.210], "rough": 0.89, "surface": "concrete",
                                   "texture_set": "concrete_panels_wall", "set_tile": True, "sky_occ": SKY_OCC_STRUCT},
    "biebrza_rail_blue": {"color": [0.069, 0.126, 0.174], "rough": 0.79, "metal": 0.1},
    "bridge_fascia_biebrza": {"color": [0.073, 0.12, 0.09], "rough": 0.83, "sky_occ": SKY_OCC_STRUCT},
})

# Korycin uses the existing tiled PBR sets with site-specific tones (WORKING_VALUE).
M["korycin_brick"] = {
    **M["brick_red"], "color": [0.38, 0.274, 0.144], "macro": [21.0, 0.11],
    "rough": 0.89,
}
M["korycin_roof_zinc"] = {
    "color": [0.35, 0.36, 0.37], "metal": 0.15, "rough": 0.58,
    "set_metal": 0.15, "set_smooth": 0.43, "set_tile": True, "sky_occ": SKY_OCC_STRUCT,
    "texture_set": "trapezoid_sheet", "tint_linear": True,
}
M["korycin_belfry_tiles"] = {
    "color": [0.135, 0.126, 0.115], "rough": 0.84, "set_tile": True,
    "sky_occ": SKY_OCC_STRUCT, "texture_set": "roof_zakladkowa", "tint_linear": True,
}

# Radule: local tints from the Commons references (WORKING_VALUE).
M["radule_lime"] = {
    **M["plaster_light"], "color": [0.62, 0.505, 0.363],
    "set_tile": True, "macro": [14.0, 0.22], "runoff": True, "runoff_strength": 1.65,
    "splash_h": 1.65, "splash_band": [1.46, 0.68, 0.8],
}
M["radule_ochre"] = {
    **M["plaster_light"], "color": [0.31, 0.215, 0.129], "set_tile": True, "runoff": False,
}
M["radule_plinth"] = {
    **M["fieldstone_plinth"], "color": [0.17, 0.151, 0.125], "splash_band": [0.42, 0.85, 0.9],
}
M["radule_tower_reveal"] = {
    **M["plaster_light"], "color": [0.245, 0.195, 0.135], "set_tile": True, "runoff": False,
}
M["radule_sheet"] = {
    **M["grajewo_roof_graphite"], "color": [0.22, 0.228, 0.229], "set_smooth": 0.56,
    "set_tile": True, "tint_linear": True,
}
M["radule_flashing"] = {"color": [0.096, 0.109, 0.112], "rough": 0.53, "metal": 0.38}
M["radule_window_frame"] = {"color": [0.142, 0.102, 0.060], "rough": 0.63}
M["radule_iron"] = {"color": [0.037, 0.045, 0.043], "rough": 0.64, "metal": 0.20}
M["radule_steps"] = {
    "color": [0.29, 0.272, 0.246], "rough": 0.89, "texture_set": "concrete_precast", "set_tile": True,
}
M["radule_patina"] = {
    "color": [0.033, 0.078, 0.064], "rough": 0.72, "metal": 0.24,
}
M["radule_crown_metal"] = {
    "color": [0.46, 0.31, 0.09], "rough": 0.58, "metal": 0.27,
}
M["radule_lantern_glass"] = {
    "color": [0.079, 0.061, 0.048], "rough": 0.52, "metal": 0.0,
}
