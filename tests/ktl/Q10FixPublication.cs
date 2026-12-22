using NUnit.Framework;
using UnityEngine;
using TileLab;

namespace UnityEngine.Rendering { public enum IndexFormat { UInt32 } }
namespace UnityEngine
{
    public record struct Vector2(float x,float y)
    {
        public static Vector2 operator *(Vector2 p,float f)=>new(p.x*f,p.y*f);
    }
    public class Texture2D
    {
        public bool alive=true;
        public static implicit operator bool(Texture2D t)=>t!=null && t.alive;
        public Texture2D(int x,int y,TextureFormat format,bool mip){}
        public bool LoadImage(byte[] bytes,bool discard)=>bytes.Length>0;
    }
    public enum TextureFormat { RGBA32 }
    public class Transform { public void SetParent(Transform root,bool world){} }
    public partial class Mesh
    {
        public static Mesh last;
        public Rendering.IndexFormat indexFormat;
        public Vector2[] uv;
        public Vector3[] normals;
        public Color32[] colors32;
        public bool recalculated;
        public void SetVertices(List<Vector3> v){last=this; vertexCount=v.Count;}
        public void SetTriangles(List<int> t,int submesh){}
        public void RecalculateNormals()=>recalculated=true;
        public void RecalculateTangents(){}
        public void SetNormals(List<Vector3> n)=>normals=n.ToArray();
        public void SetUVs(int channel,List<Vector2> u)=>uv=u.ToArray();
        public void SetColors(List<Color32> c)=>colors32=c.ToArray();
    }
    public partial class GameObject
    {
        public GameObject(){}
        public GameObject(string name){}
        public Transform transform=new();
        public T AddComponent<T>() where T:new()=>new();
    }
}

namespace TileLab
{
    public partial class KtlRoot
    {
        static void Release(Texture2D tex){ if(tex!=null) tex.alive=false; }
        static string Vegetation=>Environment.GetEnvironmentVariable("Q10FIX_VEGETATION");
        [TestCase(true)]
        [TestCase(false)]
        public void Q10FixAtlasGeneration(bool oldFirst)
        {
            var a=new KtlRoot();
            var b=new KtlRoot();
            const string name="tree_pine_0";
            Release(a.Atlas(name));
            var current=b.Atlas(name);
            (oldFirst?a:b).ReturnTextures();
            Assert.AreEqual(oldFirst,current.alive);
            (oldFirst?b:a).ReturnTextures();
            Assert.IsFalse(current.alive);
            Assert.AreEqual(0,textures.Count);
        }
    }

    public class Q10FixChannels
    {
        [Test]
        public void PublishTwice()
        {
            var g=new Geometry();
            var a=new Vector3(0,0,0);
            var b=new Vector3(0,0,1);
            var c=new Vector3(1,0,1);
            var d=new Vector3(1,0,0);
            g.AddStrip(new[]{a,b},new[]{d,c},new[]{true},17,193,
                new Vector2[]{new(2,3),new(4,5)},new Vector2[]{new(7,3),new(9,5)},true);
            for(int i=0;i<4;i++) g.normals.Add(b);
            var uv=g.uvs.ToArray();
            var colors=g.colors.ToArray();
            var normals=g.normals.ToArray();
            g.Publish(new Transform(),new Material(),false);
            CollectionAssert.AreEqual(uv,Mesh.last.uv);
            CollectionAssert.AreEqual(colors,Mesh.last.colors32);
            CollectionAssert.AreEqual(normals,Mesh.last.normals);
            Assert.AreEqual(0,g.uvs.Count+g.normals.Count+g.colors.Count);
            g.Quad(a,b,c,d);
            g.Publish(new Transform(),new Material(),false);
            Assert.IsTrue(Mesh.last.recalculated);
            Assert.IsNull(Mesh.last.colors32);
            Assert.AreEqual(new Vector2(.2f,.2f),Mesh.last.uv[2]);
        }
    }
}
