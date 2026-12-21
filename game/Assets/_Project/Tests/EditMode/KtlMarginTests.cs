using System;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class KtlMarginTests
    {
        [TestCase(2,2)]
        [TestCase(1,0)]
        public void SplitRingAndTileCut(int neighbour,int expected)
        {
            // TileLab is optional and not referenced by the test assembly.
            var type=Type.GetType("TileLab.KtlMargins, TileLab",true);
            var margins=Activator.CreateInstance(type);
            var add=(Action<ulong,int,int,int,int>)type.GetMethod("Add").CreateDelegate(
                typeof(Action<ulong,int,int,int,int>),margins);
            add(1,100,100,500,300);
            add((ulong)neighbour,700,400,300,200);
            add((ulong)neighbour,300,200,100,100);
            // Later lower endpoint makes this a deterministic replay after matching.
            add((ulong)neighbour,700,400,300,200);
            add(3,0,500,0,100);
            add(4,0,100,0,500);
            add(5,100,51200,500,51200);
            add(6,500,51200,100,51200);
            type.GetMethod("Trace").Invoke(margins,null);
            Assert.AreEqual(expected,type.GetProperty("SharedSegments").GetValue(margins));
        }
    }
}
