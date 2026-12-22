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
        sealed class AtlasEntry
        {
            public string name;
            public Texture2D texture;
            public int users;
        }
        static readonly Dictionary<string,AtlasEntry> textures=new();
        readonly List<AtlasEntry> borrowed=new();

        Texture2D Atlas(string name)
        {
            if (!textures.TryGetValue(name,out var entry) || !entry.texture)
            {
                var png=File.ReadAllBytes(Path.Combine(Vegetation,"impostor_"+name+".png"));
                var tex=new Texture2D(2,2,TextureFormat.RGBA32,true);
                if (!tex.LoadImage(png,true)) { Release(tex); throw new InvalidDataException(name); }
                textures[name]=entry=new AtlasEntry { name=name, texture=tex };
            }
            borrowed.Add(entry);
            entry.users++;
            return entry.texture;
        }

        void ReturnTextures()
        {
            foreach (var entry in borrowed)
            {
                if (--entry.users!=0) continue;
                if (textures.TryGetValue(entry.name,out var current) && ReferenceEquals(entry,current))
                    textures.Remove(entry.name);
                if (entry.texture) Release(entry.texture);
            }
            borrowed.Clear();
        }

        void PrototypeGeometry(string name, Geometry g, List<Vector2> uv, out Material mat)
        {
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
        }

        Mesh UploadPrototype(string name, Geometry g, List<Vector2> uv)
        {
            var mesh=Own(new Mesh { name=name });
            mesh.SetVertices(g.points);
            mesh.SetTriangles(g.indices,0);
            mesh.SetUVs(0,uv);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            return mesh;
        }

        // art-source/world/vegetation/trees_meta.json, href_m in model metres.
        static float ReferenceHeight(string name) => name switch {
            "tree_pine_0"=>17.93f, "tree_pine_1"=>19.77f, "tree_pine_2"=>20.39f,
            "tree_birch_0"=>15.03f, "tree_birch_1"=>13.43f, "tree_birch_2"=>14.71f,
            "tree_spruce_0"=>21.03f, "tree_spruce_1"=>21.29f, "tree_spruce_2"=>21.86f,
            _=>throw new InvalidDataException(name)
        };

        public int ShoreTreesRemoved { get; private set; }
        IEnumerable<GameObject> Points(BinaryReader r,int count)
        {
            Require(Text(r,4)=="PTS1");
            int n=r.ReadUInt16(), groups=r.ReadInt32();
            Require(r.ReadInt32()==count && groups>=0 && groups<=count && n<=11);
            var lib=Own(ScriptableObject.CreateInstance<WorldInstanceSet>());
            WorldInstanceSet trees;
            if(streaming)
            {
                Phase="PointLibrary";
                var request=Resources.LoadAsync<WorldInstanceSet>("KtlTrees");
                while(!request.isDone) yield return null;
                trees=request.asset as WorldInstanceSet;
                yield return null;
            }
            else trees=Resources.Load<WorldInstanceSet>("KtlTrees");
            Phase="PointPrototypes";
            int offset=trees ? trees.materials.Length : 0;
            lib.materials=new Material[offset+n];
            if (trees) Array.Copy(trees.materials,lib.materials,offset);
            var href=new float[n];
            lib.prototypes=new WorldInstanceSet.Prototype[n];
            for (int i=0;i<n;i++)
            {
                string name=Text(r,r.ReadUInt16());
                if (trees && name.StartsWith("tree_",StringComparison.Ordinal))
                {
                    var model=Array.Find(trees.prototypes,p=>p.name==name);
                    Require(model!=null && model.lods.Length>=3);
                    lib.prototypes[i]=model;
                    href[i]=ReferenceHeight(name);
                    continue;
                }
                yield return null;
                var geometry=new Geometry();
                var uv=new List<Vector2>();
                PrototypeGeometry(name,geometry,uv,out lib.materials[offset+i]);
                yield return null;
                var mesh=UploadPrototype(name,geometry,uv);
                href[i]=1;
                lib.prototypes[i]=new WorldInstanceSet.Prototype { name=name,lods=new[]{mesh},
                    lodEndM=new[]{1000f},materialStart=new[]{offset+i},shadowLodMask=1 }; // WORKING_VALUE
            }
            foreach (var step in Q10ForestAttachSteps(lib, n, href, (newN, newHref) => { n = newN; href = newHref; }))
                yield return null;
            yield return null;
            Phase="Points";
            var runs=new List<PointRenderer.PointRun>();
            var matrices=new List<Matrix4x4>();
            int decoded=0;
            for (int i=0;i<groups;i++)
            {
                int cell=r.ReadSByte()*256+r.ReadSByte(), id=r.ReadUInt16(), size=r.ReadUInt16();
                Require(id<n && size>0 && size<=count-decoded);
                decoded+=size;
                int start=0;
                bool high=false;
                for (int j=0;j<size;j++)
                {
                    if ((decoded-size+j)%256==255) yield return null;
                    r.ReadUInt64();
                    int flags=r.ReadByte();
                    bool wide=(flags&1)!=0, tree=(flags&4)!=0;
                    Require(flags<16 && tree==lib.prototypes[id].name.StartsWith("tree_",StringComparison.Ordinal));
                    if (high!=((flags&2)!=0))
                    {
                        if (!tree && j>start) runs.Add(new PointRenderer.PointRun(cell,id,j-start,null,high));
                        start=j;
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
                    if (tree)
                    {
                        if (water.ExcludesTree(x,z)) { ShoreTreesRemoved++; continue; }
                        forest.Add(x,z,new KtlForest.Seed(id,scale,lean,yaw,high));
                        continue;
                    }
                    matrices.Add(Matrix4x4.TRS(new Vector3(x,y,z),Quaternion.Euler(0,yaw,lean),Vector3.one*scale));
                }
                if (!lib.prototypes[id].name.StartsWith("tree_",StringComparison.Ordinal))
                    runs.Add(new PointRenderer.PointRun(cell,id,size-start,null,high));
            }
            Require(decoded==count);
            End(r);
            var batches=new SortedDictionary<int,List<Matrix4x4>>();
            int accepted=0;
            yield return null;
            Matrix4x4[] output=null;
            Q10ForestHlodMath.Layout hlodLayout=null;
            Phase="Forest";
            foreach (var _ in Prepare(Collect)) yield return null;
            void Collect()
            {
                var canopy=new List<Q10Canopy>();
                forest.Visit(forestEast,forestNorth,(x,z,seed,yaw)=>{
                    if (water.ExcludesTree(x,z)) return;
                    canopy.Add(new Q10Canopy(x,z,seed,yaw));
                });
                Q10ForestCollect(canopy,batches,ref accepted,n,href,out hlodLayout);
                output=new Matrix4x4[matrices.Count+accepted];
                matrices.CopyTo(output);
                int next=matrices.Count;
                foreach (var pair in batches)
                {
                    pair.Value.CopyTo(output,next);
                    next+=pair.Value.Count;
                }
            }
            if (output.Length==0) yield break;
            yield return null;
            WorldInstanceSet hlodCanopy=null;
            if (hlodLayout!=null && hlodLayout.Cells.Count>0)
            {
                Phase="ForestHlod";
                foreach (var _ in Q10ForestHlodBuildSteps(lib,hlodLayout,c=>hlodCanopy=c))
                    yield return null;
            }
            foreach (var pair in batches)
            {
                int k=pair.Key/4;
                bool high=((pair.Key>>1)&1)!=0;
                bool member=(pair.Key&1)!=0;
                int cell=k/n;
                int proto=k%n;
                string forestId=hlodCanopy!=null && member && hlodLayout.ActiveCellSet.Contains(cell)
                    ? Q10ForestHlodMath.CellId(cell) : null;
                // Separate namespace from the signed PTS1 furniture cells.
                runs.Add(new PointRenderer.PointRun(65536+cell,proto,pair.Value.Count,forestId,high));
            }
            yield return null;
            Phase="Instances";
            WorldInstanceSet set=null;
            int slice=0;
            foreach (var _ in PointRenderer.BuildSlices(lib,runs,output,value=>set=Own(value),hlodCanopy))
                if (++slice%4==0) yield return null; // WORKING_VALUE
            gameObject.AddComponent<WorldInstances>().set=set;
        }
    }
}
