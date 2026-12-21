using System;
using System.Collections.Generic;
using System.IO;
using Game.World;
using UnityEngine;

namespace TileLab
{
    public sealed partial class KtlRoot
    {
        public static string Vegetation
        {
            get
            {
                if (Application.isEditor)
                    return Path.GetFullPath(Path.Combine(Application.dataPath,"../../art-source/world/vegetation"));
                var args=Environment.GetCommandLineArgs();
                int index=Array.IndexOf(args,"-ktlVegetation");
                return index>=0 && index+1<args.Length ? args[index+1] :
                    Path.Combine(Application.streamingAssetsPath,"KTLVegetation");
            }
        }
        // Stage 3 exports nine tree variants and two street furniture prototypes.
        static readonly Dictionary<string,(Texture2D texture,int users)> textures=new();
        readonly List<string> borrowed=new();

        Texture2D Atlas(string name)
        {
            if (!textures.TryGetValue(name,out var entry) || !entry.texture)
            {
                var png=File.ReadAllBytes(Path.Combine(Vegetation,"impostor_"+name+".png"));
                var tex=new Texture2D(2,2,TextureFormat.RGBA32,true);
                if (!tex.LoadImage(png,true)) { Release(tex); throw new InvalidDataException(name); }
                entry=(tex,0);
            }
            borrowed.Add(name);
            textures[name]=(entry.texture,entry.users+1);
            return entry.texture;
        }

        void ReturnTextures()
        {
            foreach (string key in borrowed)
            {
                var entry=textures[key];
                if (entry.users==1) { textures.Remove(key); Release(entry.texture); }
                else textures[key]=(entry.texture,entry.users-1);
            }
            borrowed.Clear();
        }

        Mesh Prototype(string name,out Material mat)
        {
            var mesh=Own(new Mesh { name=name });
            var g=new Geometry();
            var uv=new List<Vector2>();
            if (name.StartsWith("tree_",StringComparison.Ordinal))
            {
                string[] fields=name.Split('_');
                Require(fields.Length==3 && (fields[1]=="pine" || fields[1]=="spruce" || fields[1]=="birch")
                    && (fields[2]=="0" || fields[2]=="1" || fields[2]=="2"));
                mat=Surface(name,Color.white);
                mat.mainTexture=Atlas(name);
                mat.SetFloat("_Cull",0);
                mat.SetFloat("_AlphaClip",1);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.renderQueue=2450;
                // Two perpendicular views from the six-view atlas (forest_hlod.py).
                for (int view=0;view<4;view+=3)
                {
                    Vector3 x=(view==0 ? Vector3.right : Vector3.forward)/3;
                    g.Quad(-x,-x+Vector3.up,x+Vector3.up,x);
                    float u=view/6f, v=(view+1)/6f;
                    uv.Add(new Vector2(u,0)); uv.Add(new Vector2(u,1));
                    uv.Add(new Vector2(v,1)); uv.Add(new Vector2(v,0));
                }
            }
            else
            {
                Require(name=="lamp_8m" || name=="sign_post");
                mat=Surface(name,new Color(.51f,.53f,.52f));
                // WORKING_VALUE tapered galvanized posts and lamp head.
                bool lamp=name=="lamp_8m";
                float h=lamp ? 8 : 2.8f;
                void Ring(float y,float r,float top,float radius,float shift)
                {
                    for (int k=0;k<12;k++)
                    {
                        Vector3 Radial(int i) => Quaternion.Euler(0,i*30,0)*Vector3.forward;
                        var a=Radial(k); var b=Radial(k+1);
                        g.Quad(a*r+Vector3.up*y,b*r+Vector3.up*y,
                            b*radius+Vector3.up*top+Vector3.right*shift,a*radius+Vector3.up*top+Vector3.right*shift);
                    }
                }
                Ring(0,lamp ? .11f : .04f,h,lamp ? .055f : .04f,0);
                if (lamp) Ring(h,.055f,h+.24f,.21f,.54f);
                foreach (var p in g.points) uv.Add(new Vector2(p.x,p.y));
            }
            mesh.SetVertices(g.points);
            mesh.SetTriangles(g.indices,0);
            mesh.SetUVs(0,uv);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            return mesh;
        }

        public int ShoreTreesRemoved { get; private set; }

        IEnumerable<GameObject> Points(BinaryReader r,int count)
        {
            Require(Text(r,4)=="PTS1");
            int n=r.ReadUInt16(), groups=r.ReadInt32();
            Require(r.ReadInt32()==count && groups>=0 && groups<=count && n<=11);
            var lib=Own(ScriptableObject.CreateInstance<WorldInstanceSet>());
            lib.materials=new Material[n];
            lib.prototypes=new WorldInstanceSet.Prototype[n];
            for (int i=0;i<n;i++)
            {
                string name=Text(r,r.ReadUInt16());
                var mesh=Prototype(name,out lib.materials[i]);
                lib.prototypes[i]=new WorldInstanceSet.Prototype { name=name,lods=new[]{mesh},
                    lodEndM=new[]{1000f},materialStart=new[]{i},shadowLodMask=1 }; // WORKING_VALUE
            }
            var runs=new List<PointRenderer.PointRun>();
            var matrices=new List<Matrix4x4>();
            for (int i=0;i<groups;i++)
            {
                int cell=r.ReadSByte()*256+r.ReadSByte(), id=r.ReadUInt16(), size=r.ReadUInt16();
                Require(id<n && size>0 && size<=count-matrices.Count-ShoreTreesRemoved);
                int start=matrices.Count;
                bool high=false;
                for (int j=0;j<size;j++)
                {
                    if (matrices.Count%1024==1023) yield return null; // WORKING_VALUE
                    r.ReadUInt64();
                    int flags=r.ReadByte();
                    bool wide=(flags&1)!=0, tree=(flags&4)!=0;
                    Require(flags<16 && tree==lib.prototypes[id].name.StartsWith("tree_",StringComparison.Ordinal));
                    if (high!=((flags&2)!=0))
                    {
                        if (matrices.Count>start) runs.Add(new PointRenderer.PointRun(cell,id,matrices.Count-start,null,high));
                        start=matrices.Count;
                        high=!high;
                    }
                    float x=Value(r,wide)*.04f-1024,z=Value(r,wide)*.04f-1024;
                    float y=checked(baseCm+Value(r,wide))*.01f;
                    float yaw=-r.ReadUInt16()*.0001f*Mathf.Rad2Deg,scale=1,lean=0;
                    if (tree)
                    {
                        r.ReadByte();
                        scale=r.ReadUInt16()*.01f;
                        lean=r.ReadInt16()*.001f*Mathf.Rad2Deg;
                        Require(scale>0);
                    }
                    if ((flags&8)!=0) Text(r,r.ReadUInt16());
                    if (tree && water.ExcludesTree(x,z)) { ShoreTreesRemoved++; continue; }
                    matrices.Add(Matrix4x4.TRS(new Vector3(x,y,z),Quaternion.Euler(0,yaw,lean),Vector3.one*scale));
                }
                if (matrices.Count>start) runs.Add(new PointRenderer.PointRun(cell,id,matrices.Count-start,null,high));
            }
            Require(matrices.Count+ShoreTreesRemoved==count);
            End(r);
            if (matrices.Count==0) yield break;
            yield return null;
            var set=Own(PointRenderer.Build(lib,runs,matrices.ToArray()));
            gameObject.AddComponent<WorldInstances>().set=set;
        }
    }
}
