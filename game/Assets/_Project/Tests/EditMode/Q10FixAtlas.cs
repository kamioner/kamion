using System.Collections;
using System.Reflection;
using NUnit.Framework;
using TileLab;
using UnityEngine;

namespace Game.Tests
{
    public sealed class Q10FixAtlas
    {
        [TestCase(true)]
        [TestCase(false)]
        public void ReplaceLostAtlas(bool oldFirst)
        {
            var a=new GameObject("Q10Fix A");
            var b=new GameObject("Q10Fix B");
            const BindingFlags local=BindingFlags.Instance|BindingFlags.NonPublic;
            var cache=(IDictionary)typeof(KtlRoot).GetField("textures",
                BindingFlags.NonPublic|BindingFlags.Static).GetValue(null);
            const string name="tree_pine_0";
            Texture2D Borrow(GameObject go)=>(Texture2D)typeof(KtlRoot).GetMethod("Atlas",local)
                .Invoke(go.AddComponent<KtlRoot>(),new object[]{name});
            try
            {
                Assert.IsFalse(cache.Contains(name));
                Object.DestroyImmediate(Borrow(a));
                var current=Borrow(b);
                Assert.IsTrue(current!=null);
                Object.DestroyImmediate(oldFirst ? a : b);
                Assert.AreEqual(oldFirst,current!=null);
                Assert.AreEqual(oldFirst,cache.Contains(name));
                Object.DestroyImmediate(oldFirst ? b : a);
                Assert.IsTrue(current==null);
                Assert.IsFalse(cache.Contains(name));
            }
            finally
            {
                if(a) Object.DestroyImmediate(a);
                if(b) Object.DestroyImmediate(b);
            }
        }
    }
}
