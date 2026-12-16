using System.Collections.Generic;
using System.Reflection;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests
{
    public class B912Tests
    {
        // Keep the production API unchanged. Reuse the same boxed struct across samples.
        readonly MethodInfo step = typeof(TrailerRattleGate).GetMethod("StepWithLongitudinalLoad",
            BindingFlags.Instance | BindingFlags.NonPublic);

        // WORKING_VALUE: synthetic loads (N), speed, mass, timing and seed.
        TrailerRattleKind? Sample(object gate, System.Random rng, int i, float z, bool coupled, float ay = 0f)
        {
            object[] args = { .02f, (i + 1) * .02, coupled, 30f, ay, 0f, 0f, 80000f, z,
                24000f, 0f, 10.0, rng, null, null, null };
            if (!(bool)step.Invoke(gate, args)) return null;
            Assert.Greater((float)args[14], 0f);
            return (TrailerRattleKind)args[13];
        }

        [Test]
        public void PullCoastBrake_OnlyOppositeThresholdHits_DetachClearsSide()
        {
            object gate = new TrailerRattleGate();
            var rng = new System.Random(912);
            int[] z = { -5000, -4999, -5001, 0, 4999, 5000, 4999, 5001, 0, -5000, -5000, 0, 5000, 0, -5000 };
            var hits = new List<int>();
            for (int i = 0; i < z.Length; i++)
            {
                var kind = Sample(gate, rng, i, z[i], i != 9);
                if (kind == TrailerRattleKind.Kingpin) hits.Add(i);
                TestContext.WriteLine($"{i}, coupled={i != 9}, Z={z[i]}, event={kind}");
            }
            CollectionAssert.AreEqual(new[] { 5, 12, 14 }, hits);
        }

        sealed class AlwaysHit : System.Random
        {
            public override double NextDouble() => 0;
        }

        [Test]
        public void ReversalDuringAccessoryCooldown_StillHits()
        {
            object gate = new TrailerRattleGate();
            var rng = new AlwaysHit();
            var first = Sample(gate, rng, 0, -5000, true, 9f);
            Assert.IsTrue(first.HasValue && first != TrailerRattleKind.Kingpin);
            Assert.AreEqual(TrailerRattleKind.Kingpin, Sample(gate, rng, 1, 5000, true));
        }
    }
}
