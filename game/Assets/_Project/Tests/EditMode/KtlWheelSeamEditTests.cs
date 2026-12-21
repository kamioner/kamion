using System;
using System.Linq;
using Game.World;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class KtlWheelSeamEditTests
    {
        [Test]
        public void SamplingIsCentredAndIncludesDw678Regression()
        {
            var xs=KtlWheelSeam.Stations(KtlWheelSeam.South).ToArray();
            Assert.AreEqual(1024,xs.Length);
            for (int i=0;i<xs.Length;i++) Assert.AreEqual(2*i+1,xs[i]);
            var p=KtlWheelSeam.Point(KtlWheelSeam.South,xs[150],.05f);
            Assert.AreEqual(760888,761611d+p.x);
            Assert.AreEqual(580863.05,581887d+p.z,.0001);
            Assert.IsTrue(KtlWheelSeam.Pass(116.086247f,116.07475f));
            Assert.IsFalse(KtlWheelSeam.Pass(116.086247f,115.81475f));
        }

        [Test]
        public void KnyszynIncludesObliqueEdgesWhereTerrainAloneWouldPass()
        {
            var xs=KtlWheelSeam.Stations(KtlWheelSeam.West).ToArray();
            Assert.AreEqual(1044,xs.Length);
            CollectionAssert.IsSubsetOf(new[]{49.440063f,1624.479980f,53.719459f,1621.606f},xs);
            Assert.IsTrue(KtlWheelSeam.Pass(135.922996f,135.921f));
            Assert.IsFalse(KtlWheelSeam.Pass(136.315312f,135.921f));
            Assert.IsFalse(KtlWheelSeam.Pass(float.NaN,0));
            Assert.IsTrue(KtlWheelSeam.Pass(0,.02f));
            Assert.IsFalse(KtlWheelSeam.Pass(0,-.02001f));
            Assert.Throws<ArgumentException>(()=>KtlWheelSeam.Stations("unknown").ToArray());
        }
    }
}
