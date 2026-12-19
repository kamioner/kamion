using System;
using Game.Gameplay;
using NUnit.Framework;
using W = Game.Gameplay.BerryWeighTicket;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample weights and counts.
    public class B8212Tests
    {
        private const F Equipped = F.Pallets | F.Refrigeration;

        [TestCase(10999, W.Status.OutsideTolerance)]
        [TestCase(11000, W.Status.WithinTolerance)]
        [TestCase(11100, W.Status.WithinTolerance)]
        [TestCase(11200, W.Status.WithinTolerance)]
        [TestCase(11201, W.Status.OutsideTolerance)]
        public void SignedDifferenceAndRepeatability(int unloaded, W.Status expected)
        {
            var types = new[] { ("b", 200L), ("B", 300L) };
            var returns = new[] { ("b", 2L), ("B", 1L), ("b", 2L) };
            var lots = new[] { ("z", 7000L), ("a", 3000L) };
            for (int i = 0; i < 2; i++)
            {
                var result = W.Check(Equipped, 5000000 + unloaded, 5000000, types, returns, lots, 100);
                Assert.That(result.Fit, Is.EqualTo(CargoFit.Verdict.Compatible));
                Assert.That(result.Assessment, Is.EqualTo(expected));
                var ticket = result.Value.Value;
                Assert.That(ticket.TareGrams, Is.EqualTo(1100));
                Assert.That(ticket.NetGrams, Is.EqualTo(unloaded - 1100));
                Assert.That(ticket.DeclaredGrams, Is.EqualTo(10000));
                Assert.That(ticket.DifferenceGrams, Is.EqualTo(unloaded - 11100));
                Assert.That(types, Is.EqualTo(new[] { ("b", 200L), ("B", 300L) }));
                Assert.That(returns, Is.EqualTo(new[] { ("b", 2L), ("B", 1L), ("b", 2L) }));
                Assert.That(lots, Is.EqualTo(new[] { ("z", 7000L), ("a", 3000L) }));
            }
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((F)8, CargoFit.Verdict.Unknown)]
        [TestCase(F.None, CargoFit.Verdict.Incompatible)]
        [TestCase(F.Pallets, CargoFit.Verdict.Incompatible)]
        [TestCase(F.Refrigeration, CargoFit.Verdict.Incompatible)]
        public void FitFirst(F? features, CargoFit.Verdict verdict)
        {
            var result = W.Check(features, -1, -1, null, null, null, -1);
            Assert.That(result.Fit, Is.EqualTo(verdict));
            Assert.That(result.Assessment.HasValue, Is.False);
            Assert.That(result.Value.HasValue, Is.False);
        }

        [Test]
        public void NoReturnsAndExactMatch()
        {
            var result = W.Check(Equipped | F.LooseBulk, 101, 100, Array.Empty<(string,long)>(),
                Array.Empty<(string,long)>(), new[] { ("a", 1L) }, 0);
            Assert.That(result.Assessment, Is.EqualTo(W.Status.WithinTolerance));
            Assert.That(result.Value.Value.DifferenceGrams, Is.Zero);
        }

        [Test]
        public void ZeroNetAtLargestTolerance()
        {
            var result = W.Check(Equipped, 101, 100, new[] { ("a", 1L) },
                new[] { ("a", 1L) }, new[] { ("a", long.MaxValue) }, long.MaxValue);
            Assert.That(result.Assessment, Is.EqualTo(W.Status.WithinTolerance));
            Assert.That(result.Value.Value.DifferenceGrams, Is.EqualTo(-long.MaxValue));
        }

        [TestCase(99)]
        [TestCase(101)]
        public void NegativeNet(int before)
        {
            var result = W.Check(Equipped, before, 100, new[] { ("a", 2L) },
                new[] { ("a", 1L) }, new[] { ("x", 1L) }, 0);
            Assert.That(result.Assessment, Is.EqualTo(W.Status.Infeasible));
            Assert.That(result.Value.HasValue, Is.False);
        }

        [TestCase("missing")]
        [TestCase("duplicateType")]
        [TestCase("duplicateLot")]
        [TestCase("blankType")]
        [TestCase("blankLot")]
        [TestCase("nullReturnId")]
        [TestCase("zeroCount")]
        [TestCase("negativeUnit")]
        [TestCase("negativeLot")]
        [TestCase("noLots")]
        [TestCase("nullTypes")]
        [TestCase("nullReturns")]
        [TestCase("nullLots")]
        [TestCase("before")]
        [TestCase("after")]
        [TestCase("tolerance")]
        [TestCase("productOverflow")]
        [TestCase("tareOverflow")]
        [TestCase("lotOverflow")]
        public void InvalidData(string fault)
        {
            var types = new[] { ("a", 2L), ("b", 1L) };
            var returns = new[] { ("a", 1L), ("b", 1L) };
            var lots = new[] { ("x", 1L), ("y", 1L) };
            long before = 105, after = 100, tolerance = 0;
            switch (fault)
            {
                case "missing": returns[0] = ("c", 1); break;
                case "duplicateType": types[1] = ("a", 1); returns[1] = ("a", 1); break;
                case "duplicateLot": lots[1] = lots[0]; break;
                case "blankType": types[0] = returns[0] = (" ", 1); break;
                case "blankLot": lots[0] = ("", 1); break;
                case "nullReturnId": returns[0] = (null, 1); break;
                case "zeroCount": returns[0] = ("a", 0); break;
                case "negativeUnit": types[0] = ("a", -1); break;
                case "negativeLot": lots[0] = ("x", -1); break;
                case "noLots": lots = Array.Empty<(string,long)>(); break;
                case "nullTypes": types = null; break;
                case "nullReturns": returns = null; break;
                case "nullLots": lots = null; break;
                case "before": before = -1; break;
                case "after": after = 0; break;
                case "tolerance": tolerance = -1; break;
                case "productOverflow": returns[0] = ("a", long.MaxValue); break;
                case "tareOverflow": returns[1] = ("b", long.MaxValue); break;
                case "lotOverflow": lots[0] = ("x", long.MaxValue); break;
                default: Assert.Fail(fault); break;
            }
            var result = W.Check(Equipped, before, after, types, returns, lots, tolerance);
            Assert.That(result.Fit, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Assessment, Is.EqualTo(W.Status.InvalidData));
            Assert.That(result.Value.HasValue, Is.False);
        }
    }
}
