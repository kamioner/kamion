using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Closure = Game.World.WorldBoundary.Closure;

namespace Game.Tests.EditMode
{
    public class Regression003Tests
    {
        [TestCase(0, 1, 2)]
        [TestCase(0, 2, 1)]
        [TestCase(1, 0, 2)]
        [TestCase(1, 2, 0)]
        [TestCase(2, 0, 1)]
        [TestCase(2, 1, 0)]
        public void ResolveClosures_DuplicateAndSimilarlyNamedExit_KeepBothExitsInAnyOrder(int i, int j, int k)
        {
            // B-003, synthetic parallel exits with disjoint barrier rows (ADR 0169).
            var exit = new Closure { road = "Lipowa", localPos = Vector3.zero, widthM = 7f, spanM = 12f };
            var other = new Closure { road = "Lipowa II", localPos = new Vector3(20f, 0f, 0f), widthM = 7f, spanM = 12f };
            var entries = new[] { exit, exit, other };
            var input = new List<Closure> { entries[i], entries[j], entries[k] };

            var builder = System.Type.GetType("Game.World.Import.WorldEdgeBuilder, Game.World.Import.Editor", true);
            var resolve = builder.GetMethod("ResolveClosures", BindingFlags.Public | BindingFlags.Static);
            var result = (List<Closure>)resolve.Invoke(null, new object[] { input });

            CollectionAssert.AreEquivalent(new[] { exit, other }, result);
        }
    }
}
