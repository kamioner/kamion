"""Procedural tree library for Podlasie roadsides (our geometry/broadleaf, CC0 pine bark/needles).

    blender -b --factory-startup -P tools/blender/world/make_trees.py

Species: Scots pine (Pinus sylvestris: tall bare trunk, grey-brown lower / orange upper bark, flat irregular
crown of whorled branches), silver birch (Betula pendula: white bark with black lenticels, drooping twigs),
black alder (Alnus glutinosa: monopodial trunk, conical crown), Norway maple (Acer platanoides: short trunk,
broad round crown), small-leaved linden (Tilia cordata: tall ovate dense crown), shrub (hazel/young birch
undergrowth). 3 variants each. Crowns are made of foliage cards (art-source/world/vegetation/leaves_*.png,
streetscape/leaf_textures.py) on a recursive branch skeleton; card normals point away from the crown centre
(soft crown shading). Per variant three LODs:
  <name>        LOD0  trunk + branches + cards  (High, < 150 m)
  <name>.lod1   LOD1  trunk/main limbs + capped stable subset of LOD0 cards at 1.4x size
  <name>.lod2   LOD2  one camera-facing quad with six baked orthographic views
Models are built at the reference height HREF[species]; instances scale by h / HREF.
Output: art-source/world/vegetation/trees.glb, trees_meta.json, impostor_<name>.png
"""

import json
import math
import random
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

REPO = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(REPO / "tools/worldgen"))
from streetscape.foliage_policy import crown_opening, leaf_lod_indices
VEG = REPO / "art-source" / "world" / "vegetation"
ARGV = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
STUDY_OPTIONS = ("--park-linden-study", "--park-linden-study-r2", "--park-linden-study-r3")
if any(option in ARGV for option in STUDY_OPTIONS):
    if sum(option in ARGV for option in STUDY_OPTIONS) != 1:
        raise ValueError("choose one park linden study")
    if "--out" not in ARGV or ARGV.index("--out")+1 >= len(ARGV):
        raise ValueError("--park-linden-study requires --out under this worktree's artifacts")
    study_dir = Path(ARGV[ARGV.index("--out")+1]).resolve()
    if not study_dir.is_relative_to((REPO / "artifacts").resolve()):
        raise ValueError("--park-linden-study output must be under artifacts")
if "--out" in ARGV:
    VEG = Path(ARGV[ARGV.index("--out") + 1]).resolve()
VEG.mkdir(parents=True, exist_ok=True)
HREF = {"pine": 19.0, "birch": 14.0, "alder": 13.0, "maple": 12.0, "linden": 13.5, "shrub": 2.8,
        "spruce": 21.0, "pineyoung": 5.0, "birchyoung": 6.0, "floor": 0.7,
        "poplar": 24.0,  # ADR 0308: Populus x canadensis / nigra of the roadside rows (WORKING_VALUE)
        "willow": 13.5,  # 0227 prototype: all dimensions WORKING_VALUE, no measured willow height
        "oak": 17.0}     # ADR 0352: Quercus robur, open-grown field / roadside form (WORKING_VALUE)
# ADR 0187 (forest wall): species of a Podlasie pine / spruce stand that the first six could not stand in for.
#   spruce      Norway spruce (Picea abies): variants 0, 1 = stand form (live crown from ~0.36-0.46 H, dead stubs
#               below), variant 2 = open-grown / young form with boughs to the ground (understorey, stand edge).
#   pineyoung   Scots pine thicket (mlodnik, 1.5-8 m): whorls of ascending branches from the ground up. A mature
#               pine scaled to 4 m is a bare pole with a tuft - the "stick saplings" of review s19 0179.
#   birchyoung  young silver birch (2-8 m): slender stem, steep thin branches, foliage along the whole stem.
#   floor       forest floor plants (bilberry / fern / seedlings, 0.4-0.9 m): a low mound of cards, no stem, no
#               impostor (culled beyond its LOD1 distance; High tier only, vegetation.place).
# They reuse the existing materials (bark_pine_lower, bark_pine, bark_birch, leaves_pine, leaves_birch,
# leaves_shrub); the only new texture is leaves_spruce.png (streetscape/leaf_textures.py spruce_spray).
NEW_SPECIES = ("spruce", "pineyoung", "birchyoung", "floor")
ADDED_0308 = ("poplar",)
# ADR 0352 (critic s24 wave 11 # 10: no species of the library had a lobed blade or a broad, heavy-limbed crown):
# pedunculate oak - short stout bole, wide rounded crown on level limbs, the darkest green of the broadleaves.
# leaves_oak.png: streetscape/leaf_sprays.py (round-lobed blade). Bark: bark_alder (no new texture). 2 variants.
ADDED_0352 = ("oak",)
# ADR 0339 r2 (critic r5: pale birch crowns among the pines): linear multiplier of the leaf-card and impostor albedo
# of a species, applied by the Unity importer (InstanceImporter.FoliageTint) - no re-bake. leaves_birch.png is 1.45 x
# the linden leaf and 1.85 x the pine needle in linear green (0.120 / 0.083 / 0.065, measured 2026-11-24); x 0.80
# puts it at 0.096, a little less yellow. WORKING_VALUE; a re-bake of the birch atlas should fold it into the texture.
FOLIAGE_TINT = {"birch": [0.74, 0.80, 0.85], "birchyoung": [0.74, 0.80, 0.85]}
# Variants: one per young species (a thicket is uniform; yaw and height vary per instance) - every variant costs the
# Low tier up to three instanced draws (LOD1 bark + foliage, impostor). Build 1 with 2 + 2 young variants raised the
# instanced draws of the forest cameras by 8-30 (artifacts/forest-0187/compare1-dojlidy-Low.tsv).
NVAR = {"spruce": 3, "pineyoung": 1, "birchyoung": 1, "floor": 2, "willow": 1, "poplar": 2, "oak": 2}  # others: 3
IMP_SCALE = {"pineyoung": 0.5}    # impostor views of the pine thicket at half resolution (a filled cone; the airy
# young birch at half resolution left the trim polygon of ImpostorTrim over 60 % of the frame)
NO_IMPOSTOR = ("floor",)
BARK = {"pine": ["bark_pine_lower", "bark_pine"], "birch": ["bark_birch"], "alder": ["bark_alder"],
        "maple": ["bark_maple"], "linden": ["bark_linden"], "shrub": ["bark_shrub"]}


class Geo:
    def __init__(self):
        self.parts = {}     # mat -> (verts, faces, uvs, normals or None)
        self.crown_height = 0
        self.crown_phase = 0

    def _p(self, mat):
        return self.parts.setdefault(mat, ([], [], [], []))

    def tube(self, mat, pts, radii, seg=6, v0=0.0):
        V, F, UV, N = self._p(mat)
        base = len(V)
        L = 0.0
        for i, p in enumerate(pts):
            t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
            ref = Vector((0, 0, 1)) if abs(t.z) < 0.95 else Vector((1, 0, 0))
            u = t.cross(ref).normalized()
            w = t.cross(u)
            if i:
                L += (pts[i] - pts[i - 1]).length
            for k in range(seg + 1):
                a = 2 * math.pi * k / seg
                dvec = u * math.cos(a) + w * math.sin(a)
                V.append(p + dvec * radii[i])
                UV.append((k / seg, (v0 + L) / 2.0))
                N.append(dvec)
        n = seg + 1
        for i in range(len(pts) - 1):
            for k in range(seg):
                a = base + i * n + k
                F.append((a, a + 1, a + n + 1, a + n))

    def quad(self, mat, a, b, c, d, uvs, n):
        """Free quad a-b-c-d with its own UVs and one shading normal (spruce boughs, ADR 0187)."""
        V, F, UV, N = self._p(mat)
        base = len(V)
        for v, uv in zip((a, b, c, d), uvs):
            V.append(v.copy())
            UV.append(uv)
            N.append(n)
        F.append((base, base + 1, base + 2, base + 3))

    def card(self, mat, c, normal, up, size, crown_c):
        if self.crown_height and crown_opening(c, crown_c, self.crown_height, self.crown_phase):
            return
        V, F, UV, N = self._p(mat)
        nrm = normal.normalized()
        r = up.cross(nrm)
        if r.length < 1e-3:
            r = Vector((1, 0, 0))
        r.normalize()
        u = nrm.cross(r).normalized()
        h = size / 2
        base = len(V)
        sn = (c - crown_c)
        sn = (sn.normalized() if sn.length > 1e-3 else Vector((0, 0, 1)))
        sn = (sn + Vector((0, 0, 0.35))).normalized()
        for du, dv, uv in ((-1, -1, (0, 0)), (1, -1, (1, 0)), (1, 1, (1, 1)), (-1, 1, (0, 1))):
            V.append(c + r * du * h + u * dv * h)
            UV.append(uv)
            N.append(sn)
        F.append((base, base + 1, base + 2, base + 3))


def bend_path(p0, d, L, n, rng, wobble, gravity=0.0):
    pts = [p0.copy()]
    dd = d.normalized()
    step = L / n
    for i in range(n):
        dd = (dd + Vector((rng.uniform(-wobble, wobble), rng.uniform(-wobble, wobble), rng.uniform(-wobble, wobble) * 0.5
                           - gravity))).normalized()
        pts.append(pts[-1] + dd * step)
    return pts


def willow_leaf_tile(size, seed):
    """One original twig study. No photo input; proportions WORKING_VALUE."""
    rng=np.random.default_rng(seed)
    yy,xx=np.mgrid[0:size,0:size].astype(float)
    x=(xx+.5)/size; y=(yy+.5)/size
    alpha=np.zeros((size,size),float)
    # Fine central twig; varying curvature changes the silhouette of each tile.
    stem_x=.5+rng.uniform(.015,.040)*np.sin(y*math.pi*rng.uniform(1.2,2.0))
    stem=np.clip((.004-np.abs(x-stem_x))*size+.5,0.,1.)
    alpha=np.maximum(alpha,stem*((y>.08)&(y<.92)))
    count=int(rng.integers(11,15))
    for i in range(count):
        cy=.13+i*(.74/(count-1))+rng.uniform(-.012,.012)
        for sign in (-1.,1.):
            if rng.random()<.08:  # natural gaps, not a solid row on every twig
                continue
            cx=.5+sign*rng.uniform(.065,.14)
            slope=sign*rng.uniform(.25,.60)
            dx=x-cx; dy=y-cy-slope*dx
            radius=np.sqrt((dx/rng.uniform(.07,.13))**2+(dy/rng.uniform(.023,.035))**2)
            alpha=np.maximum(alpha,np.clip((1.-radius)*size*.025+.5,0.,1.))
    tint=np.clip(1.+rng.normal(0.,.025,(size,size,1)),.92,1.08)
    rgb=np.clip(np.array([79.,101.,57.])[None,None,:]*tint,0,255).astype(np.uint8)
    return np.dstack((rgb,np.rint(alpha*255).astype(np.uint8)))


def willow_leaf_atlas(size=512, seed=22027):
    """Original four-variant twig atlas, RGBA uint8 (one shared material).

    Procedurally drawn from mathematical ellipses; no photo/scan input. The
    shape and colour are WORKING_VALUE, not a botanical or albedo measurement.
    Transparent margins reduce mip bleed and permit gaps between hanging twigs.
    """
    if int(size) < 128 or int(size)%2:
        raise ValueError("willow atlas size must be even and at least 128")
    size=int(size)
    cell=size//2
    rgba=np.empty((size,size,4),dtype=np.uint8)
    for i in range(4):
        row,col=divmod(i,2)
        rgba[row*cell:(row+1)*cell,col*cell:(col+1)*cell]=willow_leaf_tile(cell,seed+7919*i)
    return rgba


def willow_card_uv(variant, mirror=False):
    """One quarter of the shared atlas; transparent tile margins prevent bleed."""
    row,col=divmod(int(variant)%4,2)
    u0,u1=col*.5,(col+1)*.5
    v0,v1=row*.5,(row+1)*.5
    return ((u1,v1),(u0,v1),(u0,v0),(u1,v0)) if mirror else ((u0,v1),(u1,v1),(u1,v0),(u0,v0))


def write_willow_leaf_atlas(path):
    """Write only during an explicitly requested willow bake, never on import."""
    pixels=willow_leaf_atlas()
    h,w=pixels.shape[:2]
    im=bpy.data.images.new("leaves_willow_generated",width=w,height=h,alpha=True)
    try:
        im.pixels.foreach_set((pixels.astype(np.float32)/255.).ravel())
        im.filepath_raw=str(path)
        im.file_format="PNG"
        im.save()
    finally:
        bpy.data.images.remove(im)


def park_linden_blueprint(height, variant=0):
    """Experimental 0227 park linden; all dimensions WORKING_VALUE.

    Deterministic original geometry; no reference-photo pixels. Returns one
    candidate list shared verbatim by the High and Low foliage selections.
    """
    H=float(height)
    if not math.isfinite(H) or H <= 0:
        raise ValueError("linden height must be positive and finite")
    rng=random.Random(227130+int(variant))
    trunk=[np.array(x,float)*H for x in ((0,0,-.02),(.008,-.008,.28),(.014,.005,.60),(.008,.012,.91))]
    limbs=[]; cards=[]
    for i in range(12):
        az=2*math.pi*(i/12)+rng.uniform(-.20,.20)
        out=np.array([math.cos(az),math.sin(az),0.]); side=np.array([-out[1],out[0],0.])
        level=.30+.48*((i+.5)/12)
        root=np.array([.008*H,0.,level*H])
        profile=max(.42,math.sin(math.pi*(.16+.76*(i+.5)/12))**.65)
        tip=root+out*(H*.32*profile*rng.uniform(.90,1.12))+np.array([0.,0.,H*rng.uniform(.11,.20)])
        mid=(root+tip)*.5+side*H*rng.uniform(-.025,.025)+np.array([0.,0.,.025*H])
        limbs.append((root,mid,tip))
        for j in range(32):
            t=.12+.86*(j+rng.uniform(.1,.9))/32
            point=root*(1-t)**2+2*mid*t*(1-t)+tip*t*t
            point+=side*H*rng.uniform(-.09,.09)+np.array([0.,0.,H*rng.uniform(-.055,.07)])
            normal=np.array([rng.uniform(-1,1),rng.uniform(-1,1),rng.uniform(-.7,1.0)])
            if np.linalg.norm(normal)<.1: normal=np.array([1.,0.,.5])
            size=H*rng.uniform(.065,.105)
            cards.append((point,normal,size))
    return trunk,limbs,cards


def grow_park_linden(g, height, variant, lod):
    """Separate opt-in study: LOD1 uses exact centres, orientations and sizes from LOD0."""
    trunk,limbs,cards=park_linden_blueprint(height,variant)
    V=lambda p: Vector(tuple(float(x) for x in p))
    g.crown_height=0
    g.tube("bark_linden",[V(p) for p in trunk],[.27,.21,.12,.025],seg=8 if lod==0 else 5)
    for root,mid,tip in limbs:
        g.tube("bark_linden",[V(root),V(mid),V(tip)],[.10,.06,.012],seg=5 if lod==0 else 3)
    indices=range(len(cards)) if lod==0 else leaf_lod_indices(len(cards),227130+variant,share=.45)
    crown=V((0.,0.,height*.64)); up=V((0.,0.,1.))
    for i in indices:
        point,normal,size=cards[int(i)]
        g.card("leaves_linden",V(point),V(normal),up,size,crown)
    return g


def park_linden_blueprint_r2(height, variant=0):
    """WORKING_VALUE: fuller ellipsoidal crown; regular coverage still needs visual QA."""
    H=float(height)
    if not math.isfinite(H) or H <= 0:
        raise ValueError("linden height must be positive and finite")
    rng=random.Random(227230+int(variant))
    trunk=[np.array(x,float)*H for x in ((0,0,-.02),(.008,-.008,.22),(.014,.005,.55),(.008,.012,.91))]
    limbs=[]; cards=[]
    for sector in range(12):
        az=2*math.pi*(sector+.5)/12+rng.uniform(-.08,.08)
        out=np.array([math.cos(az),math.sin(az),0.])
        root=np.array([0.,0.,H*(.24+.22*(sector%4)/3)])
        tip=root+out*(H*rng.uniform(.26,.34))+np.array([0.,0.,H*rng.uniform(.30,.42)])
        mid=(root+tip)*.5+np.array([0.,0.,.05*H])
        limbs.append((root,mid,tip))
        for band in range(6):
            for i in range(8):
                a=2*math.pi*(sector+rng.uniform(.08,.92))/12
                f=(band+rng.uniform(.15,.85))/6
                zf=.25+.69*f
                profile=max(.35,math.sqrt(max(0.,1-((zf-.60)/.39)**2)))
                radius=H*.35*profile*rng.uniform(.25,1.)
                point=np.array([math.cos(a)*radius,math.sin(a)*radius,zf*H])
                normal=np.array([rng.uniform(-1,1),rng.uniform(-1,1),rng.uniform(-.7,1.)])
                if np.linalg.norm(normal)<.1: normal=np.array([1.,0.,.5])
                cards.append((point,normal,H*rng.uniform(.085,.125)))
    return trunk,limbs,cards


def grow_park_linden_r2(g, height, variant, lod):
    """LOD1 retains half the exact cards in every sector and height band."""
    trunk,limbs,cards=park_linden_blueprint_r2(height,variant)
    V=lambda p: Vector(tuple(float(x) for x in p))
    g.crown_height=0
    g.tube("bark_linden",[V(p) for p in trunk],[.27,.21,.12,.025],seg=8 if lod==0 else 5)
    for root,mid,tip in limbs:
        g.tube("bark_linden",[V(root),V(mid),V(tip)],[.10,.06,.012],seg=5 if lod==0 else 3)
    crown=V((0.,0.,height*.60)); up=V((0.,0.,1.))
    for i,(point,normal,size) in enumerate(cards):
        if lod and i%2: continue
        g.card("leaves_linden",V(point),V(normal),up,size,crown)
    return g


def park_linden_blueprint_r3(height, variant=0):
    """WORKING_VALUE: vary contour of r2 while retaining shared LOD candidates."""
    trunk,limbs,cards=park_linden_blueprint_r2(height,variant)
    result=[]
    for i,(point,normal,size) in enumerate(cards):
        sector=i//48
        az=2*math.pi*(sector+.5)/12
        p=point.copy()
        # Continuous azimuthal differences avoid the r2 flat crown skirt and top.
        p[2]+=height*(.045*math.sin(az+.6)+.025*math.sin(3*az+.2))
        zf=p[2]/height
        taper=1.0-.38*max(0.,(zf-.73)/.30)
        p[:2]*=max(.60,taper)*(1.+.08*math.sin(2*az+.5))
        p[2]=min(height*.99,max(height*.18,p[2]))
        result.append((p,normal,size))
    return trunk,limbs,result


def grow_park_linden_r3(g, height, variant, lod):
    """LOD1 retains six of eight exact candidates in every sector and band."""
    trunk,limbs,cards=park_linden_blueprint_r3(height,variant)
    V=lambda p: Vector(tuple(float(x) for x in p))
    g.crown_height=0
    g.tube("bark_linden",[V(p) for p in trunk],[.27,.21,.12,.025],seg=8 if lod==0 else 5)
    for root,mid,tip in limbs:
        g.tube("bark_linden",[V(root),V(mid),V(tip)],[.10,.06,.012],seg=5 if lod==0 else 3)
    crown=V((0.,0.,height*.60)); up=V((0.,0.,1.))
    for i,(point,normal,size) in enumerate(cards):
        if lod and i%8 in (2,6): continue
        g.card("leaves_linden",V(point),V(normal),up,size,crown)
    return g


def willow_blueprint(height, variant=0):
    """Deterministic 0227 weeping-willow study; all proportions WORKING_VALUE.

    This is procedural original geometry, not a scan. The orchard silhouette,
    branch count and heights are not species survey data. Both LODs use these
    exact positions; this helper deliberately has no Blender dependencies.
    """
    H = float(height)
    if not math.isfinite(H) or H <= 0:
        raise ValueError("willow height must be positive and finite")
    rng = random.Random(220270 + int(variant))
    trunk = [np.array(p, float)*H for p in
             ((0., 0., -.02), (.006, -.004, .24), (.015, .006, .68), (.004, .010, .82))]
    limbs, strands = [], []
    for i in range(12):
        angle = 2*math.pi*(i/12.) + rng.uniform(-.17, .17)
        radial = np.array([math.cos(angle), math.sin(angle), 0.])
        side = np.array([-math.sin(angle), math.cos(angle), 0.])
        root = trunk[1]*(1.-i/12.) + trunk[2]*(i/12.)
        root = root + np.array([0., 0., H*rng.uniform(-.035,.045)])
        span = H*rng.uniform(.35,.48)
        tip = root + radial*span + np.array([0.,0.,H*rng.uniform(.24,.36)])
        bend = (root+tip)*.5 + side*(H*rng.uniform(-.025,.025)) + np.array([0.,0.,H*.08])
        limbs.append((root,bend,tip))
        for j in range(10):
            # Cover the whole arch of the limb; clustered endpoints alone make
            # disconnected upright columns rather than a broad drooping crown.
            f = .06 + .92*(j+rng.uniform(.15,.85))/10.
            p = root*(1.-f)**2+2.*bend*f*(1.-f)+tip*f*f
            p = p + side*(H*rng.uniform(-.025,.025))
            drop = H*rng.uniform(.25,.52)
            end = p + radial*(H*rng.uniform(.01,.16)) + side*(H*rng.uniform(-.10,.10))
            # A shared hard clamp created a flat hem (30/120 identical ends).
            end[2] = max(H*rng.uniform(.09,.20),p[2]-drop)
            middle = (p+end)*.5 + radial*(H*rng.uniform(.01,.045)) + side*(H*rng.uniform(-.035,.035))
            width = H*rng.uniform(.035,.105)
            strands.append((p,middle,end,side,radial,width))
    return trunk, limbs, strands


def grow_willow(g, height, variant, lod):
    """Experimental weeping silhouette using only existing, licensed project assets.

    Uses existing project linden bark as a temporary stand-in and an original
    procedural twig atlas. No owner photo pixels are used. Proportions, leaf
    shape and total cost are WORKING_VALUE and need visual / budget QA.
    """
    trunk, limbs, strands = willow_blueprint(height, variant)
    V = lambda p: Vector(tuple(float(x) for x in p))
    g.tube("bark_linden", [V(p) for p in trunk], [.25,.21,.12,.035], seg=7 if lod == 0 else 5)
    for root, bend, tip in limbs:
        g.tube("bark_linden", [V(root),V(bend),V(tip)], [.105,.065,.018], seg=5 if lod == 0 else 3)
    for index,(root,bend,tip) in enumerate(limbs):
        if lod > 0 and index % 2 != 0:
            continue
        # Leafy, inclined branch groups join the upper crown. They follow real
        # structural limbs rather than filling the silhouette with a solid ball.
        horizontal=tip-root; horizontal[2]=0.
        hnorm=float(np.linalg.norm(horizontal))
        if hnorm < 1e-8:
            continue
        radial=horizontal/hnorm
        side=np.array([-radial[1],radial[0],0.])
        for band,(a,b) in enumerate(((root,bend),(bend,tip))):
            for plane,across in enumerate((side,(side+np.array([0.,0.,.5]))/(1.25**.5))):
                delta=across*(height*.055)
                normal=np.cross(across,b-a)
                norm=float(np.linalg.norm(normal))
                if norm < 1e-8:
                    continue
                normal=normal/norm
                g.quad("leaves_willow",V(a-delta),V(a+delta),V(b+delta),V(b-delta),
                       willow_card_uv(index*7+band*3+plane,mirror=(index+plane)%2==1),V(normal))
    for index,(top,middle,end,side,radial,width) in enumerate(strands):
        # LOD1 selects the same strand positions; no unrelated random redraw.
        if lod > 0 and index % 2 != 0:
            continue
        angle=(((index*37)%101)/100.-.5)*.9
        h1=side*math.cos(angle)+radial*math.sin(angle)
        h2=side*math.cos(angle+1.05)+radial*math.sin(angle+1.05)
        for band,(a,b) in enumerate(((top,middle),(middle,end))):
            # Two crossed, vertically hanging cards; gaps between strands remain.
            for plane,horizontal in enumerate((h1,h2)):
                # Taper segments asymmetrically rather than repeating rectangles.
                a_width=width*(.48 if band==0 else .39)
                b_width=width*(.39 if band==0 else .25)
                da,db=horizontal*a_width,horizontal*b_width
                normal=np.cross(horizontal,b-a)
                norm=float(np.linalg.norm(normal))
                if norm < 1e-8:
                    continue
                normal=normal/norm
                g.quad("leaves_willow", V(a-da),V(a+da),V(b+db),V(b-db),
                       willow_card_uv(index*5+band*3+plane,mirror=(index+band+plane)%2==1),V(normal))
    return g


def willow_open_radius(argv):
    """Opt-in A/B for willow only; leave existing trees' pack policy unchanged."""
    if "--willow-open-radius" not in argv:
        return 1
    i=argv.index("--willow-open-radius")
    if i+1>=len(argv) or argv[i+1] not in ("0","1"):
        raise ValueError("--willow-open-radius requires 0 or 1")
    return int(argv[i+1])


def grow(species, variant, lod):
    rng = random.Random(hash((species, variant)) & 0xFFFF if False else (sum(map(ord, species)) * 31 + variant))
    H = HREF[species] * rng.uniform(0.92, 1.08)
    g = Geo()
    g.crown_height = H
    g.crown_phase = variant * 1.73 + sum(map(ord, species)) * .013
    if species == "willow":
        # Only requested explicitly by --include-willow or --quick tree_willow_0.
        return grow_willow(g, H, variant, lod), H
    leaf = f"leaves_{species}"
    cards_keep = 1.0 if lod == 0 else (0.6 if species == "birch" else 0.33)
    csize_k = 1.0 if lod == 0 else (1.5 if species == "birch" else 1.6)
    seg = 8 if lod == 0 else 5
    crng = random.Random(variant * 7 + 3)

    def cards_along(pts, size, n, crown_c, droop=0.0, flat=0.0, start=0.3):
        for i in range(n):
            if crng.random() > cards_keep:
                continue
            t = start + (1 - start) * crng.random()
            k = t * (len(pts) - 1)
            a, b = int(k), min(int(k) + 1, len(pts) - 1)
            p = pts[a].lerp(pts[b], k - a) + Vector((crng.uniform(-0.3, 0.3), crng.uniform(-0.3, 0.3),
                                                      crng.uniform(-0.3, 0.3) - droop))
            nrm = Vector((crng.uniform(-1, 1), crng.uniform(-1, 1), crng.uniform(-1, 1) + flat * 3))
            g.card(leaf, p, nrm, Vector((0, 0, 1)), size * csize_k * crng.uniform(0.8, 1.2), crown_c)

    if species == "pine":
        # mature Scots pine: long clean bole, crown in the top ~35 % that is flattened, asymmetric (a light side)
        # and made of sparse foliage clumps at the ends of a few long, irregular, upturned limbs; whorls have
        # missing branches; no regular tiers, no tuft on a pole
        lean = Vector((rng.uniform(-0.05, 0.05), rng.uniform(-0.05, 0.05), 1))
        trunk = bend_path(Vector((0, 0, -0.3)), lean, H * 0.94, 14, rng, 0.035)
        rad = [0.24 * (1 - i / 14) ** 0.8 + 0.025 for i in range(15)]
        g.tube("bark_pine_lower", trunk[:7], rad[:7], seg)
        g.tube("bark_pine", trunk[6:], rad[6:], seg, v0=H * 0.43)
        cc = trunk[13]
        light = rng.uniform(0, 2 * math.pi)            # side of the stand edge / gap: longer limbs there
        # Mature Scots pine has long lateral scaffold limbs, with visible gaps
        # between their needle fans; a tiny dense tuft on a long pole reads as a
        # lollipop. Different variants keep distinct live-crown depth.
        z0 = H * (0.48 + 0.04 * variant + rng.uniform(-0.025, 0.025))
        z = z0
        nlimb = 0
        while z < H * 0.93:
            f = (z - z0) / (H * 0.93 - z0)
            for _ in range(rng.randint(3, 5)):
                if rng.random() < 0.28:                 # missing / broken branch in the whorl
                    continue
                a = rng.uniform(0, 2 * math.pi)
                bias = 0.65 + 0.55 * max(0.0, math.cos(a - light))
                L = H * (0.13 + 0.10 * math.sin(math.pi * min(1.0, 0.12 + f * 0.85))) * bias * rng.uniform(0.75, 1.12)
                up = rng.uniform(0.12, 0.35) + f * 0.22
                d = Vector((math.cos(a), math.sin(a), up))
                k = z / H * 14
                p0 = trunk[min(int(k), 13)].lerp(trunk[min(int(k) + 1, 14)], k - int(k))
                br = bend_path(p0, d, L, 5, rng, 0.22, gravity=-0.04)
                if lod == 0 or L > 1.8:
                    # ADR 0187: limbs carry the orange upper bark (one material less per pine at both LODs)
                    g.tube("bark_pine", br, [0.07 * (1 - f * 0.4) * (1 - i / 6) + 0.012 for i in range(6)],
                           max(3, seg // 2))
                # foliage clumps: 1-3 dense clusters near the limb end (sparse inside the crown)
                for cl in range(rng.randint(2, 4)):
                    t = rng.uniform(0.38, 1.0)
                    kk = t * (len(br) - 1)
                    ia = int(kk)
                    q = br[ia].lerp(br[min(ia + 1, len(br) - 1)], kk - ia)
                    rcl = rng.uniform(0.55, 0.95) * (0.7 + 0.4 * bias)          # ADR 0308: fuller clumps
                    for _ in range(int((6 + 3.5 * rcl) * (1.0 if lod == 0 else 0.45)) + 1):
                        pc = q + Vector((crng.uniform(-rcl, rcl), crng.uniform(-rcl, rcl), crng.uniform(-0.55, 0.45) * rcl))
                        nrm = Vector((crng.uniform(-1, 1), crng.uniform(-1, 1), crng.uniform(-0.2, 1.4)))
                        g.card(leaf, pc, nrm, Vector((0, 0, 1)), 1.2 * csize_k * crng.uniform(0.8, 1.2), cc)
                nlimb += 1
            z += rng.uniform(0.9, 1.45)
        # leader: the stem ends inside the top clumps (no tuft on a bare pole)
        for _ in range(int(10 * (1.0 if lod == 0 else 0.5))):
            pc = trunk[-1] + Vector((crng.uniform(-1.1, 1.1), crng.uniform(-1.1, 1.1), crng.uniform(-1.2, 0.2)))
            g.card(leaf, pc, Vector((crng.uniform(-1, 1), crng.uniform(-1, 1), 1.2)), Vector((0, 0, 1)), 0.9 * csize_k, cc)
        # dead lower branch stubs
        if lod == 0:
            for _ in range(12):
                zz = rng.uniform(H * 0.25, z0)
                k = zz / H * 14
                p0 = trunk[min(int(k), 14)]
                a = rng.uniform(0, 2 * math.pi)
                g.tube("bark_pine_lower", [p0, p0 + Vector((math.cos(a), math.sin(a), -0.1)) * rng.uniform(0.2, 0.8)],
                       [0.025, 0.008], 3)
        return g, H
    if species in NEW_SPECIES:
        g.crown_height = 0                  # no crown windows (crown_opening): conifers and saplings are closed
        return grow_0187(species, variant, lod, rng, crng, g, H), H
    if species in CROWN and "--legacy-crowns" not in ARGV:
        # ADR 0308: closed lobed crowns (linden, maple, birch, alder, poplar)
        g.crown_height = 0                  # the gaps between lobes are the openings; no cut windows
        return grow_crown(species, variant, lod, rng, crng, g, H), H
    # shrub; the broadleaf code below it is the pre-0308 grower (reference renders: --legacy-crowns)
    if species == "shrub":
        # ADR 0187: hazel / buckthorn clump. The stems splay less and carry leaves from 10 % of their length, with
        # a leafy middle at the base: the old clump (cards from 25 %, wobble 0.2) left single stems standing apart
        # with a detached ball of leaves on top (review s19 0179: crowns not joined to the stems).
        stems = rng.randint(5, 8)
        cc = Vector((0, 0, H * 0.5))
        for _ in range(stems):
            a = rng.uniform(0, 2 * math.pi)
            d = Vector((math.cos(a) * 0.32, math.sin(a) * 0.32, 1))
            st = bend_path(Vector((0, 0, -0.1)), d, H * rng.uniform(0.8, 1.1), 5, rng, 0.11)
            g.tube("bark_shrub", st, [0.03 * (1 - i / 6) + 0.006 for i in range(6)], 4)
            cards_along(st, 0.9, 9, cc, start=0.10)
        for _ in range(6 if lod == 0 else 3):
            pc = Vector((crng.uniform(-0.45, 0.45), crng.uniform(-0.45, 0.45), H * crng.uniform(0.16, 0.42)))
            g.card(leaf, pc, Vector((crng.uniform(-1, 1), crng.uniform(-1, 1), crng.uniform(0.2, 1.2))),
                   Vector((0, 0, 1)), 1.0 * csize_k * crng.uniform(0.85, 1.15), cc)
        return g, H
    trunk_frac = {"birch": 0.30, "alder": 0.28, "maple": 0.28, "linden": 0.30}[species]
    r0 = {"birch": 0.17, "alder": 0.18, "maple": 0.22, "linden": 0.25}[species]
    top = {"birch": 0.94, "alder": 0.95, "maple": 0.84, "linden": 0.92}[species]
    lean = Vector((rng.uniform(-0.06, 0.06), rng.uniform(-0.06, 0.06), 1))
    trunk = bend_path(Vector((0, 0, -0.3)), lean, H * top, 10, rng, 0.04)
    g.tube(BARK[species][0], trunk, [r0 * (1 - i / 10) ** 0.9 + 0.02 for i in range(11)], seg)
    cc = trunk[0] + Vector((0, 0, H * (trunk_frac + 1) / 2))
    nmain = {"birch": 9, "alder": 14, "maple": 8, "linden": 10}[species]
    for b in range(nmain):
        f = trunk_frac + (top - trunk_frac) * (b + rng.uniform(0, 1)) / nmain
        k = f / top * 10
        ia = min(int(k), 9)
        p0 = trunk[ia].lerp(trunk[ia + 1], k - ia)
        a = rng.uniform(0, 2 * math.pi)
        up = {"birch": 0.45, "alder": 0.25, "maple": 0.6, "linden": 0.5}[species]
        rel = (f - trunk_frac) / max(top - trunk_frac, 1e-3)
        profile = max(.25, math.sin(math.pi * (0.10 + rel * .83)) ** .65)
        L = H * {"birch": .27 * profile, "alder": .3 * (1-rel) + .06,
                 "maple": .34 * profile, "linden": .30 * profile}[species]
        L *= rng.uniform(0.75, 1.15)
        d = Vector((math.cos(a), math.sin(a), up))
        br = bend_path(p0, d, L, 5, rng, 0.18)
        g.tube(BARK[species][0] if species != "birch" else "bark_twig", br,
               [r0 * 0.4 * (1 - i / 6) + 0.012 for i in range(6)], max(3, seg // 2))
        nsub = (7 if species == "birch" else 5) if lod == 0 else (5 if species == "birch" else 3)
        for s in range(nsub):
            t = 0.35 + 0.6 * rng.random()
            bi = min(int(t * 5), 4)
            q0 = br[bi].lerp(br[bi + 1], t * 5 - bi)
            a2 = a + rng.uniform(-1.2, 1.2)
            droop = 0.6 if species == "birch" else 0.15
            d2 = Vector((math.cos(a2), math.sin(a2), rng.uniform(-0.2, 0.6)))
            sub = bend_path(q0, d2, L * 0.45, 4, rng, 0.2, gravity=droop * 0.25)
            if lod == 0:
                g.tube("bark_twig", sub, [0.03 * (1 - i / 5) + 0.006 for i in range(5)], 3)
            csz = {"birch": 0.85, "alder": 1.0, "maple": 1.05, "linden": 1.0}[species]
            dens = {"birch": 10, "alder": 12, "maple": 14, "linden": 15}[species]
            cards_along(sub, csz, dens, cc, droop=0.4 if species == "birch" else 0.0, start=0.1)
        # ADR 0187: birch limbs are leafy from the stem outwards (10 cards from 6 % of the limb; 2 fewer on every
        # twig), so the crown is one mass on the stem instead of separate tufts at the limb ends
        cards_along(br, {"birch": .9, "alder": 1.0, "maple": 1.05, "linden": 1.0}[species],
                    10 if species == "birch" else 6, cc, start=0.06 if species == "birch" else 0.20)
        if species == "birch":              # hanging twigs under the limb (Betula pendula)
            cards_along(br, 0.9, 8, cc, droop=0.55, start=0.15)
    if species == "birch":
        # v3.1 (REVIEW r2 #7, "birches without crowns"): the white stem ran bare through the open, drooping crown
        # and read as a pole at 60-250 m. Foliage clumps hug the stem over the whole crown height.
        n_st = 24 if lod == 0 else 14
        for i in range(n_st):
            f = trunk_frac + 0.06 + (top - trunk_frac - 0.02) * (i + crng.random()) / n_st
            k = min(f / top * 10, 9.999)
            q = trunk[int(k)].lerp(trunk[int(k) + 1], k - int(k))
            for _ in range(3):
                pc = q + Vector((crng.uniform(-0.9, 0.9), crng.uniform(-0.9, 0.9), crng.uniform(-0.7, 0.3)))
                nrm = Vector((crng.uniform(-1, 1), crng.uniform(-1, 1), crng.uniform(-0.6, 1.0)))
                g.card(leaf, pc, nrm, Vector((0, 0, 1)), 1.0 * csize_k * crng.uniform(0.8, 1.2), cc)
    return g, H


def grow_0187(species, variant, lod, rng, crng, g, H):
    """Spruce, young pine, young birch and forest-floor plants (ADR 0187). Returns g."""
    up_z = Vector((0, 0, 1))

    def stem(z_top, n, r0, wob, mat, seg, lean=0.02, hidden=False, lod1_base=0):
        ln = Vector((rng.uniform(-lean, lean), rng.uniform(-lean, lean), 1))
        pts = bend_path(Vector((0, 0, -0.3)), ln, z_top + 0.3, n, rng, wob)
        # The young pine's LOD1 lowest whorl clears the ground. Keep just
        # enough of the stem to connect its crown to the buried root.
        sections = lod1_base if hidden and lod == 1 else n
        if sections:
            g.tube(mat, pts[:sections + 1],
                   [r0 * (1 - i / n) ** 0.9 + 0.012 for i in range(sections + 1)], seg)

        def at(z):
            k = min(max((z + 0.3) / (z_top + 0.3) * n, 0.0), n - 1e-3)
            return pts[int(k)].lerp(pts[int(k) + 1], k - int(k))
        return at

    if species == "spruce":
        leaf = "leaves_spruce"
        full = variant == 2
        at = stem(H, 14, 0.25 if not full else 0.21, 0.012, "bark_pine_lower", 8 if lod == 0 else 5, hidden=full)
        z0 = H * (0.05 if full else 0.36 + 0.05 * variant + rng.uniform(-0.02, 0.02))
        rb = H * (0.185 if full else 0.150)                     # crown radius at its base: ~3.2 / 3.9 m at 21 m
        step = H * (0.031 if lod == 0 else 0.056)
        nb = 6 if lod == 0 else 5
        z, a0 = z0, rng.uniform(0, 2 * math.pi)
        while z < H * 0.955:
            f = (z - z0) / (H - z0)
            R = rb * (1 - f) ** 0.85
            if not full:
                R *= 0.6 + 0.4 * min(1.0, f / 0.18)             # the lowest live whorls of a stand tree are short
            a0 += 2.4
            for k in range(nb):
                if lod == 0 and rng.random() < 0.06:
                    continue
                a = a0 + 2 * math.pi * k / nb + rng.uniform(-0.22, 0.22)
                L = max(0.35, R * rng.uniform(0.82, 1.12))
                # ADR 0308: the boughs of one whorl left at one height, level, with level fronds - the crown was a
                # stack of saw-edged plates. Each bough now has its own droop, height and roll about its axis.
                rise = -0.52 + 0.74 * f + rng.uniform(-0.14, 0.14)     # lower boughs droop, the top ones ascend
                L *= rng.uniform(0.78, 1.10)
                p0 = at(z + rng.uniform(-0.45, 0.45) * step)
                dh = Vector((math.cos(a), math.sin(a), 0))
                d = (dh + Vector((0, 0, rise))).normalized()
                tip = p0 + d * L + Vector((0, 0, 0.10 * L))            # sabre: the bough end sweeps up
                # ADR 0308 r2: a bough is a ridge with its twigs hanging to both sides (inverted V along the bough
                # axis) instead of a level frond + one curtain: seen from the road below, the level fronds of a whorl
                # read as a saw-edged plate. Same 4 triangles per bough.
                side = Vector((-math.sin(a), math.cos(a), 0))
                w = max(0.30, 0.40 * L) * (1.0 if lod == 0 else 1.3)
                b0 = p0 + d * 0.04 * L
                hang_k = (1 - 0.30 * f) * (1.0 if lod == 0 else 1.15)
                for sgn in (-1.0, 1.0):
                    th = rng.uniform(0.75, 1.20)                       # 43-69 degrees below the horizontal
                    out_v = side * (sgn * math.cos(th)) - up_z * math.sin(th)
                    wb, wt = w * 1.25 * hang_k, w * 0.95 * hang_k
                    nrm = (dh * 0.55 + side * (sgn * 0.55) + up_z * 0.50).normalized()
                    uo = 0.0 if sgn < 0 else 1.0
                    g.quad(leaf, b0, tip, tip + out_v * wt, b0 + out_v * wb,
                           [(0.5, 0), (0.5, 1), (uo, 1), (uo, 0)], nrm)
            z += step * rng.uniform(0.85, 1.15)
        top = at(H * 0.90)
        for k in range(2):                                             # pointed leader
            a = a0 + k * math.pi / 2
            sv = Vector((math.cos(a), math.sin(a), 0)) * H * 0.020
            g.quad(leaf, top - sv, top + sv, top + sv + up_z * H * 0.105, top - sv + up_z * H * 0.105,
                   [(0, 0), (1, 0), (1, 1), (0, 1)], (Vector((-sv.y, sv.x, 0)).normalized() * 0.4 + up_z * 0.9).normalized())
        if not full and lod == 0:                                      # dead branch stubs under the live crown
            for _ in range(12):
                p0 = at(rng.uniform(H * 0.14, z0))
                a = rng.uniform(0, 2 * math.pi)
                g.tube("bark_pine_lower", [p0, p0 + Vector((math.cos(a), math.sin(a), -0.25)) * rng.uniform(0.4, 1.3)],
                       [0.022, 0.007], 3)
        return g
    if species == "pineyoung":
        leaf = "leaves_pine"
        at = stem(H, 8, 0.055, 0.02, "bark_pine", 5 if lod == 0 else 4,
                  lean=0.03, hidden=True, lod1_base=2)
        cc = Vector((0, 0, H * 0.5))
        z0 = H * (0.08 + 0.05 * variant)
        nwh = 10 if lod == 0 else 7
        a0 = rng.uniform(0, 2 * math.pi)
        for wi in range(nwh):
            f = (wi + 0.5) / nwh
            z = z0 + (H * 0.93 - z0) * f
            R = H * (0.34 + 0.05 * variant) * (1 - f) ** 0.72 * (0.72 + 0.28 * min(1.0, f / 0.15))
            nb = 5
            a0 += 1.9
            for k in range(nb):
                a = a0 + 2 * math.pi * k / nb + rng.uniform(-0.3, 0.3)
                d = Vector((math.cos(a), math.sin(a), 0.55 + 0.55 * f + rng.uniform(-0.1, 0.1))).normalized()
                L = max(0.45, R / max(math.hypot(d.x, d.y), 0.3) * rng.uniform(0.8, 1.15))
                p0 = at(z + rng.uniform(-0.1, 0.1))
                c = p0 + d * L * 0.52
                sidev = Vector((-math.sin(a), math.cos(a), 0))
                g.card(leaf, c, d.cross(sidev), d, L * 1.18 * (1.0 if lod == 0 else 1.3), cc)
                if lod == 0:
                    g.card(leaf, c, sidev, d, L * 1.05, cc)
        for k in range(2):                                             # leader shoot
            a = a0 + k * math.pi / 2
            g.card(leaf, at(H * 0.86) + up_z * H * 0.02, Vector((math.cos(a), math.sin(a), 0)), up_z, H * 0.30, cc)
        return g
    if species == "birchyoung":
        leaf = "leaves_birch"
        csz = 1.0 if lod == 0 else 1.3
        at = stem(H * 0.97, 8, 0.045, 0.03, "bark_birch", 5 if lod == 0 else 4, lean=0.05)
        cc = Vector((0, 0, H * 0.6))
        nbr = 13 if lod == 0 else 10
        lo = 0.16 + 0.05 * variant
        for b in range(nbr):
            f = lo + (0.93 - lo) * (b + rng.random()) / nbr
            rel = (f - lo) / (0.93 - lo)
            L = H * 0.27 * max(0.3, math.sin(math.pi * (0.12 + rel * 0.8)) ** 0.7) * rng.uniform(0.8, 1.15)
            a = rng.uniform(0, 2 * math.pi)
            d = Vector((math.cos(a), math.sin(a), 1.0 + 0.7 * rel))
            br = bend_path(at(f * H), d, L, 3, rng, 0.12, gravity=0.06)
            if lod == 0:
                g.tube("bark_birch", br, [0.016 * (1 - i / 4) + 0.005 for i in range(4)], 3)
            for i in range(4 if lod == 0 else 3):
                t = 0.25 + 0.75 * crng.random()
                k = t * 3
                q = br[min(int(k), 2)].lerp(br[min(int(k) + 1, 3)], k - int(k))
                q = q + Vector((crng.uniform(-0.15, 0.15), crng.uniform(-0.15, 0.15), crng.uniform(-0.3, 0.1)))
                g.card(leaf, q, Vector((crng.uniform(-1, 1), crng.uniform(-1, 1), crng.uniform(-0.3, 1.0))), up_z,
                       0.78 * csz * crng.uniform(0.8, 1.2), cc)
        nst = 10 if lod == 0 else 6
        for i in range(nst):                                           # foliage hugging the stem, top tuft
            f = lo + 0.05 + (0.99 - lo - 0.05) * (i + crng.random()) / nst
            q = at(min(f, 0.96) * H) + Vector((crng.uniform(-0.3, 0.3), crng.uniform(-0.3, 0.3), crng.uniform(-0.2, 0.2)))
            g.card(leaf, q, Vector((crng.uniform(-1, 1), crng.uniform(-1, 1), crng.uniform(-0.3, 1.0))), up_z,
                   0.80 * csz * crng.uniform(0.8, 1.2), cc)
        return g
    # floor: low mound of leaf cards (bilberry, fern, seedlings); the cards dip into the ground
    n = 7 if lod == 0 else 4
    for i in range(n):
        a = 2 * math.pi * i / n + rng.uniform(-0.3, 0.3)
        r = H * rng.uniform(0.2, 0.9)
        c = Vector((math.cos(a) * r, math.sin(a) * r, H * rng.uniform(0.28, 0.45)))
        nrm = Vector((math.cos(a) * 0.9, math.sin(a) * 0.9, rng.uniform(0.8, 1.3)))
        g.card("leaves_shrub", c, nrm, up_z, H * rng.uniform(1.3, 1.75) * (1.0 if lod == 0 else 1.25), Vector((0, 0, -3)))
    return g


# ------------------------------------------------------------------------------------------- broadleaf crowns (ADR 0308)
# The first broadleaf grower hung ~15 one-metre cards within 0.3 m of each of ~50 short twigs: the crown was a handful
# of dense balls on bare limbs with sky between them ("broccoli", owner s24). A roadside linden / maple is one closed
# mass with a lumpy outline: scaffold limbs fork into branches whose leafy ends (lobes) overlap, and the foliage sits in
# the outer shell of the crown. grow_crown builds exactly that: a crown envelope per species (radius over height, with
# azimuthal lobes per variant), scaffold limbs that end on it, forks, and the branchlet cards (streetscape/leaf_sprays.py
# atlas, twig base towards the branch) on the outer side of every lobe. Lobes that the skeleton leaves uncovered are
# filled from the nearest limb, so no part of the outline is a bare stick.
# All proportions are WORKING_VALUE read off the reference photos (Data/raw/refs/commons-trees, Mapillary DK65 / Knyszyn),
# not dendrometric data:
#   bole   clear stem / H                 rmax  largest crown radius / H        peak  its height in the crown (0 base, 1 top)
#   base   crown-base radius / rmax       lo/hi exponents of the lower / upper outline (smaller = fuller)
#   n_sc   scaffold limbs                 rise  height a limb gains (share of the crown height)
#   mono   share of the crown height the stem runs through (1 = monopodial)   arch  0 = limbs leave level, 1 = steep
#   cards  LOD0 branchlet cards           size  card edge in metres at HREF     hang  share of hanging cards (birch)
CROWN = {
    "linden": dict(bole=.17, rmax=.33, peak=.40, base=.55, lo=.70, hi=.62, n_sc=8, rise=(.30, .50), mono=.70, arch=.55,
                   cards=880, size=1.30, hang=.0, r0=.26, bark="bark_linden", lobe=.092),
    "maple": dict(bole=.18, rmax=.375, peak=.42, base=.60, lo=.60, hi=.55, n_sc=7, rise=(.24, .42), mono=.52, arch=.45,
                  cards=720, size=1.50, hang=.0, r0=.24, bark="bark_maple", lobe=.105),
    "birch": dict(bole=.27, rmax=.235, peak=.42, base=.40, lo=.85, hi=.95, n_sc=10, rise=(.26, .42), mono=.96, arch=.80,
                  cards=820, size=1.15, hang=.42, r0=.17, bark="bark_birch", lobe=.080),
    "alder": dict(bole=.22, rmax=.24, peak=.28, base=.55, lo=.80, hi=.95, n_sc=12, rise=(.04, .20), mono=1.0, arch=.25,
                  cards=800, size=1.20, hang=.0, r0=.19, bark="bark_alder", lobe=.080),
    "poplar": dict(bole=.19, rmax=.195, peak=.45, base=.50, lo=.80, hi=.72, n_sc=14, rise=(.12, .32), mono=1.0, arch=.85,
                   cards=960, size=1.80, hang=.0, r0=.32, bark="bark_linden", lobe=.072),
    # ADR 0352: open-grown oak - crown wider than any other species of the set (2 r / H 0.94), widest below the middle,
    # few heavy limbs that leave the short bole almost level, a flat-domed top; fewer, larger foliage masses (lobe).
    "oak": dict(bole=.16, rmax=.47, peak=.38, base=.62, lo=.55, hi=.46, n_sc=7, rise=(.14, .34), mono=.42, arch=.28,
                cards=860, size=2.05, hang=.0, r0=.40, bark="bark_alder", lobe=.125),
}


def spray_uv(cell, mirror=False):
    """UVs of cell 0..3 of a 2 x 2 branchlet atlas (= streetscape.leaf_sprays.cell_uv; v = 0 is the twig base)."""
    r, c = divmod(int(cell) % 4, 2)
    u0, u1 = c / 2, (c + 1) / 2
    v1, v0 = 1.0 - r / 2, 1.0 - (r + 1) / 2
    if mirror:
        u0, u1 = u1, u0
    return ((u0, v0), (u1, v0), (u1, v1), (u0, v1))


def crown_radius(P, u, phi, ph):
    """Envelope radius / H of crown form P at relative crown height u (0..1) and azimuth phi; ph = variant phases."""
    u = min(max(u, 0.0), 1.0)
    if u < P["peak"]:
        r = P["base"] + (1.0 - P["base"]) * math.sin(math.pi / 2 * u / P["peak"]) ** P["lo"]
    else:
        r = max(0.0, math.cos(math.pi / 2 * (u - P["peak"]) / (1.0 - P["peak"]))) ** P["hi"]
    wav = (1.0 + 0.12 * math.sin(phi + ph[0]) + 0.11 * math.sin(2 * phi + ph[1] + 2.0 * u)
           + 0.09 * math.sin(3 * phi + ph[2] - 3.0 * u) + 0.06 * math.sin(5 * phi + ph[3] + 6.0 * u))
    return P["rmax"] * r * wav


def _unit(rng):
    while True:
        v = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1)))
        if 1e-3 < v.length <= 1.0:
            return v.normalized()


def grow_crown(species, variant, lod, rng, crng, g, H):
    """Closed, lobed broadleaf crown (see CROWN). rng drives the skeleton (identical at LOD0 / LOD1), crng the cards."""
    P = CROWN[species]
    leaf = f"leaves_{species}"
    k = H / HREF[species]
    zb, zt = P["bole"] * H, H * 0.985
    hc = zt - zb
    ph = [rng.uniform(0, 2 * math.pi) for _ in range(4)]
    seg = 8 if lod == 0 else 5
    # stem
    zm = zb + P["mono"] * hc * 0.97
    lean = Vector((rng.uniform(-0.04, 0.04), rng.uniform(-0.04, 0.04), 1))
    trunk = bend_path(Vector((0, 0, -0.3)), lean, zm + 0.3, 10, rng, 0.035)
    r0 = P["r0"] * k
    trad = [r0 * (1 - i / 10) ** 0.85 + 0.02 + 0.22 * r0 * math.exp(-i / 0.8) for i in range(11)]
    g.tube(P["bark"], trunk, trad, seg)

    def axis(z):
        t = min(max((z + 0.3) / (zm + 0.3), 0.0), 1.0) * 10
        i = min(int(t), 9)
        p = trunk[i].lerp(trunk[i + 1], t - i)
        return Vector((p.x, p.y, z)), trad[i] + (trad[i + 1] - trad[i]) * (t - i)

    def envelope(p):
        """(u, radial distance, envelope radius in metres) of point p."""
        u = (p.z - zb) / hc
        a, _ = axis(min(p.z, zm))
        d = Vector((p.x - a.x, p.y - a.y, 0))
        return u, d.length, crown_radius(P, u, math.atan2(d.y, d.x), ph) * H

    def clip(p, share=0.92):
        u, d, R = envelope(p)
        if d > share * R and d > 1e-3:
            a, _ = axis(min(p.z, zm))
            f = share * R / d
            p = Vector((a.x + (p.x - a.x) * f, a.y + (p.y - a.y) * f, p.z))
        p.z = min(max(p.z, zb - 0.03 * hc), zt - 0.02 * hc)
        return p

    lobes = []          # (centre, outward direction)
    limbs = []          # sampled limb points (for the fill twigs)

    def lobe(c):
        a, _ = axis(min(c.z, zm))
        o = Vector((c.x - a.x, c.y - a.y, 0))
        o = o.normalized() if o.length > 0.05 * H else Vector((0, 0, 0))
        u = (c.z - zb) / hc
        o = (o + Vector((0, 0, 0.25 + 1.3 * max(0.0, u - 0.7) - 0.5 * max(0.0, 0.2 - u)))).normalized()
        lobes.append((c, o))

    n_sc = P["n_sc"]
    a0 = rng.uniform(0, 2 * math.pi)
    u_hi = 0.80 * P["mono"]
    for i in range(n_sc + (0 if P["mono"] > 0.9 else 3)):
        leader = i >= n_sc                       # the stem of a sympodial crown ends in 3 steep leaders
        ua = u_hi * ((i + rng.uniform(0.15, 0.85)) / n_sc) if not leader else P["mono"] * 0.93
        phi = a0 + i * 2.39996 + rng.uniform(-0.35, 0.35)
        za = zb + ua * hc
        pa, ra = axis(za)
        ut = min(0.95, ua + rng.uniform(*P["rise"])) if not leader else rng.uniform(0.86, 0.97)
        rt = crown_radius(P, ut, phi, ph) * H * (rng.uniform(0.74, 0.90) if not leader else rng.uniform(0.25, 0.6))
        tip = Vector((pa.x + math.cos(phi) * rt, pa.y + math.sin(phi) * rt, zb + ut * hc))
        out = Vector((math.cos(phi), math.sin(phi), 0))
        arch = P["arch"] if not leader else 0.9
        ctrl = pa + out * rt * (0.62 - 0.38 * arch) + Vector((0, 0, (tip.z - pa.z) * (0.15 + 0.75 * arch)))
        pts = []
        for j in range(6):
            t = j / 5
            p = pa * (1 - t) ** 2 + ctrl * 2 * t * (1 - t) + tip * t * t
            if 0 < j < 5:
                p += Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-0.6, 0.6))) * 0.012 * H
            pts.append(p)
        rb = min(ra * rng.uniform(0.42, 0.62), 0.14 * k * (1.5 if leader else 1.0) + 0.02)
        sel = range(6) if lod == 0 else (0, 2, 5)            # LOD1: two segments per limb (Low tier budget)
        g.tube(P["bark"] if species != "birch" or rb > 0.07 else "bark_twig", [pts[j] for j in sel],
               [rb * (1 - j / 5) ** 0.9 + 0.014 for j in sel], max(3, seg // 2 + 1))
        limbs += pts[2:]
        lobe(pts[5])
        L = (tip - pa).length
        side = 1 if rng.random() < 0.5 else -1
        for s in range(rng.randint(3, 4)):
            t = 0.30 + 0.62 * (s + rng.uniform(0.2, 0.8)) / 4
            j = min(int(t * 5), 4)
            q0 = pts[j].lerp(pts[j + 1], t * 5 - j)
            tan = (pts[j + 1] - pts[j]).normalized()
            az = math.atan2(tan.y, tan.x) + side * rng.uniform(0.6, 1.25)
            d2 = Vector((math.cos(az), math.sin(az), tan.z * 0.5 + rng.uniform(-0.15, 0.40)))
            sub = bend_path(q0, d2, L * rng.uniform(0.34, 0.52) * (1.0 - 0.35 * t), 3, rng, 0.14,
                            gravity=0.05 if species == "birch" else -0.02)
            sub[-1] = clip(sub[-1])
            if lod == 0:
                g.tube("bark_twig", sub, [0.045 * k * (1 - j2 / 4) + 0.008 for j2 in range(4)], 3)
            limbs += sub[1:]
            lobe(sub[-1])
            side = -side
    if P["mono"] > 0.9:                          # monopodial: the leader carries the top of the crown
        top, _ = axis(zm)
        lobe(top + Vector((0, 0, 0.01 * H)))
        lobe(axis(zb + 0.86 * hc)[0])
    # fill: envelope points no lobe covers get a lobe on a thin twig from the nearest limb
    gap = 0.135 * H
    for iu in range(8):
        u = 0.06 + 0.88 * (iu + 0.5) / 8
        nphi = max(4, int(round(2 * math.pi * crown_radius(P, u, 0.0, ph) * H / (0.15 * H))))
        for ip in range(nphi):
            phi = 2 * math.pi * (ip + rng.uniform(0.2, 0.8)) / nphi
            a, _ = axis(min(zb + u * hc, zm))
            R = crown_radius(P, u, phi, ph) * H * 0.74
            c = Vector((a.x + math.cos(phi) * R, a.y + math.sin(phi) * R, zb + u * hc + rng.uniform(-0.02, 0.02) * H))
            if min((c - lc).length for lc, _ in lobes) < gap:
                continue
            if lod == 0 and limbs:
                near = min(limbs, key=lambda q: (q - c).length)
                mid = near.lerp(c, 0.5) + Vector((0, 0, 0.02 * H))
                g.tube("bark_twig", [near, mid, c], [0.03 * k, 0.018 * k, 0.008], 3)
            lobe(c)
    # foliage: branchlet cards on the outer side of every lobe
    cc = Vector((0, 0, zb + 0.5 * hc))
    up_z = Vector((0, 0, 1))
    per = P["cards"] / len(lobes)
    keep = 1.0 if lod == 0 else 0.31            # LOD1 count only: reuse_leaf_lod takes the LOD0 cards themselves
    for lc, lo in lobes:
        rl = P["lobe"] * H * crng.uniform(0.85, 1.2)
        n = int(per) + (1 if crng.random() < per - int(per) else 0)
        for _ in range(n):
            dvec = (lo * 0.85 + _unit(crng)).normalized()
            pos = lc + Vector((dvec.x, dvec.y, dvec.z * 0.8)) * rl * crng.uniform(0.30, 1.0)
            if crng.random() < 0.14:            # inner card: between the lobe and the stem (no sky through the middle)
                a_in, _ = axis(min(lc.z, zm))
                pos = lc.lerp(a_in, crng.uniform(0.25, 0.6)) + _unit(crng) * rl * 0.5
            hang = crng.random() < P["hang"]
            size = P["size"] * k * crng.uniform(0.80, 1.20)
            if hang:
                pos.z -= 0.35 * size
                nrm = Vector((crng.uniform(-1, 1), crng.uniform(-1, 1), crng.uniform(-0.15, 0.15)))
                up = Vector((dvec.x * 0.25, dvec.y * 0.25, -1.0))       # twig base up, the strands hang
            else:
                nrm = dvec * 0.55 + _unit(crng) * 0.85 + up_z * 0.2
                up = dvec + _unit(crng) * 0.35
            pos = clip(pos, 1.04)
            cell, mirror = crng.randrange(4), crng.random() < 0.5
            if P["hang"]:                       # birch atlas: cells 0-1 upright sprays, 2-3 hanging strands
                cell = cell % 2 + (2 if hang else 0)
            if crng.random() > keep:
                continue
            nrm = nrm.normalized()
            r = up.cross(nrm)
            if r.length < 1e-3:
                r = Vector((1, 0, 0)).cross(nrm)
            r.normalize()
            uax = nrm.cross(r).normalized()
            sn = (pos - cc)
            sn = sn.normalized() if sn.length > 1e-3 else up_z
            sn = (sn * 0.55 + dvec * 0.45 + up_z * 0.28).normalized()
            h = size / 2
            g.quad(leaf, pos - r * h - uax * h, pos + r * h - uax * h, pos + r * h + uax * h, pos - r * h + uax * h,
                   spray_uv(cell, mirror), sn)
    return g


def reuse_leaf_lod(g0, g1, seed):
    """Keep LOD1 leaf centres on the LOD0 branch groups, without new submeshes."""
    for name, (vertices, faces, uv, normals) in g0.parts.items():
        if not name.startswith("leaves_"):
            continue
        out_v, out_f, out_uv, out_n = [], [], [], []
        old_faces = len(g1.parts.get(name, ([], [], [], []))[1])
        for index in leaf_lod_indices(len(faces), seed, maximum=old_faces):
            face = faces[index]
            centre = sum((vertices[i] for i in face), Vector()) / len(face)
            base = len(out_v)
            out_v += [centre + (vertices[i] - centre) * 1.40 for i in face]
            out_uv += [uv[i] for i in face]
            out_n += [normals[i] for i in face]
            out_f.append(tuple(range(base, base + len(face))))
        g1.parts[name] = (out_v, out_f, out_uv, out_n)
    return g1


def to_object(name, g):
    me = bpy.data.meshes.new(name)
    verts, faces, uvs, nrms, mats = [], [], [], [], []
    mat_names = sorted(g.parts)
    for mi, m in enumerate(mat_names):
        V, F, UV, N = g.parts[m]
        off = len(verts)
        verts += [tuple(v) for v in V]
        faces += [tuple(i + off for i in f) for f in F]
        uvs += UV
        nrms += [tuple(n) for n in N]
        mats += [mi] * len(F)
    me.from_pydata(verts, [], faces)
    uvl = me.uv_layers.new(name="UVMap")
    for poly in me.polygons:
        for li in poly.loop_indices:
            uvl.data[li].uv = uvs[me.loops[li].vertex_index]
    me.polygons.foreach_set("material_index", mats)
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    try:
        me.normals_split_custom_set_from_vertices(nrms)
    except Exception:
        pass
    for m in mat_names:
        me.materials.append(material(m))
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


_mats = {}


def material(name):
    if name in _mats:
        return _mats[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    tex = nt.nodes.new("ShaderNodeTexImage")
    file = name
    if name == "bark_pine_lower" and not (VEG / f"{file}.png").exists():
        file = "bark_alder"  # public fallback for old caches
    tex.image = bpy.data.images.load(str(VEG / f"{file}.png"))
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.9
    if name.startswith("leaves"):
        nt.links.new(tex.outputs["Alpha"], bsdf.inputs["Alpha"])
        m.blend_method = "CLIP" if hasattr(m, "blend_method") else None
        try:
            m.alpha_threshold = 0.5
        except AttributeError:
            pass
        m.use_backface_culling = False
        try:
            bsdf.inputs["Subsurface Weight"].default_value = 0.0
        except KeyError:
            pass
    _mats[name] = m
    return m


# ------------------------------------------------------------------------------------------- bakes (v3.4)
# Impostors and forest HLOD textures are baked as three passes (Cycles, orthographic), so the engine lights them
# with the same sun + sky SH as the near trees instead of a lighting baked into the colour (review r3 W1/W2:
# black spots and a beige "camouflage" at low sun; ADR 0023):
#   alb  emission of the materials' base colour (Standard view = the sRGB albedo of the leaf / bark textures, so
#        the far colour equals the near colour under the same light and tone curve, ADR 0016), alpha = coverage
#   nrm  camera-space shading normal (crown-spherical normals of the cards, bark tubes) * 0.5 + 0.5, Raw view
#   occ  white diffuse under a uniform white sky, direct only (Raw): sky visibility of each texel - dark inside the
#        crown and inside the stand, 1 on the sunny outer leaves
# tools/blender/world/pack_vegetation.py (uv, numpy + scipy) then dilates the colour under the alpha, removes isolated
# specks from the silhouette and packs <name>.png (RGB albedo + A coverage) and <name>_n.png (RG normal, B occlusion).
IMP_NF = 6                       # impostor views around the tree (60 degrees apart), blended in the shader
# impostor-rebake-s24 (ADR 0023 addendum): 256 x 384 per view gave a 1536 x 384 strip that the importer (npotScale
# ToNearest) stretched to 2048 x 512 - a bilinear up-scale of an already low bake (soft impostors beyond the 90 m card
# range of crown-lod-s24). Now every view is baked at 683 x 1024 (2.67x linear) and the strip is resampled to the
# power of two 4096 x 1024 (6 x 682.67 columns, the shader indexes views as (k + u) / 6): no importer resample, and
# the 2048 x 512 GPU copy (PC max size, unchanged memory) is a 2x supersampled down-scale instead of an up-scale.
IMP_ASPECT = 2.0 / 3.0           # view width / height (quad width = S * IMP_ASPECT; impostor_aspect in trees_meta)
IMP_RES = (683, 1024)            # one view, baked
IMP_ATLAS_W = 4096               # packed strip width (power of two) at IMP_RES[1] rows
IMP_REF_H = 384                  # view height the texel-sized clean-up radii (min_island) were tuned at
RAW = REPO / "artifacts" / "vegetation-r2" / "raw-bakes"  # raw passes, never tracked
_passmats = {}


def _engine(sc):
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    try:                                  # GPU when present (same images, only faster)
        prefs = bpy.context.preferences.addons["cycles"].preferences
        for kind in ("OPTIX", "CUDA", "HIP"):
            try:
                prefs.compute_device_type = kind
            except TypeError:
                continue
            prefs.get_devices()
            if any(d.type == kind for d in prefs.devices):
                for d in prefs.devices:
                    d.use = d.type == kind
                sc.cycles.device = "GPU"
                break
    except Exception:
        pass
    sc.cycles.use_denoising = False
    sc.cycles.seed = 7
    sc.cycles.max_bounces = 0            # occ: direct sky visibility only
    sc.cycles.diffuse_bounces = 0
    sc.cycles.transparent_max_bounces = 128
    sc.cycles.use_adaptive_sampling = False
    sc.cycles.pixel_filter_type = "BLACKMAN_HARRIS"
    sc.cycles.filter_width = 1.2


def bake_setup(transparent=True, res=IMP_RES, samples=24):
    sc = bpy.context.scene
    _engine(sc)
    sc.cycles.samples = samples
    sc.render.film_transparent = transparent
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.render.resolution_percentage = 100
    sc.render.image_settings.file_format = "PNG"
    sc.render.image_settings.color_mode = "RGBA"
    sc.render.image_settings.color_depth = "16"
    sc.view_settings.look = "None"
    sc.view_settings.exposure = 0.0
    if sc.world is None:
        sc.world = bpy.data.worlds.new("w")
    sc.world.use_nodes = True
    bg = sc.world.node_tree.nodes["Background"]
    bg.inputs["Color"].default_value = (1.0, 1.0, 1.0, 1.0)
    bg.inputs["Strength"].default_value = 1.0
    cam = bpy.data.objects.get("imp_cam") or bpy.data.objects.new("imp_cam", bpy.data.cameras.new("imp_cam"))
    if cam.name not in sc.collection.objects:
        sc.collection.objects.link(cam)
    cam.data.type = "ORTHO"
    cam.data.clip_start, cam.data.clip_end = 0.1, 500.0
    sc.camera = cam
    return sc, cam


def _pass_material(m, kind):
    """Copy of material m that renders pass `kind` (alb / nrm / occ) with the same coverage (alpha)."""
    key = (m.name, kind)
    if key in _passmats:
        return _passmats[key]
    d = m.copy()
    d.name = f"{m.name}__{kind}"
    nt = d.node_tree
    bsdf = next((n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"), None)
    out = next(n for n in nt.nodes if n.type == "OUTPUT_MATERIAL")
    col_src = alpha_src = None
    col_val = (0.5, 0.5, 0.5, 1.0)
    if bsdf is not None:
        lk = [l for l in nt.links if l.to_socket == bsdf.inputs["Base Color"]]
        col_src = lk[0].from_socket if lk else None
        col_val = tuple(bsdf.inputs["Base Color"].default_value)
        la = [l for l in nt.links if l.to_socket == bsdf.inputs["Alpha"]]
        alpha_src = la[0].from_socket if la else None
    for l in [l for l in nt.links if l.to_node == out]:
        nt.links.remove(l)
    if kind == "alb":
        sh = nt.nodes.new("ShaderNodeEmission")
        if col_src is not None:
            nt.links.new(col_src, sh.inputs["Color"])
        else:
            sh.inputs["Color"].default_value = col_val
    elif kind == "nrm":
        geo = nt.nodes.new("ShaderNodeNewGeometry")
        vt = nt.nodes.new("ShaderNodeVectorTransform")
        vt.vector_type, vt.convert_from, vt.convert_to = "NORMAL", "WORLD", "CAMERA"
        ma = nt.nodes.new("ShaderNodeVectorMath")
        ma.operation = "MULTIPLY_ADD"
        ma.inputs[1].default_value = (0.5, 0.5, -0.5)      # Blender camera space looks down -Z: z toward camera
        ma.inputs[2].default_value = (0.5, 0.5, 0.5)
        nt.links.new(geo.outputs["Normal"], vt.inputs["Vector"])
        nt.links.new(vt.outputs["Vector"], ma.inputs[0])
        sh = nt.nodes.new("ShaderNodeEmission")
        nt.links.new(ma.outputs["Vector"], sh.inputs["Color"])
    else:
        sh = nt.nodes.new("ShaderNodeBsdfDiffuse")
        sh.inputs["Color"].default_value = (1.0, 1.0, 1.0, 1.0)
    if alpha_src is not None:
        tr = nt.nodes.new("ShaderNodeBsdfTransparent")
        mix = nt.nodes.new("ShaderNodeMixShader")
        # hard coverage at the 0.5 cut-off the engine uses (soft alpha would leave grey veils in the occlusion pass)
        mt = nt.nodes.new("ShaderNodeMath")
        mt.operation = "GREATER_THAN"
        mt.inputs[1].default_value = 0.5
        nt.links.new(alpha_src, mt.inputs[0])
        nt.links.new(mt.outputs[0], mix.inputs["Fac"])
        nt.links.new(tr.outputs[0], mix.inputs[1])
        nt.links.new(sh.outputs[0], mix.inputs[2])
        sh = mix
    nt.links.new(sh.outputs[0], out.inputs["Surface"])
    _passmats[key] = d
    return d


def _set_pass(objs, kind):
    """Object-level material override (the mesh data stays shared with the exported trees)."""
    for o in objs:
        for slot in o.material_slots:
            key = f"mat_{slot.slot_index}"
            if key not in o:
                o[key] = o.data.materials[slot.slot_index].name
            slot.link = "OBJECT"
            slot.material = _pass_material(bpy.data.materials[o[key]], kind)


def _clear_pass(objs):
    for o in objs:
        for slot in o.material_slots:
            slot.material = None
            slot.link = "DATA"


def render_passes(objs, path_stem):
    """Renders alb / nrm / occ of the visible objects to RAW/<stem>_<pass>.png."""
    sc = bpy.context.scene
    RAW.mkdir(parents=True, exist_ok=True)
    for kind in ("alb", "nrm", "occ"):
        _set_pass(objs, kind)
        sc.view_settings.view_transform = "Standard" if kind == "alb" else "Raw"
        sc.render.filepath = str(RAW / f"{path_stem}_{kind}.png")
        bpy.ops.render.render(write_still=True)


def bake_impostor(ob, name, H, res=IMP_RES):
    """IMP_NF orthographic views of LOD0 around the tree (frame k: camera at azimuth 2 pi k / IMP_NF from -Y,
    counter-clockwise seen from above), each covering the whole crown. Returns frame height S (model metres)."""
    sc, cam = bake_setup(True, res, 24)
    for o in sc.objects:
        o.hide_render = o is not ob and o.type == "MESH"
    ob.hide_render = False
    half_w = max(math.hypot(v[0], v[1]) for v in ob.bound_box)
    S = max(H * 1.05, 2.0 * half_w * 1.04 / IMP_ASPECT)
    cam.data.ortho_scale = S
    for k in range(IMP_NF):
        a = 2 * math.pi * k / IMP_NF
        cam.location = (60 * math.sin(a), -60 * math.cos(a), S / 2 - 0.3)
        cam.rotation_euler = (math.pi / 2, 0, a)
        render_passes([ob], f"impostor_{name}_{k}")
    _clear_pass([ob])
    ob.hide_render = True
    return S


def impostor_object(name, H, png, S):
    """One quad (the engine turns it to the camera and picks / blends the views, Kamion/Vegetation _IMPOSTOR)."""
    m = bpy.data.materials.new(f"impostor_{name}")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(str(png))
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(tex.outputs["Alpha"], bsdf.inputs["Alpha"])
    w = S * IMP_ASPECT / 2       # quad matches one bake view (S = ortho scale, its height)
    verts, faces, uvs = [], [], []
    for k in range(1):
        base = len(verts)
        for x, z, uv in ((-w, 0, (0, 0)), (w, 0, (1, 0)), (w, S, (1, 1)), (-w, S, (0, 1))):
            verts.append((x, 0.0, z - 0.3))
            uvs.append(uv)
        faces.append((base, base + 1, base + 2, base + 3))
    me = bpy.data.meshes.new(name + ".lod2")
    me.from_pydata(verts, [], faces)
    uvl = me.uv_layers.new(name="UVMap")
    for poly in me.polygons:
        for li in poly.loop_indices:
            uvl.data[li].uv = uvs[me.loops[li].vertex_index]
    me.materials.append(m)
    ob = bpy.data.objects.new(name + ".lod2", me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


# ------------------------------------------------------------------------------------------- forest HLOD bakes
# Forest HLOD (v3.1, streetscape/forest_hlod.py): beyond the switch distance a forest cell is drawn as a canopy
# surface + alpha-tested "edge walls" instead of hundreds of tree instances. Both textures are baked here from
# the same LOD0 trees, so the silhouette (tall bare pine boles, flat clumped pine crowns, white birch stems with
# their own crowns) is the one of the near trees. Species mixes = vegetation.MIX for the BDOT10k forest
# categories (iglasty / mieszany / liściasty).
# ADR 0187: spruce in the conifer / mixed stands (same weights as streetscape/vegetation.py MIX).
FOREST_MIX = {"conifer": {"pine": 0.64, "birch": 0.10, "alder": 0.02, "maple": 0.02, "linden": 0.02, "spruce": 0.20},
              "mixed": {"pine": 0.36, "birch": 0.24, "alder": 0.10, "maple": 0.08, "linden": 0.08, "spruce": 0.14},
              "broadleaf": {"birch": 0.36, "alder": 0.26, "maple": 0.22, "linden": 0.16}}    # ADR 0170: no pine
TREE_H = {"pine": (14, 24), "birch": (9, 19), "alder": (9, 17), "maple": (8, 16), "linden": (9, 18), "shrub": (1.5, 4.0),
          "spruce": (14, 25)}
EDGE_W, EDGE_H, EDGE_DEPTH = 48.0, 24.0, 16.0   # edge texture covers 48 m x 24 m of stand (tileable along u)
# ADR 0187 layout of forest_edge_<mix>.png (1024 x 512, unchanged size): rows v 0 .. EDGE_V_MAIN = the wall picture
# (48 x 24 m), rows EDGE_V_MAIN .. 1 = the mantle strip (48 x MANTLE_H m of shrubs and young trees, no boles behind
# it), stored upside down (v = 1 is its ground line) so that both pictures meet with their empty sky sides and
# the mips never bleed opaque rows into the sky above the stand. streetscape/forest_hlod.py draws the strip on a
# low skirt wall in front of the stand edge.
EDGE_V_MAIN = 0.75
MANTLE_H = 8.0
# Mantle of the baked stand (same bands as streetscape/vegetation.py MANTLE): (y range in front of / inside the
# stand edge at y = 0, plants per metre of edge, {species: (weight, h lo, h hi)}).
MANTLE_BANDS = {
    "conifer": [((-4.0, 0.0), 0.60, {"shrub": (0.55, 1.2, 3.0), "birchyoung": (0.20, 1.5, 3.5), "pineyoung": (0.25, 1.0, 3.0)}),
                ((0.0, 5.0), 0.64, {"birchyoung": (0.30, 3.0, 7.0), "pineyoung": (0.28, 2.5, 6.0), "spruce": (0.24, 3.0, 9.0),
                                    "shrub": (0.18, 2.0, 3.8)}),
                ((5.0, 11.0), 0.28, {"spruce": (0.45, 8.0, 15.0), "birch": (0.35, 8.0, 13.0), "pine": (0.20, 9.0, 14.0)})],
    "broadleaf": [((-4.0, 0.0), 0.60, {"shrub": (0.70, 1.2, 3.2), "birchyoung": (0.30, 1.5, 3.5)}),
                  ((0.0, 5.0), 0.64, {"birchyoung": (0.42, 3.0, 7.0), "shrub": (0.28, 2.0, 3.8), "alder": (0.15, 4.5, 8.0),
                                      "maple": (0.15, 4.0, 7.5)}),
                  ((5.0, 11.0), 0.28, {"birch": (0.5, 7.0, 12.0), "alder": (0.25, 7.0, 11.0), "maple": (0.25, 6.0, 10.0)})],
}
MANTLE_BANDS["mixed"] = MANTLE_BANDS["conifer"]


def _variant(rng, s, open_form=False):
    v = rng.randrange(3)
    if s == "spruce":
        return 2 if open_form else v % 2
    return v % NVAR.get(s, 3)


def _dome(x, w, seed):
    """Height factor of the canopy along the edge: +-9 % over 12-16 m (review s20 0170 P1-1: the top of the baked
    wall was a level comb; real stand tops are domes of unequal height). Periodic in w."""
    a, b = (seed % 7) * 0.9, (seed % 5) * 1.3
    return 1.0 + 0.055 * math.sin(2 * math.pi * 3 * x / w + a) + 0.04 * math.sin(2 * math.pi * 4 * x / w + b)


def _mantle(mix, seed, w, bands=(0, 1, 2)):
    rng = random.Random(seed + 31)
    out = []
    for bi in bands:
        (y0, y1), per_m, table = MANTLE_BANDS[mix][bi]
        names = list(table)
        for _ in range(int(w * per_m * (y1 - y0) / 2.6)):
            s = rng.choices(names, [table[n][0] for n in names])[0]
            out.append((s, _variant(rng, s, True), rng.uniform(0, w), rng.uniform(y0, y1),
                        rng.uniform(*table[s][1:]), rng.uniform(0, 2 * math.pi)))
    return out

CANOPY_W = 48.0                                  # canopy texture tile, 48 x 48 m (tileable both ways)


def _stand(mix, seed, w, depth, edge_row, under=True):
    """Tree list (species, variant, x, y, h, yaw) for a w x depth stand; jittered 4.5 m grid like
    vegetation._scatter, an edge row of shrubs / young birch, alder and pine in front when edge_row, and the
    understorey of streetscape/vegetation.py UNDERSTOREY (young pine / birch, hazel), so the boles do not stand in
    an empty hall (review r3 X4 "trunks like a fence")."""
    rng = random.Random(seed)
    sp, wt = zip(*FOREST_MIX[mix].items())
    out = []
    for gx in range(int(w / 4.5)):
        for gy in range(int(depth / 4.5)):
            x = (gx + 0.5) * w / int(w / 4.5) + rng.uniform(-2.0, 2.0)
            y = (gy + 0.5) * 4.5 + rng.uniform(-2.0, 2.0)
            s = rng.choices(sp, wt)[0]
            # the tallest domes stay inside the picture (EDGE_H): a clipped crown is a level cut in the silhouette
            out.append((s, _variant(rng, s), x % w, y, min(rng.uniform(*TREE_H[s]) * _dome(x % w, w, seed), EDGE_H - 1.3),
                        rng.uniform(0, 2 * math.pi)))
    if under:
        names = [n for n in UNDER_SPECIES if mix != "broadleaf" or n in ("shrub", "birchyoung")]
        for _ in range(int(w * depth / UNDER_M2)):
            s = rng.choices(names, [UNDER_SPECIES[n][2] for n in names])[0]
            lo, hi = UNDER_SPECIES[s][:2]
            out.append((s, _variant(rng, s, True), rng.uniform(0, w), rng.uniform(0, depth), rng.uniform(lo, hi),
                        rng.uniform(0, 2 * math.pi)))
    if edge_row:
        out += _mantle(mix, seed, w)
    return out


# understorey of a Podlasie pine stand (WORKING_VALUE, same table as streetscape/vegetation.py UNDERSTOREY):
# species -> (h min, h max, weight); one plant per UNDER_M2 square metres
UNDER_SPECIES = {"shrub": (1.2, 3.5, 0.38), "spruce": (1.5, 8.0, 0.30), "birchyoung": (2.5, 7.0, 0.16),
                 "pineyoung": (1.5, 5.0, 0.16)}
UNDER_M2 = 30.0


def _place_stand(trees, src, href, offsets):
    objs = []
    for s, v, x, y, h, yaw in trees:
        o0 = src[f"tree_{s}_{v}"]
        k = h / href[f"tree_{s}_{v}"]
        for dx, dy in offsets:
            o = bpy.data.objects.new(f"st_{s}", o0.data)
            o.location = (x + dx, y + dy, 0.0)
            o.rotation_euler = (0, 0, yaw)
            o.scale = (k, k, k)
            bpy.context.scene.collection.objects.link(o)
            objs.append(o)
    return objs


def _flat(name, verts, col):
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], [(0, 1, 2, 3)])
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*col, 1.0)
    b.inputs["Roughness"].default_value = 1.0
    me.materials.append(m)
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


# ------------------------------------------------------------------------------------------- packing (numpy)
def _load(path):
    img = bpy.data.images.load(str(path))
    img.colorspace_settings.name = "Non-Color"
    w, h = img.size
    a = np.empty(w * h * 4, np.float32)
    img.pixels.foreach_get(a)
    bpy.data.images.remove(img)
    return a.reshape(h, w, 4)


def _save(arr, path):
    h, w = arr.shape[:2]
    img = bpy.data.images.new(Path(path).stem, w, h, alpha=True)
    img.colorspace_settings.name = "Non-Color"
    img.pixels.foreach_set(np.clip(arr, 0, 1).astype(np.float32).ravel())
    img.filepath_raw = str(path)
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)


def _shift(a, dy, dx):
    return np.roll(np.roll(a, dy, 0), dx, 1)


N8 = [(-1, -1), (-1, 0), (-1, 1), (0, -1), (0, 1), (1, -1), (1, 0), (1, 1)]


def _dilate_colour(img, mask, iters=48):
    """Colour under the alpha = mean of the covered neighbours, grown outward (no dark / white fringe when
    coverage-preserving mips or alpha-to-coverage turn a half-covered texel on far away; review r3 W1)."""
    img = img.copy()
    m = mask.astype(np.float32)
    for _ in range(iters):
        if m.min() > 0:
            break
        acc = np.zeros_like(img)
        cnt = np.zeros_like(m)
        for dy, dx in N8:
            acc += _shift(img * m[..., None], dy, dx)
            cnt += _shift(m, dy, dx)
        new = (cnt > 0) & (m == 0)
        img[new] = acc[new] / cnt[new][:, None]
        m[new] = 1.0
    if m.min() == 0 and m.max() > 0:
        img[m == 0] = img[m > 0].mean(0)
    return img


def _open(mask, r=1):
    """Morphological opening (3x3, r times): drops 1-2 texel specks and hair-thin twigs that shimmer far away."""
    e = mask.copy()
    for _ in range(r):
        e = e & np.all([_shift(e, dy, dx) for dy, dx in N8], axis=0)
    d = e.copy()
    for _ in range(r):
        d = d | np.any([_shift(d, dy, dx) for dy, dx in N8], axis=0)
    return mask & d


def _components_min(mask, min_px):
    """Removes 8-connected alpha islands smaller than min_px (floating crown specks above the stand silhouette,
    the "lollipops" of review r4 W-H8). Label propagation by repeated min over neighbours."""
    h, w = mask.shape
    big = np.int64(h * w)
    lab = np.where(mask, np.arange(h * w, dtype=np.int64).reshape(h, w), big)
    for _ in range(4 * max(h, w)):
        nb = lab.copy()
        for dy, dx in N8:
            nb = np.minimum(nb, _shift(lab, dy, dx))
        nb = np.where(mask, nb, big)
        # impostor-rebake-s24: pointer jumping (a label is a texel index of the same component, so its own label is at
        # least as small): the 1024-row bake converged in ~path length sweeps (minutes per pine) - now in ~log of it.
        # Same fixed point (component minimum index), so the result is unchanged.
        flat = np.append(nb.ravel(), big)
        for _ in range(8):
            nb = np.where(mask, flat[np.minimum(nb, big)], big)
            flat = np.append(nb.ravel(), big)
        if np.array_equal(nb, lab):
            break
        lab = nb
    cnt = np.bincount(lab[mask], minlength=h * w + 1)
    return mask & (cnt[np.minimum(lab, big)] >= min_px)


def _srgb_to_lin(c):
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def _lin_to_srgb(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)


def pack(stems, out_png, out_n, min_island=0, open_r=1, canopy=False, width=0):
    """Packs raw passes (stems laid out left to right) into out_png: RGB albedo (sRGB) + A coverage and
    out_n: R, G normal x, y (camera / view space, 0.5 bias), B sky visibility, A 1 (linear).
    canopy: opaque, albedo x visibility^0.7 in one RGB texture (the canopy stays an opaque URP Lit surface).
    width: resample the strip to this many columns (impostor atlas: a power of two, impostor-rebake-s24)."""
    cols, nrms, alphas = [], [], []
    for stem in stems:
        rgb, n, al = _pack_stem(stem, min_island, open_r)
        cols.append(rgb)
        nrms.append(n)
        alphas.append(al)
    rgb, n, al = np.concatenate(cols, 1), np.concatenate(nrms, 1), np.concatenate(alphas, 1)
    if width and rgb.shape[1] != width:
        rgb, n, al = (_resize_cols(x, width) for x in (rgb, n, al))
    _pack_write(rgb, n, al, out_png, out_n, canopy)


def _resize_cols(a, cols):
    """_resize_rows along the columns (the 6 x 683 impostor strip -> 4096: 0.05 % narrower, no visible change)."""
    return np.swapaxes(_resize_rows(np.swapaxes(a, 0, 1), cols), 0, 1)


def _resize_rows(a, rows):
    """Area-ish resample of the image rows (linear between the two nearest source rows)."""
    h = a.shape[0]
    y = (np.arange(rows) + 0.5) * h / rows - 0.5
    y0 = np.clip(np.floor(y).astype(int), 0, h - 1)
    y1 = np.clip(y0 + 1, 0, h - 1)
    t = (y - y0).reshape((-1,) + (1,) * (a.ndim - 1))
    return a[y0] * (1 - t) + a[y1] * t


def pack_edge(mix, out_png, out_n):
    """ADR 0187 edge texture: wall picture in the rows below EDGE_V_MAIN, mantle strip above it, upside down."""
    rgb, n, al = _pack_stem(f"forest_edge_{mix}", 600, 1)
    h = rgb.shape[0]
    rows = int(round(h * EDGE_V_MAIN))
    rgb, n, al = _resize_rows(rgb, rows), _resize_rows(n, rows), _resize_rows(al, rows)
    mr, mn, ma = _pack_stem(f"forest_mantle_{mix}", 120, 1)
    mr, mn, ma = (_resize_rows(x, h - rows)[::-1] for x in (mr, mn, ma))
    mn = mn.copy()
    mn[..., 1] = 1.0 - mn[..., 1]              # the picture is flipped: so is the up component of its normals
    _pack_write(np.concatenate([rgb, mr], 0), np.concatenate([n, mn], 0), np.concatenate([al, ma], 0), out_png, out_n, False)


def _pack_stem(stem, min_island, open_r):
    if True:
        alb = _load(RAW / f"{stem}_alb.png")
        nrm = _load(RAW / f"{stem}_nrm.png")
        occ = _load(RAW / f"{stem}_occ.png")
        a = alb[..., 3]
        cov = a > 0.5
        if open_r:
            cov = _open(cov, open_r)
        if min_island:
            cov = _components_min(cov, min_island)
        # the 50 % coverage edge texels mix leaf and background in the pixel filter -> rebuild them (and every
        # transparent texel) from the fully covered interior
        inner = cov & (a > 0.9)
        seed = inner if inner.any() else cov
        rgb = _dilate_colour(alb[..., :3], seed)
        n = _dilate_colour(np.concatenate([nrm[..., :2], occ[..., :1]], -1), seed)
        # outside the kept coverage the alpha is 0 except a one-texel anti-aliasing ring: the soft alpha of removed
        # twigs / specks (0.1-0.45) was raised over the cut-off by the coverage-preserving mips far away and drew
        # dotted arcs along the HLOD wall tops (artifacts/vqa/abl: gone with the edge walls skipped)
        ring = np.any([_shift(cov, dy, dx) for dy, dx in N8], axis=0) & ~cov
        return rgb, n, np.where(cov, np.maximum(a, 0.5), np.where(ring, np.minimum(a, 0.45), 0.0))


def _pack_write(rgb, n, al, out_png, out_n, canopy):
    if canopy:
        lin = _srgb_to_lin(rgb) * np.clip(n[..., 2:3], 0.05, 1) ** 0.7
        _save(np.concatenate([_lin_to_srgb(lin), np.ones_like(al)[..., None]], -1), out_png)
        return
    _save(np.concatenate([rgb, al[..., None]], -1), out_png)
    # normal / visibility at half resolution (smooth crown normals; texture budget, ADR 0023): 2x2 box filter
    h2, w2 = n.shape[0] // 2, n.shape[1] // 2
    n = n[:h2 * 2, :w2 * 2].reshape(h2, 2, w2, 2, 3).mean((1, 3))
    _save(np.concatenate([n, np.ones((h2, w2, 1), np.float32)], -1), out_n)


def bake_forest(mix, src, href, seed):
    """Edge wall (side view, 1024 x 512, tileable in u) and canopy (top view, 512 x 512, tileable): alb / nrm / occ
    passes packed into forest_edge_<mix>.png + forest_edge_<mix>_n.png and forest_canopy_<mix>.png."""
    sc = bpy.context.scene
    for o in sc.objects:
        if o.type == "MESH":
            o.hide_render = True
    info = {}
    # edge: the outermost 16 m of a stand seen from outside, the stand interior behind it (16-52 m) and a dark
    # backdrop at 56 m. The interior is no longer darkened by hand (the v3.1 copies at x0.3 were the black spots of
    # review r3 W1): its darkness is the sky visibility of the occlusion pass, lit by the engine.
    trees = _stand(mix, seed, EDGE_W, EDGE_DEPTH, True)
    objs = _place_stand(trees, src, href, [(-EDGE_W, 0), (0, 0), (EDGE_W, 0)])
    hs = sorted(t[4] for t in trees if t[0] != "shrub" and t[4] > 8)
    h_med = hs[len(hs) // 2]
    # the interior stays just under the front domes, so the silhouette is the front row's (ADR 0187)
    deep = [(s, v, x, y + EDGE_DEPTH, h * 0.93, yaw) for s, v, x, y, h, yaw in _stand(mix, seed + 7, EDGE_W, 36.0, False)]
    objs += _place_stand(deep, src, href, [(-EDGE_W, 0), (0, 0), (EDGE_W, 0)])
    back = _flat("st_back", [(-60, 56, -0.5), (EDGE_W + 60, 56, -0.5), (EDGE_W + 60, 56, h_med * 0.6),
                             (-60, 56, h_med * 0.6)], (0.030, 0.032, 0.022))
    floor = _flat("st_floor", [(-60, -6, -0.05), (EDGE_W + 60, -6, -0.05), (EDGE_W + 60, 60, -0.05),
                               (-60, 60, -0.05)], (0.045, 0.040, 0.026))
    sc, cam = bake_setup(True, (1024, 512), 24)
    cam.data.ortho_scale = EDGE_W
    cam.location = (EDGE_W / 2, -120, EDGE_H / 2 - 0.3)
    cam.rotation_euler = (math.pi / 2, 0, 0)
    render_passes(objs + [back, floor], f"forest_edge_{mix}")
    for o in objs + [back, floor]:
        bpy.data.objects.remove(o, do_unlink=True)
    # mantle strip: shrubs and young trees only (bands 0, 1), other seed than the wall picture
    mt = [(s, v, x, y, min(h, MANTLE_H - 0.9), yaw) for s, v, x, y, h, yaw in _mantle(mix, seed + 13, EDGE_W, bands=(0, 1))]
    objs = _place_stand(mt, src, href, [(-EDGE_W, 0), (0, 0), (EDGE_W, 0)])
    floor = _flat("st_floor", [(-60, -6, -0.05), (EDGE_W + 60, -6, -0.05), (EDGE_W + 60, 12, -0.05),
                               (-60, 12, -0.05)], (0.045, 0.040, 0.026))
    mres = (1024, int(round(1024 * MANTLE_H / EDGE_W)))
    sc, cam = bake_setup(True, mres, 24)
    cam.data.ortho_scale = EDGE_W
    cam.location = (EDGE_W / 2, -120, MANTLE_H / 2 - 0.3)
    cam.rotation_euler = (math.pi / 2, 0, 0)
    render_passes(objs + [floor], f"forest_mantle_{mix}")
    for o in objs + [floor]:
        bpy.data.objects.remove(o, do_unlink=True)
    pack_edge(mix, VEG / f"forest_edge_{mix}.png", VEG / f"forest_edge_{mix}_n.png")
    info["edge"] = {"png": f"forest_edge_{mix}.png", "normal_png": f"forest_edge_{mix}_n.png", "w_m": EDGE_W,
                    "h_m": EDGE_H, "z0_m": -0.3, "h_median_m": round(h_med, 2), "trees": len(trees),
                    "v_main": EDGE_V_MAIN, "mantle": {"h_m": MANTLE_H, "plants": len(mt)}}
    # canopy: 48 x 48 m tile from above over the forest floor, wrapped copies at the borders
    trees = _stand(mix, seed + 1, CANOPY_W, CANOPY_W, False)
    off = [(dx, dy) for dx in (-CANOPY_W, 0, CANOPY_W) for dy in (-CANOPY_W, 0, CANOPY_W)]
    objs = _place_stand(trees, src, href, off)
    floor = _flat("st_floor", [(-60, -60, 0), (110, -60, 0), (110, 110, 0), (-60, 110, 0)], (0.045, 0.040, 0.026))
    sc, cam = bake_setup(False, (512, 512), 24)
    cam.data.ortho_scale = CANOPY_W
    cam.location = (CANOPY_W / 2, CANOPY_W / 2, 120)
    cam.rotation_euler = (0, 0, 0)
    render_passes(objs + [floor], f"forest_canopy_{mix}")
    for o in objs + [floor]:
        bpy.data.objects.remove(o, do_unlink=True)
    pack([f"forest_canopy_{mix}"], VEG / f"forest_canopy_{mix}.png", None, open_r=0, canopy=True)
    info["canopy"] = {"png": f"forest_canopy_{mix}.png", "w_m": CANOPY_W}
    return info


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if any(option in ARGV for option in STUDY_OPTIONS):
        # Isolated geometry-only prototype: no shared tree library or forest bake.
        import shutil
        source_dir = REPO / "art-source/world/vegetation"
        for name in ("bark_linden.png", "leaves_linden.png"):
            shutil.copyfile(source_dir / name, VEG / name)
        version = 2 if "--park-linden-study-r3" in ARGV else 1 if "--park-linden-study-r2" in ARGV else 0
        study_name = f"tree_linden_park_{version}"
        study_file = ("tree_linden_park_study", "tree_linden_park_study_r2", "tree_linden_park_study_r3")[version]
        study_grow = (grow_park_linden, grow_park_linden_r2, grow_park_linden_r3)[version]
        models=[]; info={}
        for lod in (0,1):
            obj=to_object(study_name + (".lod1" if lod else ""), study_grow(Geo(),13.5,0,lod))
            models.append(obj)
            info[f"tris_lod{lod}"]=sum(len(p.vertices)-2 for p in obj.data.polygons)
        for obj in bpy.context.scene.objects:
            obj.select_set(obj in models)
        bpy.ops.export_scene.gltf(filepath=str(VEG / (study_file + ".glb")),
                                  export_format="GLB", use_selection=True, export_apply=False, export_yup=True)
        (VEG / (study_file + ".json")).write_text(json.dumps(
            {"status":"WORKING_VALUE; visual and budget QA OPEN", "href_m":13.5, **info},
            indent=2)+"\n",encoding="utf-8")
        return
    meta = {}
    objs = []
    src = {}
    # --quick <name>: bake one tree's impostor only (look development), nothing exported
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    quick = argv[argv.index("--quick") + 1] if "--quick" in argv else None
    cached = {}
    if "--reuse-bakes" in argv and (VEG / "trees_meta.json").exists():
        cached = json.loads((VEG / "trees_meta.json").read_text(encoding="utf-8"))
    rebake = set(argv[argv.index("--rebake") + 1].split(",")) if "--rebake" in argv else set()   # species
    # 0227: opt-in only so a routine rebuild of established vegetation is unchanged.
    # The full opt-in export includes all existing species plus tree_willow_0 in
    # trees.glb / trees_lod2.glb / trees_meta.json, with the normal impostor bake.
    experimental = ("willow",) if "--include-willow" in argv or quick == "tree_willow_0" else ()
    willow_open = willow_open_radius(argv) if experimental else 1
    if experimental:
        # This writes only the requested output directory and must not run during
        # module import, on normal species-only exports, or while r2 is active.
        write_willow_leaf_atlas(VEG / "leaves_willow.png")
    for sp in ("pine", "birch", "alder", "maple", "linden", "shrub") + NEW_SPECIES + experimental + ADDED_0308 + ADDED_0352:
        for v in range(NVAR.get(sp, 3)):
            name = f"tree_{sp}_{v}"
            if quick and name != quick:
                continue
            g0, H = grow(sp, v, 0)
            o0 = to_object(name, g0)
            g1, _ = grow(sp, v, 1)
            if sp not in NEW_SPECIES and sp != "willow":
                g1 = reuse_leaf_lod(g0, g1, sum(map(ord, sp)) * 31 + v)
            o1 = to_object(name + ".lod1", g1)
            o1.hide_render = True
            if sp in NO_IMPOSTOR:
                objs += [o0, o1]
                src[name] = o0
                meta[name] = {"species": sp, "variant": v, "href_m": round(H, 2),
                              "tris_lod0": sum(len(p.vertices) - 2 for p in o0.data.polygons),
                              "tris_lod1": sum(len(p.vertices) - 2 for p in o1.data.polygons)}
                continue
            png = VEG / f"impostor_{name}.png"
            prior = cached.get("trees", {}).get(name)
            res = tuple(int(r * IMP_SCALE.get(sp, 1.0)) for r in IMP_RES)
            if prior and png.exists() and (VEG / f"impostor_{name}_n.png").exists() and sp not in rebake and sp != "willow":
                half_w = max(math.hypot(v[0], v[1]) for v in o0.bound_box)
                S = max(H * 1.05, 2.0 * half_w * 1.04 / IMP_ASPECT)
            else:
                S = bake_impostor(o0, name, H, res)
                # ADR0088: opening erased 1–2px photographed twig connections,
                # leaving detached broad green islands. Keep connected pine twigs;
                # still reject isolated specks. Non-pine and forest HLOD retain
                # their established opening / component rules (far shimmer guard).
                open_r = willow_open if sp == "willow" else (0 if sp in ("pine", "spruce", "pineyoung") else 1)
                # impostor-rebake-s24: the island size was tuned in texels of a 384-row view - kept the same in metres
                # (area x kr^2). The opening radius is not scaled: r 1 still drops 1-2 texel specks (< 1 texel of the
                # 2048 x 512 GPU copy), while the 7 x 7 square of r 3 cut every crown edge into visible blocks.
                kr = res[1] / IMP_REF_H
                pack([f"impostor_{name}_{k}" for k in range(IMP_NF)], png, VEG / f"impostor_{name}_n.png",
                     open_r=open_r,
                     min_island=int(round(16 * kr * kr)) if sp in ("pine", "spruce", "pineyoung") else 0,
                     width=int(round(IMP_ATLAS_W * res[1] / IMP_RES[1])))
            o2 = impostor_object(name, H, png, S)
            o2.hide_render = True
            objs += [o0, o1, o2]
            src[name] = o0
            meta[name] = {"species": sp, "variant": v, "href_m": round(H, 2), "impostor_frame_m": round(S, 2),
                          "impostor_views": IMP_NF, "impostor_aspect": round(IMP_ASPECT, 4),
                          "tris_lod0": sum(len(p.vertices) - 2 for p in o0.data.polygons),
                          "tris_lod1": sum(len(p.vertices) - 2 for p in o1.data.polygons), "tris_lod2": 2}
            if sp == "willow":
                meta[name]["experimental_open_radius"] = willow_open
    if quick:
        return
    href = {k: v["href_m"] for k, v in meta.items()}
    # --rebake-forest <mix>[,<mix>]: with --reuse-bakes, bake only these HLOD mixes again (ADR 0170), keep the rest
    redo = set(argv[argv.index("--rebake-forest") + 1].split(",")) if "--rebake-forest" in argv else set()
    forest = dict(cached.get("forest_hlod") or {})
    for i, mix in enumerate(FOREST_MIX):
        if mix not in forest or mix in redo:
            forest[mix] = bake_forest(mix, src, href, 1000 + i)
    for fn, sel in (("trees.glb", [o for o in objs if not o.name.endswith(".lod2")]),
                    ("trees_lod2.glb", [o for o in objs if o.name.endswith(".lod2")])):
        for o in bpy.context.scene.objects:
            o.select_set(o in sel)
        bpy.ops.export_scene.gltf(filepath=str(VEG / fn), export_format="GLB", use_selection=True,
                                  export_apply=False, export_yup=True)
    (VEG / "trees_meta.json").write_text(json.dumps({"note": "built at href_m; instance scale = h / href_m",
                                                      "trees": meta, "forest_hlod": forest,
                                                      "foliage_tint": FOLIAGE_TINT},
                                                     indent=1, sort_keys=True) + "\n", encoding="utf-8")
    print("[trees] wrote", VEG / "trees.glb")


if __name__ == "__main__":
    main()
