using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ClockDialHands;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic dimensions and masses.
    public class B7502Tests
    {
        static readonly Requirement Hour = new Requirement("H", 100, 2);
        static readonly Requirement Minute = new Requirement("M", 200, 3);
        static readonly Hand H = new Hand("h", Role.Hour, "H", 98, 10);
        static readonly Hand M = new Hand("m", Role.Minute, "M", 203, 20);

        [Test]
        public void IncludesBothToleranceEdges()
        {
            var result = Select(Feature.Pallets | Feature.Refrigeration, Hour, Minute, new[] { H, M });
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual(5L, result.Selection.Value.TotalDeviationMm);
            Assert.AreEqual(30L, result.Selection.Value.TotalMassG);
        }

        [Test]
        public void DeviationPrecedesMassThenOrdinalIdRegardlessOfOrder()
        {
            var hands = new[] {
                H, M, new Hand("wrong", Role.Hour, "h", 100, 1),
                new Hand("a", Role.Hour, "H", 101, 50),
                new Hand("Z", Role.Hour, "H", 99, 50),
                new Hand("A", Role.Minute, "M", 200, 40),
                new Hand("B", Role.Minute, "M", 200, 39)
            };
            var original = (Hand[])hands.Clone();
            for (int i = 0; i < 2; i++)
            {
                var pair = Select(Feature.Pallets, Hour, Minute, hands).Selection.Value;
                Assert.AreEqual("Z", pair.Hour.Id);
                Assert.AreEqual("B", pair.Minute.Id);
                Assert.AreEqual(1L, pair.TotalDeviationMm);
                Assert.AreEqual(89L, pair.TotalMassG);
                CollectionAssert.AreEqual(original, hands);
                System.Array.Reverse(original);
                System.Array.Reverse(hands);
            }
        }

        [Test]
        public void NoPartialPair()
        {
            foreach (var list in new[] {
                new Hand[0], new[] { H }, new[] { M },
                new[] { H, new Hand("x", Role.Hour, "M", 200, 1) },
                new[] { H, new Hand("x", Role.Minute, "H", 200, 1) },
                new[] { H, new Hand("x", Role.Minute, "M", 204, 1) },
                new[] { M, new Hand("x", Role.Hour, "H", 97, 1) }
            })
            {
                var result = Select(Feature.Pallets, Hour, Minute, list);
                Assert.AreEqual(Outcome.NoPair, result.Status);
                Assert.IsNull(result.Selection);
            }
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            foreach (Feature? declaration in new Feature?[] { null, (Feature)8, Feature.None, Feature.LooseBulk })
            {
                var result = Select(declaration, default, default, null);
                Assert.AreEqual(declaration == null || declaration == (Feature)8
                    ? Verdict.Unknown : Verdict.Incompatible, result.Fit);
                Assert.IsNull(result.Status);
                Assert.IsNull(result.Selection);
            }
        }

        [Test]
        public void InvalidDataEvenAfterCompletePair()
        {
            void Invalid(Requirement hour, Requirement minute, Hand[] hands)
            {
                var result = Select(Feature.Pallets, hour, minute, hands);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Selection);
            }
            Invalid(Hour, Minute, null);
            Invalid(new Requirement(" ", 1, 0), Minute, new[] { H, M });
            Invalid(Hour, new Requirement("M", 0, 0), new[] { H, M });
            Invalid(new Requirement("H", 1, -1), Minute, new[] { H, M });
            foreach (var bad in new[] {
                new Hand("h", Role.Minute, "M", 200, 1),
                new Hand(" ", Role.Minute, "M", 200, 1),
                new Hand("x", (Role)99, "M", 200, 1),
                new Hand("x", Role.Hour, null, 100, 1),
                new Hand("x", Role.Hour, "H", int.MinValue, 1),
                new Hand("x", Role.Hour, "H", 100, 0)
            }) Invalid(Hour, Minute, new[] { H, M, bad });
        }

        [Test]
        public void ZeroToleranceRequiresExactLength()
        {
            var exact = new Requirement("H", 98, 0);
            Assert.AreEqual(Outcome.Selected, Select(Feature.Pallets, exact, Minute, new[] { H, M }).Status);
            Assert.AreEqual(Outcome.NoPair, Select(Feature.Pallets, new Requirement("H", 99, 0),
                Minute, new[] { H, M }).Status);
        }

        [Test]
        public void TotalsUseWideArithmetic()
        {
            var target = new Requirement("X", 1, int.MaxValue);
            var pair = Select(Feature.Pallets, target, target, new[] {
                new Hand("x", Role.Hour, "X", int.MaxValue, int.MaxValue),
                new Hand("X", Role.Minute, "X", int.MaxValue, int.MaxValue)
            }).Selection.Value;
            Assert.AreEqual(4294967292L, pair.TotalDeviationMm);
            Assert.AreEqual(4294967294L, pair.TotalMassG);
        }
    }
}
