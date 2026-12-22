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
            var cache=(IDictionary)System.Type.GetType("TileLab.KtlRoot, TileLab",true).GetField("textures",
                BindingFlags.NonPublic|BindingFlags.Static).GetValue(null);
            const string name="tree_pine_0";
            Texture2D Borrow(GameObject go)=>(Texture2D)System.Type.GetType("TileLab.KtlRoot, TileLab",true).GetMethod("Atlas",local)
                .Invoke(go.AddComponent(System.Type.GetType("TileLab.KtlRoot, TileLab",true)),new object[]{name});
            // Match WorldStreamer unloading. EditMode does not guarantee MonoBehaviour.OnDestroy.
            void Unload(GameObject tile)
            {
                tile.GetComponent<Game.World.Streaming.IKtlRelease>().ReleaseOwned();
                Object.DestroyImmediate(tile);
            }
            try
            {
                Assert.IsFalse(cache.Contains(name));
                Object.DestroyImmediate(Borrow(a));
                var current=Borrow(b);
                Assert.IsTrue(current!=null);
                Unload(oldFirst ? a : b);
                Assert.AreEqual(oldFirst,current!=null);
                Assert.AreEqual(oldFirst,cache.Contains(name));
                Unload(oldFirst ? b : a);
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
