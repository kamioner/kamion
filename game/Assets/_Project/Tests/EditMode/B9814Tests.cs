using System;
using Game.Gameplay;
using NUnit.Framework;
using NetBond = Game.Gameplay.VolleyballNetBond.NetBond;
using NetSettlement = Game.Gameplay.VolleyballNetBond.NetSettlement;
using ReturnEvent = Game.Gameplay.VolleyballNetBond.ReturnEvent;
using Status = Game.Gameplay.VolleyballNetBond.Status;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie volleyball tournament bond ledger (WORKING_VALUE).
    // Time in continuous whole simulation minutes, amounts in grosze.
    public sealed class B9814Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static NetBond[] TypicalManifest() => new[]
        {
            new NetBond("N-3", 20000L),
            new NetBond("N-1", 50000L),
            new NetBond("N-4", 10000L),
            new NetBond("N-2", 30000L)
        };

        private static ReturnEvent[] TypicalReturns() => new[]
        {
            new ReturnEvent("N-2", 100L, 0L),
            new ReturnEvent("N-4", 700L, 999L),   // after settlement: validated, not applied
            new ReturnEvent("N-3", 300L, 7000L),
            new ReturnEvent("N-1", 600L, 12000L)   // exactly at the settlement minute: counts
        };

        [Test]
        public void TypicalTournamentSettlesReleasedAndRetainedBondsExactly()
        {
            var result = VolleyballNetBond.Evaluate(Pallets, TypicalManifest(), TypicalReturns(), 600L);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Settled, result.State);
            Assert.IsTrue(result.HasSettlement);
            Assert.AreEqual(0, result.MissingFeatures.Count);
            Assert.AreEqual(600L, result.SettlementMinute);
            Assert.AreEqual(4L, result.TotalNets);
            Assert.AreEqual(3L, result.ReturnedNets);
            Assert.AreEqual(110000L, result.TotalBondGrosz);
            Assert.AreEqual(19000L, result.TotalDamageGrosz);
            Assert.AreEqual(19000L, result.TotalDeductionGrosz);
            Assert.AreEqual(81000L, result.TotalReleasedGrosz);
            Assert.AreEqual(29000L, result.TotalRetainedGrosz);
            Assert.IsTrue(result.SumConserved);
            Assert.AreEqual(result.TotalBondGrosz,
                result.TotalReleasedGrosz + result.TotalRetainedGrosz);

            Assert.AreEqual(4, result.Nets.Count);

            NetSettlement n1 = result.Nets[0];
            Assert.AreEqual("N-1", n1.NetId);
            Assert.AreEqual(50000L, n1.BondGrosz);
            Assert.IsTrue(n1.Returned);
            Assert.AreEqual(600L, n1.ReturnMinute);
            Assert.AreEqual(12000L, n1.DamageGrosz);
            Assert.AreEqual(12000L, n1.DeductionGrosz);
            Assert.AreEqual(38000L, n1.ReleasedGrosz);
            Assert.AreEqual(12000L, n1.RetainedGrosz);
            Assert.IsTrue(n1.SumConserved);

            NetSettlement n2 = result.Nets[1];
            Assert.AreEqual("N-2", n2.NetId);
            Assert.IsTrue(n2.Returned);
            Assert.AreEqual(100L, n2.ReturnMinute);
            Assert.AreEqual(0L, n2.DamageGrosz);
            Assert.AreEqual(0L, n2.DeductionGrosz);
            Assert.AreEqual(30000L, n2.ReleasedGrosz);
            Assert.AreEqual(0L, n2.RetainedGrosz);
            Assert.IsTrue(n2.SumConserved);

            NetSettlement n3 = result.Nets[2];
            Assert.AreEqual("N-3", n3.NetId);
            Assert.IsTrue(n3.Returned);
            Assert.AreEqual(300L, n3.ReturnMinute);
            Assert.AreEqual(7000L, n3.DamageGrosz);
            Assert.AreEqual(7000L, n3.DeductionGrosz);
            Assert.AreEqual(13000L, n3.ReleasedGrosz);
            Assert.AreEqual(7000L, n3.RetainedGrosz);
            Assert.IsTrue(n3.SumConserved);

            NetSettlement n4 = result.Nets[3];
            Assert.AreEqual("N-4", n4.NetId);
            Assert.IsFalse(n4.Returned);
            Assert.IsNull(n4.ReturnMinute);
            Assert.AreEqual(0L, n4.DamageGrosz);
            Assert.AreEqual(0L, n4.DeductionGrosz);
            Assert.AreEqual(0L, n4.ReleasedGrosz);
            Assert.AreEqual(10000L, n4.RetainedGrosz);
            Assert.IsTrue(n4.SumConserved);

            CollectionAssert.AreEqual(new[] { "N-4" }, result.UnreturnedNetIds);
        }

        [Test]
        public void BoundaryDamageCostExceedingOneNetBondIsCappedAtTheBond()
        {
            var manifest = new[] { new NetBond("N-1", 10000L) };

            var over = VolleyballNetBond.Evaluate(
                Pallets, manifest, new[] { new ReturnEvent("N-1", 50L, 25000L) }, 100L);
            Assert.AreEqual(Status.Settled, over.State);
            Assert.AreEqual(25000L, over.TotalDamageGrosz);
            Assert.AreEqual(10000L, over.TotalDeductionGrosz); // capped at the bond
            Assert.AreEqual(0L, over.TotalReleasedGrosz);
            Assert.AreEqual(10000L, over.TotalRetainedGrosz);
            Assert.IsTrue(over.SumConserved);
            Assert.AreEqual(10000L, over.Nets[0].DeductionGrosz);
            Assert.AreEqual(0L, over.Nets[0].ReleasedGrosz);
            Assert.AreEqual(10000L, over.Nets[0].RetainedGrosz);

            var equal = VolleyballNetBond.Evaluate(
                Pallets, manifest, new[] { new ReturnEvent("N-1", 100L, 10000L) }, 100L);
            Assert.AreEqual(Status.Settled, equal.State);
            Assert.AreEqual(10000L, equal.TotalDeductionGrosz);
            Assert.AreEqual(0L, equal.TotalReleasedGrosz);
            Assert.AreEqual(10000L, equal.TotalRetainedGrosz);
            Assert.IsTrue(equal.SumConserved);

            var under = VolleyballNetBond.Evaluate(
                Pallets, manifest, new[] { new ReturnEvent("N-1", 0L, 9999L) }, 100L);
            Assert.AreEqual(Status.Settled, under.State);
            Assert.AreEqual(9999L, under.TotalDeductionGrosz);
            Assert.AreEqual(1L, under.TotalReleasedGrosz);
            Assert.AreEqual(9999L, under.TotalRetainedGrosz);
            Assert.IsTrue(under.SumConserved);
        }

        [Test]
        public void EmptyManifestSettlesToZeroAndConserves()
        {
            var result = VolleyballNetBond.Evaluate(
                Pallets, new NetBond[0], new ReturnEvent[0], 0L);

            Assert.AreEqual(Status.Settled, result.State);
            Assert.AreEqual(0L, result.TotalNets);
            Assert.AreEqual(0L, result.ReturnedNets);
            Assert.AreEqual(0L, result.TotalBondGrosz);
            Assert.AreEqual(0L, result.TotalReleasedGrosz);
            Assert.AreEqual(0L, result.TotalRetainedGrosz);
            Assert.IsTrue(result.SumConserved);
            Assert.AreEqual(0, result.Nets.Count);
            Assert.AreEqual(0, result.UnreturnedNetIds.Count);
        }

        [Test]
        public void RejectsInvalidIdentifiersReferencesRangesOverflowAndRepeatedReturn()
        {
            var manifest = TypicalManifest();
            var returns = TypicalReturns();

            Assert.AreEqual(Status.InvalidData,
                VolleyballNetBond.Evaluate(Pallets, null, returns, 600L).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballNetBond.Evaluate(Pallets, manifest, null, 600L).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballNetBond.Evaluate(Pallets, manifest, returns, -1L).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballNetBond.Evaluate(Pallets,
                    new[] { new NetBond(" ", 1000L) }, returns, 600L).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballNetBond.Evaluate(Pallets,
                    new[] { new NetBond("N-1 ", 1000L) }, returns, 600L).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballNetBond.Evaluate(Pallets,
                    new[] { new NetBond("N-1", -1L) }, returns, 600L).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballNetBond.Evaluate(Pallets,
                    new[] { new NetBond("N-1", 1000L), new NetBond("N-1", 2000L) },
                    returns, 600L).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballNetBond.Evaluate(Pallets, manifest,
                    new[] { new ReturnEvent("ghost", 10L, 0L) }, 600L).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballNetBond.Evaluate(Pallets, manifest,
                    new[] { new ReturnEvent("N-1", -5L, 0L) }, 600L).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballNetBond.Evaluate(Pallets, manifest,
                    new[] { new ReturnEvent("N-1", 10L, -1L) }, 600L).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballNetBond.Evaluate(Pallets, manifest,
                    new[] { new ReturnEvent(" N-1", 10L, 0L) }, 600L).State);
            // Repeated in-window return of the same net is rejected, in any input order.
            Assert.AreEqual(Status.InvalidData,
                VolleyballNetBond.Evaluate(Pallets, manifest,
                    new[]
                    {
                        new ReturnEvent("N-1", 100L, 5000L),
                        new ReturnEvent("N-1", 100L, 9000L)
                    }, 600L).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballNetBond.Evaluate(Pallets, manifest,
                    new[]
                    {
                        new ReturnEvent("N-1", 100L, 9000L),
                        new ReturnEvent("N-1", 200L, 5000L)
                    }, 600L).State);
            // Bond total overflow.
            Assert.AreEqual(Status.InvalidData,
                VolleyballNetBond.Evaluate(Pallets,
                    new[] { new NetBond("a", long.MaxValue), new NetBond("b", 1L) },
                    new ReturnEvent[0], 600L).State);
            // In-window damage total overflow.
            Assert.AreEqual(Status.InvalidData,
                VolleyballNetBond.Evaluate(Pallets,
                    new[] { new NetBond("a", long.MaxValue), new NetBond("b", long.MaxValue) },
                    new[]
                    {
                        new ReturnEvent("a", 1L, long.MaxValue),
                        new ReturnEvent("b", 2L, long.MaxValue)
                    }, 600L).State);
            // A single maximal bond with maximal damage does not overflow: capped at the bond.
            var maxed = VolleyballNetBond.Evaluate(Pallets,
                new[] { new NetBond("a", long.MaxValue) },
                new[] { new ReturnEvent("a", 1L, long.MaxValue) }, 600L);
            Assert.AreEqual(Status.Settled, maxed.State);
            Assert.AreEqual(long.MaxValue, maxed.TotalDeductionGrosz);
            Assert.AreEqual(0L, maxed.TotalReleasedGrosz);
            Assert.AreEqual(long.MaxValue, maxed.TotalRetainedGrosz);
            Assert.IsTrue(maxed.SumConserved);

            Assert.IsFalse(VolleyballNetBond.Evaluate(Pallets, null, returns, 600L).HasSettlement);
        }

        [Test]
        public void CargoFitVerdictsGateSettlement()
        {
            var unknown = VolleyballNetBond.Evaluate(null, null, null, 600L);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(Status.Unknown, unknown.State);
            Assert.IsFalse(unknown.HasSettlement);
            Assert.AreEqual(0, unknown.Nets.Count);
            Assert.AreEqual(0, unknown.MissingFeatures.Count);

            var unknownBits = VolleyballNetBond.Evaluate(
                (CargoFit.Feature)8, TypicalManifest(), TypicalReturns(), 600L);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Verdict);
            Assert.AreEqual(Status.Unknown, unknownBits.State);
            Assert.IsFalse(unknownBits.HasSettlement);

            var none = VolleyballNetBond.Evaluate(
                CargoFit.Feature.None, TypicalManifest(), TypicalReturns(), 600L);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, none.Verdict);
            Assert.AreEqual(Status.Incompatible, none.State);
            Assert.IsFalse(none.HasSettlement);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, none.MissingFeatures);

            var wrongFeature = VolleyballNetBond.Evaluate(
                CargoFit.Feature.Refrigeration, TypicalManifest(), TypicalReturns(), 600L);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, wrongFeature.Verdict);
            Assert.AreEqual(Status.Incompatible, wrongFeature.State);
            Assert.IsFalse(wrongFeature.HasSettlement);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, wrongFeature.MissingFeatures);

            var compatibleExtra = VolleyballNetBond.Evaluate(
                Pallets | CargoFit.Feature.LooseBulk,
                TypicalManifest(), TypicalReturns(), 600L);
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.Verdict);
            Assert.AreEqual(Status.Settled, compatibleExtra.State);
            Assert.AreEqual(81000L, compatibleExtra.TotalReleasedGrosz);
            Assert.AreEqual(29000L, compatibleExtra.TotalRetainedGrosz);
        }

        [Test]
        public void RepeatsWithoutMutatingInputAndUsesOrdinalOrder()
        {
            var manifest = TypicalManifest();
            var returns = TypicalReturns();
            var originalManifest = (NetBond[])manifest.Clone();
            var originalReturns = (ReturnEvent[])returns.Clone();

            var first = VolleyballNetBond.Evaluate(Pallets, manifest, returns, 600L);
            var second = VolleyballNetBond.Evaluate(Pallets, manifest, returns, 600L);

            var revManifest = (NetBond[])manifest.Clone();
            var revReturns = (ReturnEvent[])returns.Clone();
            Array.Reverse(revManifest);
            Array.Reverse(revReturns);
            var third = VolleyballNetBond.Evaluate(Pallets, revManifest, revReturns, 600L);

            Assert.AreEqual(first.State, second.State);
            Assert.AreEqual(first.TotalReleasedGrosz, second.TotalReleasedGrosz);
            Assert.AreEqual(first.TotalRetainedGrosz, second.TotalRetainedGrosz);
            CollectionAssert.AreEqual(first.Nets, second.Nets);
            CollectionAssert.AreEqual(first.Nets, third.Nets);
            CollectionAssert.AreEqual(first.UnreturnedNetIds, third.UnreturnedNetIds);
            CollectionAssert.AreEqual(originalManifest, manifest);
            CollectionAssert.AreEqual(originalReturns, returns);

            // Ordinal tie-break in output: "N-1" < "n-1".
            var ordinal = VolleyballNetBond.Evaluate(
                Pallets,
                new[] { new NetBond("n-1", 1000L), new NetBond("N-1", 2000L) },
                new ReturnEvent[0], 10L);
            Assert.AreEqual("N-1", ordinal.Nets[0].NetId);
            Assert.AreEqual("n-1", ordinal.Nets[1].NetId);
            CollectionAssert.AreEqual(new[] { "N-1", "n-1" }, ordinal.UnreturnedNetIds);
        }
    }
}
