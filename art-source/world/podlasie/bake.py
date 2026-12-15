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
        box(-W+.51,D-.19,1.61,.46,.035,.63,cream)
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
            for x in (-W*.46,W*.46):
                n=len(verts)
                window(x,H-1.42)
                for v in verts[n:]:
                    v.x,v.y=-v.x,-v.y
            if timber:
                window(0,H+R*.37,.8,.99)
            if idx==3:
                for x in (-2.4,2.4):
                    window(x,1.84,1.8)
                box(0,-D-.67,3.38,7,1.45,.19,"999588")
                box(0,-D-1.32,4.4,7,.065,.08,charcoal)
                for i in (-1,1):
                    box(i*3.46,-D-.69,4.4,.065,1.32,.08,charcoal)
                    for k in range(7):
                        box(i*3.46,-D-.11-k*.2,3.89,.04,.04,1,charcoal,lod=int(k in (0,6)))
                for j in range(36):
                    box(-3.45+.197*j,-D-1.32,3.89,.034,.04,1,charcoal,lod=int(j%5==0))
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
                box(W+.17+j*.33,0,.18-.06*j,.34,1.56,.36-.12*j,"898478")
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
            box(1.36,-D-.24,1.28,.058,.06,2.38,cream,lod=0)
            box(0,-D-.77,.09,w,1.65,.18,"807d76")
    if R:
        box(0,0,H+R/2,w,d,R,wall,peak=True)
        for i in (-1,1):
            if i==-1 and (barn or shelter):
                verts[-8:] = [Vector((-v.y*w/d,v.x*d/w,v.z)) for v in verts[-8:]]
            a,breadth=(D,W) if barn or shelter else (W,D)
            t=atan2(R,a)
            length=hypot(a,R)
            for j in range(2 if not level else 1):
                if j==0:
                    box(i*(a/2+.165*math.cos(t)),0,H+R/2+.066-.165*math.sin(t),length+.39,2*breadth+.78,.145,roof,i*t)
                else:
                    for k in range(int(2*breadth/.68)+1):
                        box(i*(a/2+.165*math.cos(t)),-breadth+k*.68,H+R/2+.15-.165*math.sin(t),length+.39,.03,.046,roof,i*t)
                n=1 if not j else int(2*breadth/.68)+1
                if barn or shelter:
                    for v in verts[-8*n:]:
                        v.x,v.y=-v.y,v.x
            if timber:
                box(i*(W/2+.116),-D-.402,H+R/2-.116*R/W,length+.48,.082,.16,cream,i*t)
        if barn or shelter:
            box(0,0,H+R+.137,w+.84,.19,.12,roof)
        else:
            box(0,0,H+R+.137,.19,d+.84,.12,roof)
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


def weather(m):
    # Lighter rain streaks on vertical surfaces, damp splash zone at the foot.
    nt=m.node_tree
    def node(kind):
        return nt.nodes.new("ShaderNode"+kind)
    link=nt.links.new
    pos=node("NewGeometry").outputs["Position"]
    scale=node("VectorMath")
    scale.operation="MULTIPLY"
    scale.inputs[1].default_value=(3,3,.48) if m.name.startswith(name+"_body") else (.67,.67,1)
    link(pos,scale.inputs[0])
    noise=node("TexNoise")
    noise.inputs["Scale"].default_value=2.8
    noise.inputs["Detail"].default_value=5
    link(scale.outputs[0],noise.inputs[0])
    sep=node("SeparateXYZ")
    link(pos,sep.inputs[0])
    def ramp(src,lo,hi,a,c):
        r=node("MapRange")
        link(src,r.inputs[0])
        for i,v in enumerate([lo,hi,a,c],1):
            r.inputs[i].default_value=v
        return r.outputs[0]
    mul=node("Math")
    mul.operation="MULTIPLY"
    link(ramp(sep.outputs[2],.04,.63,.44,1),mul.inputs[0])
    contrast = .69 if timber or fence or idx in (5,10) else .85
    if not m.name.startswith(name+"_body"):
        contrast = .9
    streaks = ramp(noise.outputs[0],.28,.72,contrast,1)
    if idx==6 and m.name.startswith(name+"_body"):
        # Horizontal mortar courses on the masonry barn.
        courses=node("Math")
        courses.operation="MULTIPLY"
        link(sep.outputs[2],courses.inputs[0])
        courses.inputs[1].default_value=12
        frac=node("Math")
        frac.operation="FRACT"
        link(courses.outputs[0],frac.inputs[0])
        joint=node("Math")
        joint.operation="MULTIPLY"
        link(streaks,joint.inputs[0])
        link(ramp(frac.outputs[0],.06,.16,1.24,.92),joint.inputs[1])
        streaks=joint.outputs[0]
    link(streaks,mul.inputs[1])
    em=node("Emission")
    link(mul.outputs[0],em.inputs[0])
    if m.name.startswith(name+"_glass"):
        em.inputs[1].default_value=1.15
    link(em.outputs[0],nt.nodes["Material Output"].inputs[0])

def export(ob):
    global materials,level,rng
    folder=root/name
    folder.mkdir(exist_ok=True)
    def write(file,data):
        (folder/file).write_text(json.dumps(data,indent=2)+"\n")
    def save(obj,file):
        focus(obj)
        b.ops.export_scene.gltf(filepath=str(folder/file),use_selection=True,
                                export_vertex_color="ACTIVE",export_all_vertex_colors=False,export_format="GLB",export_yup=True,export_tangents=level==0)
        return len(obj.data.loop_triangles)
    ob.data.uv_layers.new()
    b.ops.object.mode_set(mode="EDIT")
    b.ops.mesh.select_all(action="SELECT")
    b.ops.uv.smart_project(angle_limit=1.1,island_margin=.002,margin_method="FRACTION")
    b.ops.object.mode_set(mode="OBJECT")
    hi=ob.copy()
    hi.data=ob.data.copy()
    sc.collection.objects.link(hi)
    bevel=hi.modifiers.new("Edge wear","BEVEL")
    bevel.width=.009 if fence else .014
    bevel.segments=4
    bevel.use_clamp_overlap=False
    high_tris=len(hi.evaluated_get(b.context.evaluated_depsgraph_get()).data.loop_triangles)
    focus(ob)
    hi.select_set(True)
    images={}
    sc.render.bake.use_selected_to_active=True
    sc.render.bake.cage_extrusion=.009
    sc.render.bake.max_ray_distance=.05
    sc.render.bake.margin=3
    sc.render.bake.margin_type="EXTEND"
    sc.cycles.bake_type="AO"
    for i,m in enumerate(materials):
        hi.data.materials[i]=m.copy()
        weather(hi.data.materials[i])
    for kind in ("NORMAL","AO","EMIT"):
        tex=b.data.images.new(name+"_"+kind,1024,1024,alpha=False)
        tex.colorspace_settings.name="sRGB" if kind=="EMIT" else "Non-Color"
        for m in materials:
            nt=m.node_tree
            img=nt.nodes.new("ShaderNodeTexImage")
            img.image=tex
            nt.nodes.active=img
            images[m,kind]=img
        b.ops.object.bake(type=kind)
        tex.filepath_raw=str(out/(name+"_"+kind+".png"))
        tex.file_format="PNG"
        tex.save()
    b.data.objects.remove(hi,do_unlink=True)
    group=b.data.node_groups.get("glTF Material Output")
    if group is None:
        group=b.data.node_groups.new("glTF Material Output","ShaderNodeTree")
        group.interface.new_socket(name="Occlusion",in_out="INPUT",socket_type="NodeSocketFloat")
    for m in materials:
        nt=m.node_tree
        bs=nt.nodes["Principled BSDF"]
        occ=nt.nodes.new("ShaderNodeGroup")
        occ.node_tree=group
        nt.links.new(images[m,"AO"].outputs[0],occ.inputs[0])
        normal=nt.nodes.new("ShaderNodeNormalMap")
        nt.links.new(images[m,"NORMAL"].outputs[0],normal.inputs[1])
        nt.links.new(normal.outputs[0],bs.inputs["Normal"])
        mix=nt.nodes.new("ShaderNodeMixRGB")
        mix.blend_type="MULTIPLY"
        mix.inputs[0].default_value=1
        nt.links.new(bs.inputs[0].links[0].from_socket,mix.inputs[1])
        nt.links.new(images[m,"EMIT"].outputs[0],mix.inputs[2])
        nt.links.new(mix.outputs[0],bs.inputs[0])
    for m in materials:
        nt=m.node_tree
        nt.links.new(images[m,"EMIT"].outputs[0],nt.nodes["Principled BSDF"].inputs[0])
    tris=save(ob,name+".glb")
    for m in materials:
        nt=m.node_tree
        mix=next(n for n in nt.nodes if n.type=="MIX_RGB")
        nt.links.new(mix.outputs[0],nt.nodes["Principled BSDF"].inputs[0])
    level=1
    materials=[material("_far_"+k,r) for k,r in [("body",.82),("glass",.19),("sheet",.56)]]
    rng=random.Random(idx)
    far=mesh()
    fartris=save(far,name+"_lod1.glb")
    b.data.objects.remove(far,do_unlink=True)
    write("dims.json",{"xyz_m":[round(v,4) for v in ob.dimensions],"status":"WORKING_VALUE"})
    write(name+"_meta.json",dict(asset=name,blender=b.app.version_string,device="CUDA GTX 1070",
        pivot="ground centre, front -Y Blender / +Z glTF",triangles=[tris,fartris],
        source_high_triangles=high_tris,materials="original procedural",lod=[name+".glb",name+"_lod1.glb"]))

run()


