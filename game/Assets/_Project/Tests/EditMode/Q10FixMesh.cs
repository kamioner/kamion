using System;
using System.Collections.Generic;
using NUnit.Framework;
using TileLab;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Game.Tests
{
    public sealed class Q10FixMesh
    {
        [Test]
        public void StripThenPositionOnlyQuad()
        {
            var type=System.Type.GetType("TileLab.KtlRoot, TileLab",true).Assembly.GetType("TileLab.Geometry",true);
            var geometry=Activator.CreateInstance(type,true);
            var root=new GameObject("Q10Fix");
            var material=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var meshes=new List<Mesh>();
            List<T> Channel<T>(string name)=>(List<T>)type.GetField(name).GetValue(geometry);
            Mesh Publish()
            {
                type.GetMethod("Publish").Invoke(geometry,new object[]{root.transform,material,false});
                var mesh=root.transform.GetChild(meshes.Count).GetComponent<MeshFilter>().sharedMesh;
                meshes.Add(mesh);
                return mesh;
            }
            try
            {
                var a=Vector3.zero;
                var b=Vector3.forward;
                var c=Vector3.right+b;
                var d=Vector3.right;
                var uv=new[]{new Vector2(2,3),new Vector2(4,5)};
                var other=new[]{new Vector2(7,3),new Vector2(9,5)};
                type.GetMethod("AddStrip").Invoke(geometry,new object[]{new[]{a,b},new[]{d,c},
                    new[]{true},(byte)17,(byte)193,uv,other,true});
                var normals=Channel<Vector3>("normals");
                for(int i=0;i<4;i++) normals.Add(Vector3.forward);
                var expected=Channel<Color32>("colors").ToArray();
                var strip=Publish();
                CollectionAssert.AreEqual(new[]{uv[0],other[0],uv[1],other[1]},strip.uv);
                CollectionAssert.AreEqual(expected,strip.colors32);
                CollectionAssert.AreEqual(new[]{b,b,b,b},strip.normals);
                Assert.AreEqual(0,normals.Count);
                Assert.AreEqual(0,Channel<Vector2>("uvs").Count);
                Assert.AreEqual(0,Channel<Color32>("colors").Count);

                type.GetMethod("Quad").Invoke(geometry,new object[]{a,b,c,d});
                var quad=Publish();
                CollectionAssert.AreEqual(new[]{Vector2.zero,new Vector2(0,.2f),
                    new Vector2(.2f,.2f),new Vector2(.2f,0)},quad.uv);
                Assert.AreEqual(0,quad.colors32.Length);
                Assert.AreEqual(4,quad.normals.Length);
                foreach(var n in quad.normals) Assert.AreEqual(Vector3.up,n);
            }
            finally
            {
                Object.DestroyImmediate(root);
                foreach(var mesh in meshes) Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(material);
            }
        }
    }
}
