"""Blender 4.2 -b --factory-startup --python-exit-code 1 -P bake.py -- preview|final [asset ...]"""
import bpy as b, json, math, sys, random
from pathlib import Path
from mathutils import Vector, Euler
from math import atan2, hypot, pi

root = Path(__file__).parent
out = root.parents[5] / "artifacts" / "codex-gpu-bake-wies-s25"
out.mkdir(exist_ok=True, parents=True)
args = sys.argv[sys.argv.index("--")+1:]
final = args[0] == "final"
prefs = b.context.preferences.addons["cycles"].preferences
prefs.compute_device_type = "CUDA"
prefs.refresh_devices()
for device in prefs.devices:
    device.use = device.type == "CUDA" and "1070" in device.name
assert any(d.use for d in prefs.devices)
sc = b.context.scene
sc.render.engine = "CYCLES"
sc.cycles.device = "GPU"
sc.cycles.samples = 8
sc.cycles.use_denoising = True
sc.render.resolution_percentage = 100
sc.render.resolution_x, sc.render.resolution_y = 720, 510
sc.world.use_nodes = True
bg = sc.world.node_tree.nodes["Background"]
sc.render.image_settings.file_format = "PNG"
sc.view_settings.view_transform = "AgX"
cream, charcoal, glass, brick = "e2dbc8","393733","35454b","894938"

def box(x,y,z,a,d,h,c,ry=0,rx=0,lod=1,peak=False):
    if level > lod:
        return
    offset = len(verts)
    mat = Euler((rx,ry,0)).to_matrix()
    for k in (-1,1):
        for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]:
            v = Vector((i*a/2,j*d/2,k*h/2))
            if peak and k==1:
                v.x = 0
            verts.append(mat @ v + Vector((x,y,z)))
    shade = rng.uniform(.87,1.08)
    rgb = tuple(((int(c[i:i+2],16)/255+.055)/1.055)**2.4*shade for i in (0,2,4))
    for f in [(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]:
        ids = list(dict.fromkeys(offset+(4 if n==5 else 7 if n==6 else n) if peak else offset+n for n in f))
        if len(ids)>2:
            faces.append(ids)
            colors.extend([(*rgb,1)]*len(ids))
            mats.append(1 if c==glass else 2 if c==roof else 0)

def window(x,z,w=1.35,h=1.48,side=0,shutters=False):
    start = len(verts)
    box(x,-D-.04,z,w+.15,.09,h+.14,cream)
    box(x,-D-.10,z,w,.05,h,glass)
    box(x,-D-.14,z,.06,.045,h,cream,lod=0)
    box(x,-D-.14,z+h*.22,w,.05,.058,cream,lod=0)
    box(x,-D-.13,z-h/2-.06,w+.29,.25,.07,"aaa79c",lod=0)
    if timber:
        box(x,-D-.13,z+h/2+.11,w+.37,.19,.09,cream,lod=0)
        for j in range(-4,5):
            box(x+j*.14,-D-.14,z+h/2+.16,.095,.07,.095,cream,pi/4,lod=0)
    if shutters:
        for i in (-1,1):
            u=x+i*(w/2+.34)
            box(u,-D-.07,z,.47,.12,h,"415857")
            for k in (-1,1):
                box(u,-D-.14,z+k*h*.24,.34,.035,h*.37,cream,lod=0)
                box(u,-D-.164,z+k*h*.24,.24,.02,h*.30,wall,lod=0)
    if side:
        for v in verts[start:]:
            v.x,v.y = side*(W-D-v.y),side*v.x

def model():
    if fence:
        for x in (-W,0,W):
            box(x,0,H/2,.14,.16,H,"53483d")
        for z in (.26,.92):
            box(0,0,z,w,.08,.105,wall)
        for j in range(32):
            h = H+rng.uniform(-.04,.04)
            x = -W+.075+j*.15
            box(x,-.067,h/2+.04,.115,.045,h-.08,wall,rng.uniform(-.018,.018))
            box(x,-.067,h+.038,.115,.045,.076,wall,peak=True,lod=0)
        return
    if shelter:
        box(0,0,.065,w+.28,d+.34,.13,"898780")
        box(0,D-.06,H/2,w,.12,H,wall)
        for i in (-1,1):
            box(i*(W-.07),.13,H/2,.14,d-.26,H,wall)
            box(i*1, .34,.29,.12,.43,.42,charcoal)
        for j in range(4):
            box(0,.15+j*.136,.565,w-.64,.122,.07,"78543b")
        for j in range(3):
            box(0,D-.21,.79+j*.14,w-.65,.065,.115,"775841",lod=0)
        box(-W+.51,D-.15,1.61,.53,.06,.72,charcoal)
        box(-W+.51,D-.19,1.61,.46,.035,.63,cream,lod=0)
    else:
        box(0,0,H/2,w,d,H,wall)
        box(0,0,.19,w+.11,d+.11,.38,"716b60")
        if timber or barn:
            for i in (-1,1):
                for j in (-1,1):
                    box(i*(W-.04),j*(D-.04),H/2,.2,.2,H,cream if timber else "644935")
            if timber:
                for j in range(int((H-.4)/.165)):
                    for i in (-1,1):
                        z=.45+.165*j
                        box(0,i*D,z,w-.25,.046,.156,wall,lod=0)
                        box(i*W,0,z,.046,d-.25,.156,wall,lod=0)
            elif idx==5:
                for j in range(85):
                    box(-W+.1+j*.188,-D,H/2,.18,.075,H-.12,wall,lod=0)
        if idx<5:
            box(W*.44,.2,H+R*.78,.58,.72,1.9,brick)
            box(W*.44,.2,H+R*.78+.98,.7,.84,.11,charcoal)
            for x in (-W*.48,W*.48):
                window(x,H-1.42,shutters=idx<2)
            if timber:
                window(0,H+R*.37,.8,.99)
            if idx==3:
                for x in (-2.4,2.4):
                    window(x,1.84,1.8)
                box(0,-D-.67,3.38,7,1.45,.19,"999588")
                box(0,-D-1.32,4.4,7,.065,.08,charcoal)
                for j in range(36):
                    box(-3.45+.197*j,-D-1.32,3.89,.034,.04,1,charcoal,lod=0)
                box(0,-D-.09,4.55,1,.2,2.17,glass)
            if idx==4:
                for x in (-2,2):
                    window(x,.86,1.04,.48)
            for i in (-1,1):
                for y in (-d*.31,d*.31):
                    window(y,H-1.42,side=i)
                    if idx==3:
                        window(y,1.84,side=i)
            box(W+.06,0,1.33,.16,1.06,2.24,"594637")
            box(W+.6,0,2.62,1.46,1.86,.13,roof,.12)
            for j in range(3):
                box(W+.23+j*.31,0,.17-.05*j,.53,1.56,.34-.1*j,"898478")
        if barn or idx==8:
            for x in ([-w*.25,w*.22] if barn else [-3.88,.42]):
                bh,bw = H-.55,3.9 if barn else 3.64
                box(x,-D-.07,bh/2,bw+.22,.15,bh+.1,charcoal)
                for i in (-1,1):
                    u=x+i*bw/4
                    box(u,-D-.17,bh/2,bw/2-.04,.1,bh-.06,"655041" if barn else roof)
                    if barn:
                        for k in range(10):
                            box(u-.86+k*.19,-D-.23,bh/2,.18,.036,bh-.1,"705441",lod=0)
                        box(u,-D-.27,bh/2,.113,.07,hypot(bh-.32,1.72),"513d31",i*atan2(1.72,bh-.32),lod=0)
                    else:
                        box(u,-D-.24,2.1,1.52,.07,.54,glass)
                        for j in range(8):
                            box(u,-D-.23,.48*j+.44,1.77,.035,.024,charcoal,lod=0)
            if idx==8:
                window(4.4,3.26,2,.95)
                box(4.32,-D-.08,1.1,1.14,.2,2.2,charcoal)
            for i in (-1,1):
                window(0,H-.73,1.76,.66,i)
        if idx==7:
            for x in (-4.2,-1.23,3.98):
                window(x,1.55,2.51,1.97)
            box(1.36,-D-.08,1.21,1.54,.18,2.42,charcoal)
            box(1.36,-D-.19,1.53,1.34,.06,1.51,glass)
            box(0,-D-.68,2.91,w,1.58,.22,roof)
            for x in (-5.61,5.61):
                box(x,-D-1.24,1.41,.094,.094,2.82,roof)
            box(0,-D-.77,.09,w,1.65,.18,"807d76")
    if R:
        box(0,0,H+R/2,w,d,R,wall,peak=True)
        for i in (-1,1):
            if barn or shelter:
                verts[-8:] = [Vector((-v.y*w/d,v.x*d/w,v.z)) for v in verts[-8:]] if i==-1 else verts[-8:]
            a,breadth=(D,W) if barn or shelter else (W,D)
            t=atan2(R,a)
            length=hypot(a,R)
            for j in range(2 if not level else 1):
                if j==0:
                    box(i*a/2,0,H+R/2+.066,length+.77,2*breadth+.78,.145,roof,i*t)
                else:
                    for k in range(int(2*breadth/.68)+1):
                        box(i*a/2,-breadth+k*.68,H+R/2+.15,length+.7,.03,.046,roof,i*t)
                n=1 if not j else int(2*breadth/.68)+1
                if barn or shelter:
                    for v in verts[-8*n:]:
                        v.x,v.y=-v.y,v.x
            if timber:
                box(i*W/2,-D-.402,H+R/2,length+.82,.082,.16,cream,i*t)
        if timber:
            box(0,-D-.24,H,w+.6,.63,.11,roof,rx=.22)
    else:
        box(0,0,H+.05,w+.38,d+.53,.18,roof)
    if not shelter:
        for i in (-1,1):
            box(i*(W-.16),-D-.089,H/2,.088,.096,H,"6a6962",lod=0)

def focus(o):
    b.ops.object.select_all(action="DESELECT")
    b.context.view_layer.objects.active=o
    o.select_set(True)

def mesh():
    global verts,faces,colors,mats
    verts,faces,colors,mats=[],[],[],[]
    model()
    me=b.data.meshes.new(name)
    me.from_pydata(verts,[],faces)
    me.update()
    ob=b.data.objects.new(name+"_LOD"+str(level),me)
    sc.collection.objects.link(ob)
    attr=me.color_attributes.new(name="Color",type="BYTE_COLOR",domain="CORNER")
    for p,c in zip(attr.data,colors):
        p.color=c
    for m in materials:
        me.materials.append(m)
    for p,i in zip(me.polygons,mats):
        p.material_index=i
    focus(ob)
    return ob

def material(label,rough):
    m=b.data.materials.new(name+label)
    m.use_nodes=True
    nt=m.node_tree
    bs=nt.nodes["Principled BSDF"]
    bs.inputs["Roughness"].default_value=rough
    vc=nt.nodes.new("ShaderNodeVertexColor")
    vc.layer_name="Color"
    nt.links.new(vc.outputs[0],bs.inputs[0])
    return m

def studio(ob):
    b.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.013))
    plane=b.context.object
    floor=b.data.materials.new("gravel")
    floor.diffuse_color=(.21,.2,.17,1)
    plane.data.materials.append(floor)
    target=Vector((0,0,ob.dimensions.z*.46))
    b.ops.object.camera_add()
    cam=sc.camera=b.context.object
    cam.data.type="ORTHO"
    cam.data.ortho_scale=max((ob.dimensions.x*.88+ob.dimensions.y*.53)*1.17,
                             (ob.dimensions.z+.22*(w*.5+d*.85))*1.68)
    cam.location=target+Vector((13,-23,6))
    cam.rotation_euler=(target-cam.location).to_track_quat("-Z","Y").to_euler()
    b.ops.object.light_add(type="SUN",rotation=(.51,-.59,-.23))
    sun=b.context.object.data
    for sky in ("clear","overcast"):
        sun.energy,sun.angle=(3.3,.055) if sky=="clear" else (.65,1.1)
        bg.inputs[0].default_value=(.61,.72,.87,1) if sky=="clear" else (.84,.87,.94,1)
        sc.render.filepath=str(out/f"{name}_{args[0]}_{sky}.png")
        b.ops.render.render(write_still=True)

def run():
    global idx,name,w,d,H,R,wall,roof,W,D,fence,barn,timber,shelter,level,rng,materials
    for idx,row in enumerate(json.loads((root/"typology.json").read_text(encoding="utf-8-sig"))["variants"]):
        name,_,w,d,H,R,wall,roof=row
        if args[1:] and name not in args[1:]:
            continue
        b.ops.object.select_all(action="SELECT")
        b.ops.object.delete()
        W,D=w/2,d/2
        fence,barn,timber,shelter=idx==11,idx in (5,6),idx<3,idx in (9,10)
        materials=[material("_"+k,r) for k,r in [("body",.82),("glass",.19),("sheet",.56)]]
        rng=random.Random(idx)
        level=int(not final)
        ob=mesh()
        if final:
            export(ob)
        studio(ob)

run()


