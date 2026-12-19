using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MiniGolfJoints;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic profiles, joint types and quantities.
    public sealed class B7802Tests
    {
        const CargoFit.Feature P = CargoFit.Feature.Pallets;
        static readonly (string, string)[] Pair = { ("start", "x"), ("y", "end") };
        static readonly (string, string, string)[] Rules = { ("x", "y", "a") };
        static readonly (string, long)[] Empty = Array.Empty<(string, long)>();

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = Check(null, null, null, null);
            Assert.That(unknown.Verdict, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(unknown.Operation, Is.Null);
            var flags = Check((CargoFit.Feature)128 | P, Pair, Rules, Empty);
            Assert.That(flags.Verdict, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(flags.Operation, Is.Null);
            var blocked = Check(CargoFit.Feature.None, null, null, null);
            Assert.That(blocked.Verdict, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(blocked.Operation, Is.Null);
        }

        [Test]
        public void DirectedRulesConsumeStockInRouteOrder()
        {
            var route = new[] { ("s", "x"), ("y", "y"), ("x", "e") };
            var rules = new[] { ("y", "x", "Z"), Rules[0] };
            var stock = new[] { ("a", long.MaxValue), ("Z", 1L) };
            var result = Check(P | CargoFit.Feature.Refrigeration, route, rules, stock);
            Assert.That(result.Verdict, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Operation.Status, Is.EqualTo(Outcome.Ready));
            Assert.That(result.Operation.Joints, Is.EqualTo(new[] { "a", "Z" }));
            Assert.That(result.Operation.Remaining, Is.EqualTo(new[] { ("a", long.MaxValue - 1) }));
            Assert.That(result.Operation.Shortages, Is.Empty);
        }

        [Test]
        public void MissingReverseDiscardsPartialBalance()
        {
            var route = new[] { ("s", "x"), ("y", "y"), ("x", "e") };
            var r = Check(P, route, Rules, Empty).Operation;
            Assert.That(r.Status, Is.EqualTo(Outcome.NoConnection));
            Assert.That(r.BreakIndex, Is.EqualTo(1));
            Assert.That(r.Joints, Is.Empty);
            Assert.That(r.Shortages, Is.Empty);
            Assert.That(r.Remaining, Is.Empty);
        }

        [Test]
        public void RepeatedTypeSharesStockAndReportsOrdinalDeficits()
        {
            var route = new[] { ("s", "x"), ("y", "x"), ("y", "b"), ("c", "d"), ("e", "f") };
            var rules = new[] { Rules[0], ("b", "c", "Z"), ("d", "e", "a") };
            var stock = new[] { ("spare", 4L), ("a", 1L) };
            var originalRoute = route.Clone();
            var originalRules = rules.Clone();
            var originalStock = stock.Clone();
            for (int run = 0; run < 2; run++)
            {
                var r = Check(P, route, rules, stock).Operation;
                Assert.That(r.Status, Is.EqualTo(Outcome.Shortage));
                Assert.That(r.Joints, Is.EqualTo(new[] { "a", "a", "Z", "a" }));
                Assert.That(r.Shortages, Is.EqualTo(new[] { ("Z", 1L), ("a", 2L) }));
                Assert.That(r.Remaining, Is.EqualTo(new[] { ("spare", 4L) }));
                Assert.That(route, Is.EqualTo(originalRoute));
                Assert.That(rules, Is.EqualTo(originalRules));
                Assert.That(stock, Is.EqualTo(originalStock));
            }
        }

        [Test]
        public void SingleModuleNeedsNoJoint()
        {
            var r = Check(P, new[] { Pair[0] }, Array.Empty<(string, string, string)>(), Empty).Operation;
            Assert.That(r.Status, Is.EqualTo(Outcome.Ready));
            Assert.That(r.Joints, Is.Empty);
        }

        [Test]
        public void InvalidDefinitionsTakePriorityOverFeasibility()
        {
            const Outcome bad = Outcome.InvalidData;
            Assert.That(Check(P, null, Rules, Empty).Operation.Status, Is.EqualTo(bad));
            Assert.That(Check(P, Array.Empty<(string, string)>(), Rules, Empty).Operation.Status, Is.EqualTo(bad));
            Assert.That(Check(P, Pair, null, Empty).Operation.Status, Is.EqualTo(bad));
            Assert.That(Check(P, Pair, Rules, null).Operation.Status, Is.EqualTo(bad));
            Assert.That(Check(P, new[] { (" ", "x") }, Rules, Empty).Operation.Status, Is.EqualTo(bad));
            Assert.That(Check(P, Pair, new[] { ("y", "x", "") }, Empty).Operation.Status, Is.EqualTo(bad));
            Assert.That(Check(P, Pair, new[] { Rules[0], ("x", "y", "b") }, Empty).Operation.Status, Is.EqualTo(bad));
            Assert.That(Check(P, Pair, Rules, new[] { ("a", 0L), ("a", 1L) }).Operation.Status, Is.EqualTo(bad));
            Assert.That(Check(P, Pair, Rules, new[] { (" a", 0L) }).Operation.Status, Is.EqualTo(bad));
            Assert.That(Check(P, Pair, Rules, new[] { ("a", long.MinValue) }).Operation.Status, Is.EqualTo(bad));
        }
    }
}
