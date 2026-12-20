using System;
using System.Collections.Generic;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.RailExpoCradle;
using static Game.Gameplay.CargoFit;

namespace Game.Tests.EditMode
{
    // All scenario values are WORKING_VALUE.
    public class B8505Tests
    {
        static (string Id, IEnumerable<string> Compatible) P(string id, params string[] options)
            => (id, options);

        [Test]
        public void PartialPlanInOrdinalOrder()
        {
            var answer = Assign(Feature.Pallets | Feature.Refrigeration, new[] { "x" },
                new[] { P("a", "x"), P("Z", "x"), P("B") });
            Assert.AreEqual(Verdict.Compatible, answer.Status);
            Assert.AreEqual(new[] { ("Z", "x") }, answer.Result.Assignments);
            Assert.AreEqual(new[] { "B", "a" }, answer.Result.SecondTrip);
        }

        [Test]
        public void SingleOptionMovesEarlierPallet()
        {
            var plan = Assign(Feature.Pallets, new[] { "1", "2" },
                new[] { P("A", "1", "2"), P("B", "1") }).Result;
            Assert.AreEqual(new[] { ("A", "2"), ("B", "1") }, plan.Assignments);
            Assert.AreEqual(0, plan.SecondTrip.Count);
        }

        [Test]
        public void MovesEntireChain()
        {
            var plan = Assign(Feature.Pallets, new[] { "1", "2", "3" },
                new[] { P("A", "1", "2"), P("B", "2", "3"), P("C", "1") }).Result;
            Assert.AreEqual(new[] { ("A", "2"), ("B", "3"), ("C", "1") }, plan.Assignments);
        }

        [Test]
        public void RepeatableAcrossPermutationsWithoutMutation()
        {
            var ids = new[] { "a", "Z" };
            var options = new[] { "a", "Z" };
            var rows = new[] { P("B", options), P("A", options) };
            var first = Assign(Feature.Pallets, ids, rows).Result;
            var again = Assign(Feature.Pallets, new[] { "Z", "a" },
                new[] { P("A", "Z", "a"), P("B", "Z", "a") }).Result;
            Assert.AreEqual(new[] { ("A", "Z"), ("B", "a") }, first.Assignments);
            Assert.AreEqual(first.Assignments, again.Assignments);
            Assert.AreEqual(new[] { "a", "Z" }, ids);
            Assert.AreEqual(ids, options);
            Assert.AreEqual("B", rows[0].Id);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Assign(null, null, null);
            Assert.AreEqual(Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var unsupported = Assign((Feature)8, null, null);
            Assert.AreEqual(Verdict.Unknown, unsupported.Status);
            Assert.IsNull(unsupported.Result);
            var blocked = Assign(Feature.None, null, null);
            Assert.AreEqual(Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Result);
        }

        [Test]
        public void RejectsMalformedGraph()
        {
            var ids = new[] { "x" };
            const Feature f = Feature.Pallets;
            Assert.Throws<ArgumentNullException>(() => Assign(f, null, new[] { P("A") }));
            Assert.Throws<ArgumentNullException>(() => Assign(f, ids, null));
            Assert.Throws<ArgumentNullException>(() => Assign(f, ids, new[] { P("A", null) }));
            Assert.Throws<ArgumentException>(() => Assign(f, new[] { "x", "x" }, new[] { P("A") }));
            Assert.Throws<ArgumentException>(() => Assign(f, ids, new[] { P("A"), P("A") }));
            Assert.Throws<ArgumentException>(() => Assign(f, ids, new[] { P("A", "x", "x") }));
            Assert.Throws<ArgumentException>(() => Assign(f, ids, new[] { P("A", "X") }));
            Assert.Throws<ArgumentException>(() => Assign(f, ids, new[] { P(" ") }));
            Assert.Throws<ArgumentException>(() => Assign(f, new[] { "" }, new[] { P("A") }));
        }
    }
}
