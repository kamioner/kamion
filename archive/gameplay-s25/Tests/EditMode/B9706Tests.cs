using System;
using Game.Gameplay;
using NUnit.Framework;
using Crate = Game.Gameplay.TableTennisCrateMass.Crate;
using CrateMass = Game.Gameplay.TableTennisCrateMass;

namespace Game.Tests.EditMode
{
    // B-9706: fictional Podlasie table tennis tournament crate stack data.
    // All masses and limits are WORKING_VALUE in grams (g).
    public sealed class B9706Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void TypicalStackComputesLoadAboveMarginAndTotalMass()
        {
            var stack = new[]
            {
                new Crate("SKR-STOL-A", 42000L, 35000L),
                new Crate("SKR-SIAT-B", 18000L, 13000L),
                new Crate("SKR-RAK-C", 9000L, 8000L),
                new Crate("SKR-PIL-D", 4000L, 0L)
            };

            var result = CrateMass.Evaluate(Pallets, stack);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(0, result.MissingFeatures.Count);
            Assert.AreEqual(CrateMass.Outcome.Safe, result.Status);
            Assert.IsNotNull(result.Output);

            var report = result.Output;
            Assert.IsTrue(report.AllWithinLimit);
            Assert.AreEqual(0, report.OverloadCount);
            Assert.AreEqual(0, report.Overloads.Count);
            Assert.AreEqual(73000L, report.TotalMassG);
            Assert.AreEqual(4, report.Crates.Count);

            var c0 = report.Crates[0];
            Assert.AreEqual(0, c0.Index);
            Assert.AreEqual("SKR-STOL-A", c0.Id);
            Assert.AreEqual(42000L, c0.OwnMassG);
            Assert.AreEqual(35000L, c0.LimitAboveG);
            Assert.AreEqual(31000L, c0.MassAboveG);
            Assert.AreEqual(4000L, c0.MarginG);
            Assert.AreEqual(0L, c0.ExcessG);
            Assert.IsFalse(c0.IsOverloaded);

            var c1 = report.Crates[1];
            Assert.AreEqual(1, c1.Index);
            Assert.AreEqual("SKR-SIAT-B", c1.Id);
            Assert.AreEqual(18000L, c1.OwnMassG);
            Assert.AreEqual(13000L, c1.LimitAboveG);
            Assert.AreEqual(13000L, c1.MassAboveG);
            Assert.AreEqual(0L, c1.MarginG);
            Assert.AreEqual(0L, c1.ExcessG);
            Assert.IsFalse(c1.IsOverloaded);

            var c2 = report.Crates[2];
            Assert.AreEqual(2, c2.Index);
            Assert.AreEqual("SKR-RAK-C", c2.Id);
            Assert.AreEqual(9000L, c2.OwnMassG);
            Assert.AreEqual(8000L, c2.LimitAboveG);
            Assert.AreEqual(4000L, c2.MassAboveG);
            Assert.AreEqual(4000L, c2.MarginG);
            Assert.AreEqual(0L, c2.ExcessG);
            Assert.IsFalse(c2.IsOverloaded);

            var c3 = report.Crates[3];
            Assert.AreEqual(3, c3.Index);
            Assert.AreEqual("SKR-PIL-D", c3.Id);
            Assert.AreEqual(4000L, c3.OwnMassG);
            Assert.AreEqual(0L, c3.LimitAboveG);
            Assert.AreEqual(0L, c3.MassAboveG);
            Assert.AreEqual(0L, c3.MarginG);
            Assert.AreEqual(0L, c3.ExcessG);
            Assert.IsFalse(c3.IsOverloaded);
        }

        [Test]
        public void BoundaryTopAloneFitsButCombinedLoadOverloadsBottom()
        {
            var bottom = new Crate("SKR-STOL-DOL", 38000L, 20000L);
            var middle = new Crate("SKR-RAK-SR", 12000L, 15000L);
            var top = new Crate("SKR-PIL-GORA", 11000L, 0L);

            Assert.IsTrue(top.MassG <= bottom.LimitAboveG);
            Assert.IsTrue(middle.MassG <= bottom.LimitAboveG);
            Assert.IsTrue(middle.MassG + top.MassG > bottom.LimitAboveG);

            var result = CrateMass.Evaluate(Pallets, new[] { bottom, middle, top });

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(CrateMass.Outcome.Overloaded, result.Status);
            Assert.IsNotNull(result.Output);

            var report = result.Output;
            Assert.IsFalse(report.AllWithinLimit);
            Assert.AreEqual(1, report.OverloadCount);
            Assert.AreEqual(61000L, report.TotalMassG);
            Assert.AreEqual(3, report.Crates.Count);

            var r0 = report.Crates[0];
            Assert.AreEqual(0, r0.Index);
            Assert.AreEqual("SKR-STOL-DOL", r0.Id);
            Assert.AreEqual(23000L, r0.MassAboveG);
            Assert.AreEqual(-3000L, r0.MarginG);
            Assert.AreEqual(3000L, r0.ExcessG);
            Assert.IsTrue(r0.IsOverloaded);

            var r1 = report.Crates[1];
            Assert.AreEqual(1, r1.Index);
            Assert.AreEqual("SKR-RAK-SR", r1.Id);
            Assert.AreEqual(11000L, r1.MassAboveG);
            Assert.AreEqual(4000L, r1.MarginG);
            Assert.AreEqual(0L, r1.ExcessG);
            Assert.IsFalse(r1.IsOverloaded);

            var r2 = report.Crates[2];
            Assert.AreEqual(2, r2.Index);
            Assert.AreEqual("SKR-PIL-GORA", r2.Id);
            Assert.AreEqual(0L, r2.MassAboveG);
            Assert.AreEqual(0L, r2.MarginG);
            Assert.AreEqual(0L, r2.ExcessG);
            Assert.IsFalse(r2.IsOverloaded);

            Assert.AreEqual(1, report.Overloads.Count);
            Assert.AreEqual("SKR-STOL-DOL", report.Overloads[0].Id);
            Assert.AreEqual(3000L, report.Overloads[0].ExcessG);
        }

        [Test]
        public void ReportsAllOverloadsAcrossStackWithoutStoppingAtFirst()
        {
            var stack = new[]
            {
                new Crate("SKR-0", 30000L, 25000L),
                new Crate("SKR-1", 10000L, 30000L),
                new Crate("SKR-2", 12000L, 10000L),
                new Crate("SKR-3", 15000L, 0L)
            };

            var result = CrateMass.Evaluate(Pallets, stack);

            Assert.AreEqual(CrateMass.Outcome.Overloaded, result.Status);
            var report = result.Output;
            Assert.IsNotNull(report);
            Assert.IsFalse(report.AllWithinLimit);
            Assert.AreEqual(2, report.OverloadCount);
            Assert.AreEqual(67000L, report.TotalMassG);

            Assert.AreEqual(37000L, report.Crates[0].MassAboveG);
            Assert.AreEqual(-12000L, report.Crates[0].MarginG);
            Assert.AreEqual(12000L, report.Crates[0].ExcessG);
            Assert.IsTrue(report.Crates[0].IsOverloaded);

            Assert.AreEqual(27000L, report.Crates[1].MassAboveG);
            Assert.AreEqual(3000L, report.Crates[1].MarginG);
            Assert.AreEqual(0L, report.Crates[1].ExcessG);
            Assert.IsFalse(report.Crates[1].IsOverloaded);

            Assert.AreEqual(15000L, report.Crates[2].MassAboveG);
            Assert.AreEqual(-5000L, report.Crates[2].MarginG);
            Assert.AreEqual(5000L, report.Crates[2].ExcessG);
            Assert.IsTrue(report.Crates[2].IsOverloaded);

            Assert.AreEqual(0L, report.Crates[3].MassAboveG);
            Assert.AreEqual(0L, report.Crates[3].MarginG);
            Assert.IsFalse(report.Crates[3].IsOverloaded);

            Assert.AreEqual(2, report.Overloads.Count);
            Assert.AreEqual(0, report.Overloads[0].Index);
            Assert.AreEqual("SKR-0", report.Overloads[0].Id);
            Assert.AreEqual(12000L, report.Overloads[0].ExcessG);
            Assert.AreEqual(2, report.Overloads[1].Index);
            Assert.AreEqual("SKR-2", report.Overloads[1].Id);
            Assert.AreEqual(5000L, report.Overloads[1].ExcessG);
        }

        [Test]
        public void OwnMassExceedingOwnLimitDoesNotCauseOverload()
        {
            var solo = CrateMass.Evaluate(Pallets, new[] { new Crate("SKR-SOLO", 50000L, 1000L) });
            Assert.AreEqual(CrateMass.Outcome.Safe, solo.Status);
            Assert.AreEqual(50000L, solo.Output.TotalMassG);
            Assert.AreEqual(0L, solo.Output.Crates[0].MassAboveG);
            Assert.AreEqual(1000L, solo.Output.Crates[0].MarginG);
            Assert.AreEqual(0L, solo.Output.Crates[0].ExcessG);
            Assert.IsFalse(solo.Output.Crates[0].IsOverloaded);

            var pair = CrateMass.Evaluate(Pallets, new[]
            {
                new Crate("SKR-BASE", 50000L, 10000L),
                new Crate("SKR-CAP", 10000L, 0L)
            });
            Assert.AreEqual(CrateMass.Outcome.Safe, pair.Status);
            Assert.AreEqual(60000L, pair.Output.TotalMassG);
            Assert.AreEqual(10000L, pair.Output.Crates[0].MassAboveG);
            Assert.AreEqual(0L, pair.Output.Crates[0].MarginG);
            Assert.AreEqual(0L, pair.Output.Crates[0].ExcessG);
            Assert.IsFalse(pair.Output.Crates[0].IsOverloaded);
            Assert.AreEqual(0L, pair.Output.Crates[1].MassAboveG);
            Assert.AreEqual(0L, pair.Output.Crates[1].MarginG);
            Assert.IsFalse(pair.Output.Crates[1].IsOverloaded);
        }

        [Test]
        public void CargoFitVerdictsRunBeforeValidation()
        {
            var unknownNull = CrateMass.Evaluate(null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Verdict);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);
            Assert.AreEqual(CrateMass.Outcome.FitBlocked, unknownNull.Status);
            Assert.IsNull(unknownNull.Output);

            var unknownBits = CrateMass.Evaluate((CargoFit.Feature)8, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Verdict);
            Assert.AreEqual(0, unknownBits.MissingFeatures.Count);
            Assert.AreEqual(CrateMass.Outcome.FitBlocked, unknownBits.Status);
            Assert.IsNull(unknownBits.Output);

            var incompatibleNone = CrateMass.Evaluate(CargoFit.Feature.None, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleNone.Verdict);
            CollectionAssert.AreEqual(new[] { Pallets }, incompatibleNone.MissingFeatures);
            Assert.AreEqual(CrateMass.Outcome.FitBlocked, incompatibleNone.Status);
            Assert.IsNull(incompatibleNone.Output);

            var incompatibleRefrig = CrateMass.Evaluate(CargoFit.Feature.Refrigeration, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleRefrig.Verdict);
            CollectionAssert.AreEqual(new[] { Pallets }, incompatibleRefrig.MissingFeatures);
            Assert.AreEqual(CrateMass.Outcome.FitBlocked, incompatibleRefrig.Status);
            Assert.IsNull(incompatibleRefrig.Output);

            var incompatibleBulk = CrateMass.Evaluate(CargoFit.Feature.LooseBulk, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleBulk.Verdict);
            CollectionAssert.AreEqual(new[] { Pallets }, incompatibleBulk.MissingFeatures);
            Assert.AreEqual(CrateMass.Outcome.FitBlocked, incompatibleBulk.Status);
            Assert.IsNull(incompatibleBulk.Output);

            var compatibleExtra = CrateMass.Evaluate(
                Pallets | CargoFit.Feature.Refrigeration,
                new[] { new Crate("SKR-1", 1000L, 1000L) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.Verdict);
            Assert.AreEqual(0, compatibleExtra.MissingFeatures.Count);
            Assert.AreEqual(CrateMass.Outcome.Safe, compatibleExtra.Status);
            Assert.IsNotNull(compatibleExtra.Output);
        }

        [Test]
        public void RejectsInvalidIdsRangesEmptyAndOverflows()
        {
            Assert.AreEqual(CrateMass.Outcome.InvalidData, CrateMass.Evaluate(Pallets, null).Status);
            Assert.IsNull(CrateMass.Evaluate(Pallets, null).Output);
            Assert.AreEqual(CrateMass.Outcome.InvalidData, CrateMass.Evaluate(Pallets, Array.Empty<Crate>()).Status);
            Assert.AreEqual(CrateMass.Outcome.InvalidData, CrateMass.Evaluate(Pallets, new[] { default(Crate) }).Status);

            Assert.AreEqual(CrateMass.Outcome.InvalidData, CrateMass.Evaluate(Pallets, new[] { new Crate("", 1000L, 0L) }).Status);
            Assert.AreEqual(CrateMass.Outcome.InvalidData, CrateMass.Evaluate(Pallets, new[] { new Crate("   ", 1000L, 0L) }).Status);
            Assert.AreEqual(CrateMass.Outcome.InvalidData, CrateMass.Evaluate(Pallets, new[] { new Crate(" SKR-1", 1000L, 0L) }).Status);
            Assert.AreEqual(CrateMass.Outcome.InvalidData, CrateMass.Evaluate(Pallets, new[] { new Crate("SKR-1 ", 1000L, 0L) }).Status);

            Assert.AreEqual(CrateMass.Outcome.InvalidData, CrateMass.Evaluate(Pallets, new[]
            {
                new Crate("SKR-1", 1000L, 5000L),
                new Crate("SKR-1", 2000L, 0L)
            }).Status);

            var caseDistinct = CrateMass.Evaluate(Pallets, new[]
            {
                new Crate("SKR-1", 1000L, 5000L),
                new Crate("skr-1", 2000L, 0L)
            });
            Assert.AreEqual(CrateMass.Outcome.Safe, caseDistinct.Status);

            Assert.AreEqual(CrateMass.Outcome.InvalidData, CrateMass.Evaluate(Pallets, new[] { new Crate("SKR-ZERO", 0L, 100L) }).Status);
            Assert.AreEqual(CrateMass.Outcome.InvalidData, CrateMass.Evaluate(Pallets, new[] { new Crate("SKR-NEG", -1L, 100L) }).Status);
            Assert.AreEqual(CrateMass.Outcome.InvalidData, CrateMass.Evaluate(Pallets, new[] { new Crate("SKR-LIM", 100L, -1L) }).Status);

            // Total mass overflow (long.MaxValue + 1)
            Assert.AreEqual(CrateMass.Outcome.InvalidData, CrateMass.Evaluate(Pallets, new[]
            {
                new Crate("BOT", 1L, 0L),
                new Crate("TOP", long.MaxValue, 0L)
            }).Status);

            // Single crate at Int64 upper bound is valid
            var maxSolo = CrateMass.Evaluate(Pallets, new[]
            {
                new Crate("MAX-SOLO", long.MaxValue, long.MaxValue)
            });
            Assert.AreEqual(CrateMass.Outcome.Safe, maxSolo.Status);
            Assert.AreEqual(long.MaxValue, maxSolo.Output.TotalMassG);
            Assert.AreEqual(0L, maxSolo.Output.Crates[0].MassAboveG);
            Assert.AreEqual(long.MaxValue, maxSolo.Output.Crates[0].MarginG);

            // Extreme signed negative margin fits in Int64 without underflow
            var maxOverload = CrateMass.Evaluate(Pallets, new[]
            {
                new Crate("BOT", 1L, 0L),
                new Crate("TOP", long.MaxValue - 1L, 0L)
            });
            Assert.AreEqual(CrateMass.Outcome.Overloaded, maxOverload.Status);
            Assert.AreEqual(long.MaxValue, maxOverload.Output.TotalMassG);
            Assert.AreEqual(long.MaxValue - 1L, maxOverload.Output.Crates[0].MassAboveG);
            Assert.AreEqual(-(long.MaxValue - 1L), maxOverload.Output.Crates[0].MarginG);
            Assert.AreEqual(long.MaxValue - 1L, maxOverload.Output.Crates[0].ExcessG);
        }

        [Test]
        public void InvalidCrateAtBottomStillRejectsEvenWhenUpperCrateOverloads()
        {
            var badId = CrateMass.Evaluate(Pallets, new[]
            {
                new Crate("BAD-ID ", 1000L, 500L),
                new Crate("MID", 5000L, 1000L),
                new Crate("TOP", 2000L, 0L)
            });
            Assert.AreEqual(CrateMass.Outcome.InvalidData, badId.Status);
            Assert.IsNull(badId.Output);

            var badMass = CrateMass.Evaluate(Pallets, new[]
            {
                new Crate("BAD-MASS", 0L, 500L),
                new Crate("MID", 5000L, 1000L),
                new Crate("TOP", 2000L, 0L)
            });
            Assert.AreEqual(CrateMass.Outcome.InvalidData, badMass.Status);
            Assert.IsNull(badMass.Output);

            var badLimit = CrateMass.Evaluate(Pallets, new[]
            {
                new Crate("BAD-LIM", 1000L, -10L),
                new Crate("MID", 5000L, 1000L),
                new Crate("TOP", 2000L, 0L)
            });
            Assert.AreEqual(CrateMass.Outcome.InvalidData, badLimit.Status);
            Assert.IsNull(badLimit.Output);
        }

        [Test]
        public void RepeatedCallsAreDeterministicAndDoNotMutateInput()
        {
            var stack = new[]
            {
                new Crate("SKR-BOT", 35000L, 18000L),
                new Crate("SKR-MID", 10000L, 12000L),
                new Crate("SKR-TOP", 9000L, 0L)
            };
            var snapshot = (Crate[])stack.Clone();

            var first = CrateMass.Evaluate(Pallets, stack);
            var second = CrateMass.Evaluate(Pallets, stack);

            Assert.AreEqual(first.Verdict, second.Verdict);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Output.TotalMassG, second.Output.TotalMassG);
            Assert.AreEqual(first.Output.OverloadCount, second.Output.OverloadCount);
            Assert.AreEqual(first.Output.AllWithinLimit, second.Output.AllWithinLimit);
            Assert.AreEqual(first.Output.Crates.Count, second.Output.Crates.Count);

            for (int i = 0; i < first.Output.Crates.Count; i++)
            {
                var a = first.Output.Crates[i];
                var b = second.Output.Crates[i];
                Assert.AreEqual(a.Index, b.Index);
                Assert.AreEqual(a.Id, b.Id);
                Assert.AreEqual(a.OwnMassG, b.OwnMassG);
                Assert.AreEqual(a.LimitAboveG, b.LimitAboveG);
                Assert.AreEqual(a.MassAboveG, b.MassAboveG);
                Assert.AreEqual(a.MarginG, b.MarginG);
                Assert.AreEqual(a.ExcessG, b.ExcessG);
                Assert.AreEqual(a.IsOverloaded, b.IsOverloaded);
            }

            Assert.AreEqual(first.Output.Overloads.Count, second.Output.Overloads.Count);
            for (int i = 0; i < first.Output.Overloads.Count; i++)
            {
                Assert.AreEqual(first.Output.Overloads[i].Id, second.Output.Overloads[i].Id);
                Assert.AreEqual(first.Output.Overloads[i].ExcessG, second.Output.Overloads[i].ExcessG);
            }

            CollectionAssert.AreEqual(snapshot, stack);
        }
    }
}
