using System;
using Game.Gameplay;
using NUnit.Framework;
using Band = Game.Gameplay.DairyHaulZone.Band;
using Outcome = Game.Gameplay.DairyHaulZone.Outcome;

namespace Game.Tests.EditMode
{
    // Fictional dairy-haul temperatures in tenths of a degree Celsius (WORKING_VALUE).
    public sealed class B8703Tests
    {
        private const CargoFit.Feature Full =
            CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;

        private static readonly Band Unit = new Band("NACZEPA-CHLOD", 20, 80);

        private static Band[] TypicalBatches() => new[]
        {
            new Band("PARTIA-MLEKO", 20, 60),
            new Band("PARTIA-JOGURT", 35, 75),
            new Band("PARTIA-SER", 40, 80)
        };

        [Test]
        public void TypicalIntersectionSelectsNearestSetpoint()
        {
            var batches = TypicalBatches();
            var result = DairyHaulZone.Choose(Full, 28, Unit, batches);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Selected, result.Output.Status);
            Assert.AreEqual(40, result.Output.SetpointTenths);
            Assert.AreEqual(40, result.Output.CommonMinTenths);
            Assert.AreEqual(60, result.Output.CommonMaxTenths);
            Assert.AreEqual("PARTIA-SER", result.Output.LowerId);
            Assert.AreEqual("PARTIA-MLEKO", result.Output.UpperId);

            var inside = DairyHaulZone.Choose(Full, 52, Unit, batches);
            Assert.AreEqual(52, inside.Output.SetpointTenths);

            var above = DairyHaulZone.Choose(Full, 90, Unit, batches);
            Assert.AreEqual(60, above.Output.SetpointTenths);
        }

        [Test]
        public void SharedEndpointIsAllowed()
        {
            var unit = new Band("AGREGAT", 0, 50);
            var batches = new[]
            {
                new Band("MLEKO", 20, 40),
                new Band("SER", 40, 60)
            };

            var result = DairyHaulZone.Choose(Full, 55, unit, batches);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Selected, result.Output.Status);
            Assert.AreEqual(40, result.Output.SetpointTenths);
            Assert.AreEqual(40, result.Output.CommonMinTenths);
            Assert.AreEqual(40, result.Output.CommonMaxTenths);
            Assert.AreEqual("SER", result.Output.LowerId);
            Assert.AreEqual("MLEKO", result.Output.UpperId);

            var miss = DairyHaulZone.Choose(Full, 55, unit, new[]
            {
                new Band("MLEKO", 20, 39),
                new Band("SER", 40, 60)
            });
            Assert.AreEqual(Outcome.Infeasible, miss.Output.Status);
            Assert.IsNull(miss.Output.SetpointTenths);
            Assert.AreEqual(40, miss.Output.CommonMinTenths);
            Assert.AreEqual(39, miss.Output.CommonMaxTenths);
        }

        [Test]
        public void ConflictTiesFollowOrdinalId()
        {
            var unit = new Band("unit", 0, 50);
            var first = DairyHaulZone.Choose(Full, 30, unit, new[]
            {
                new Band("Z", 51, 60),
                new Band("a", 51, 60)
            });
            Assert.AreEqual(Outcome.Infeasible, first.Output.Status);
            Assert.AreEqual("Z", first.Output.LowerId);
            Assert.AreEqual("unit", first.Output.UpperId);

            var swapped = DairyHaulZone.Choose(Full, 30, unit, new[]
            {
                new Band("a", 51, 60),
                new Band("Z", 51, 60)
            });
            Assert.AreEqual("Z", swapped.Output.LowerId);
            Assert.AreEqual(first.Output.CommonMinTenths, swapped.Output.CommonMinTenths);
            Assert.AreEqual(first.Output.CommonMaxTenths, swapped.Output.CommonMaxTenths);
        }

        [Test]
        public void ExtremeTenthsStayDefined()
        {
            var unit = new Band("unit", int.MinValue, int.MaxValue);
            var result = DairyHaulZone.Choose(Full, int.MinValue, unit,
                new[] { new Band("SER", int.MaxValue, int.MaxValue) });
            Assert.AreEqual(Outcome.Selected, result.Output.Status);
            Assert.AreEqual(int.MaxValue, result.Output.SetpointTenths);
            Assert.AreEqual("SER", result.Output.LowerId);
            Assert.AreEqual("SER", result.Output.UpperId);
        }

        [Test]
        public void RejectsInvalidBandsWithoutASetpoint()
        {
            AssertInvalid(DairyHaulZone.Choose(Full, 30, Unit, null));
            AssertInvalid(DairyHaulZone.Choose(Full, 30, Unit, Array.Empty<Band>()));
            AssertInvalid(DairyHaulZone.Choose(Full, 30, new Band(" ", 20, 80), TypicalBatches()));
            AssertInvalid(DairyHaulZone.Choose(Full, 30, new Band("NACZEPA-CHLOD", 80, 20), TypicalBatches()));
            AssertInvalid(DairyHaulZone.Choose(Full, 30, Unit, new[] { default(Band) }));
            AssertInvalid(DairyHaulZone.Choose(Full, 30, Unit, new[] { new Band("PARTIA-SER", 51, 40) }));
            AssertInvalid(DairyHaulZone.Choose(Full, 30, Unit, new[]
            {
                new Band("PARTIA-MLEKO", 20, 60),
                new Band("PARTIA-MLEKO", 35, 75)
            }));
            AssertInvalid(DairyHaulZone.Choose(Full, 30, Unit, new[]
            {
                new Band("NACZEPA-CHLOD", 20, 60)
            }));
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = DairyHaulZone.Choose(null, 28, default, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.Output);

            var unknownBits = DairyHaulZone.Choose((CargoFit.Feature)8, 28, default, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Fit);
            Assert.IsNull(unknownBits.Output);

            var incompatible = DairyHaulZone.Choose(CargoFit.Feature.Pallets, 28, default, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.IsNull(incompatible.Output);

            var refrigerationOnly = DairyHaulZone.Choose(CargoFit.Feature.Refrigeration, 28, Unit, TypicalBatches());
            Assert.AreEqual(CargoFit.Verdict.Incompatible, refrigerationOnly.Fit);
            Assert.IsNull(refrigerationOnly.Output);

            var extra = DairyHaulZone.Choose(Full | CargoFit.Feature.LooseBulk, 28, Unit, TypicalBatches());
            Assert.AreEqual(CargoFit.Verdict.Compatible, extra.Fit);
            Assert.AreEqual(Outcome.Selected, extra.Output.Status);
            Assert.AreEqual(40, extra.Output.SetpointTenths);
        }

        [Test]
        public void RepeatDoesNotMutateInputs()
        {
            var batches = TypicalBatches();
            var original = (Band[])batches.Clone();
            var first = DairyHaulZone.Choose(Full, 28, Unit, batches);
            var second = DairyHaulZone.Choose(Full, 28, Unit, batches);
            Assert.AreEqual(first.Output.SetpointTenths, second.Output.SetpointTenths);
            Assert.AreEqual(first.Output.CommonMinTenths, second.Output.CommonMinTenths);
            Assert.AreEqual(first.Output.CommonMaxTenths, second.Output.CommonMaxTenths);
            Assert.AreEqual(first.Output.LowerId, second.Output.LowerId);
            Assert.AreEqual(first.Output.UpperId, second.Output.UpperId);
            Assert.AreEqual(Unit.Id, "NACZEPA-CHLOD");
            Assert.AreEqual(Unit.MinTenths, 20);
            Assert.AreEqual(Unit.MaxTenths, 80);
            CollectionAssert.AreEqual(original, batches);
            Assert.AreEqual("PARTIA-MLEKO", batches[0].Id);
            Assert.AreEqual(60, batches[0].MaxTenths);
        }

        private static void AssertInvalid(
            (CargoFit.Verdict Fit, DairyHaulZone.Result Output) result)
        {
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.InvalidData, result.Output.Status);
            Assert.IsNull(result.Output.SetpointTenths);
            Assert.IsNull(result.Output.CommonMinTenths);
            Assert.IsNull(result.Output.CommonMaxTenths);
        }
    }
}
