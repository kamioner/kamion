using System;
using Game.Gameplay;
using NUnit.Framework;
using T = Game.Gameplay.TableTennisRearAccess;
using Hall = Game.Gameplay.TableTennisRearAccess.Hall;
using Stand = Game.Gameplay.TableTennisRearAccess.Stand;
using Row = Game.Gameplay.TableTennisRearAccess.Row;
using Pallet = Game.Gameplay.TableTennisRearAccess.Pallet;
using Delivery = Game.Gameplay.TableTennisRearAccess.Delivery;

namespace Game.Tests.EditMode
{
    // B-9709: fictional scenario data, all masses WORKING_VALUE (grams).
    public sealed class B9709Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Hall[] TypicalHalls() => new[]
        {
            new Hall("H-A",
                new Stand("S1",
                    new Row("R1",
                        new Pallet("P1", 1000), new Pallet("P2", 2000),
                        new Pallet("P3", 3000), new Pallet("P4", 4000)),
                    new Row("R2",
                        new Pallet("P5", 500), new Pallet("P6", 1500))),
                new Stand("S2",
                    new Row("R1",
                        new Pallet("Q1", 100), new Pallet("Q2", 200)))),
            new Hall("H-B",
                new Stand("S3",
                    new Row("R1",
                        new Pallet("T1", 50), new Pallet("T2", 60), new Pallet("T3", 70))))
        };

        private static Delivery[] TypicalDeliveries() => new[]
        {
            new Delivery("P4"), new Delivery("Q2"), new Delivery("P2"), new Delivery("T3")
        };

        [Test]
        public void PlansTypicalScenarioExactly()
        {
            var (fit, status, result) = T.Plan(Pallets, TypicalHalls(), TypicalDeliveries());
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(T.Outcome.Planned, status);
            Assert.IsNotNull(result);

            // Stands with deliveries, in hall order then stand order.
            Assert.AreEqual(3, result.Stands.Count);

            var s1 = result.Stands[0];
            Assert.AreEqual("H-A", s1.HallId);
            Assert.AreEqual("S1", s1.StandId);
            // Deliveries keep the event order.
            CollectionAssert.AreEqual(new[] { "P4", "P2" }, s1.DeliverIds);
            // P2 is delivered, so it is not a temporary removal; P1 and P3 share
            // event 0 and tie-break by ordinal ID.
            CollectionAssert.AreEqual(new[] { "P1", "P3" }, s1.RemoveIds);
            CollectionAssert.AreEqual(new[] { "P1", "P3" }, s1.RestoreIds);
            Assert.AreEqual(4000L, s1.RemoveMassG);

            var s2 = result.Stands[1];
            Assert.AreEqual("H-A", s2.HallId);
            Assert.AreEqual("S2", s2.StandId);
            CollectionAssert.AreEqual(new[] { "Q2" }, s2.DeliverIds);
            CollectionAssert.AreEqual(new[] { "Q1" }, s2.RemoveIds);
            CollectionAssert.AreEqual(new[] { "Q1" }, s2.RestoreIds);
            Assert.AreEqual(100L, s2.RemoveMassG);

            var s3 = result.Stands[2];
            Assert.AreEqual("H-B", s3.HallId);
            Assert.AreEqual("S3", s3.StandId);
            CollectionAssert.AreEqual(new[] { "T3" }, s3.DeliverIds);
            CollectionAssert.AreEqual(new[] { "T1", "T2" }, s3.RemoveIds);
            CollectionAssert.AreEqual(new[] { "T1", "T2" }, s3.RestoreIds);
            Assert.AreEqual(110L, s3.RemoveMassG);
        }

        [Test]
        public void SharedObstacleIsCountedOncePerStand()
        {
            // Boundary: two deliveries at one stand share the same obstacle X,
            // and the shallower delivery A is itself a blocker of B.
            var halls = new[]
            {
                new Hall("H1",
                    new Stand("SX",
                        new Row("R", new Pallet("X", 10), new Pallet("A", 20), new Pallet("B", 30))))
            };
            var deliveries = new[] { new Delivery("B"), new Delivery("A") };

            var (fit, status, result) = T.Plan(Pallets, halls, deliveries);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(T.Outcome.Planned, status);
            Assert.AreEqual(1, result.Stands.Count);

            var plan = result.Stands[0];
            CollectionAssert.AreEqual(new[] { "B", "A" }, plan.DeliverIds);
            // X blocks both deliveries but is listed once; A is delivered, not temporary.
            CollectionAssert.AreEqual(new[] { "X" }, plan.RemoveIds);
            CollectionAssert.AreEqual(new[] { "X" }, plan.RestoreIds);
            Assert.AreEqual(10L, plan.RemoveMassG);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var halls = TypicalHalls();
            var deliveries = TypicalDeliveries();

            Assert.AreEqual(T.Outcome.InvalidData, T.Plan(Pallets, null, deliveries).Status);
            Assert.AreEqual(T.Outcome.InvalidData, T.Plan(Pallets, halls, null).Status);
            Assert.IsNull(T.Plan(Pallets, null, deliveries).Result);
            Assert.AreEqual(CargoFit.Verdict.Compatible, T.Plan(Pallets, null, deliveries).Fit);

            Assert.AreEqual(T.Outcome.InvalidData, T.Plan(Pallets,
                new[] { new Hall(" ", new Stand("S", new Row("R", new Pallet("A", 1)))) }, deliveries).Status);
            Assert.AreEqual(T.Outcome.InvalidData, T.Plan(Pallets,
                new[] { new Hall("H", new Stand("S", new Row("R", new Pallet("A", 1)))),
                         new Hall("H", new Stand("S2", new Row("R", new Pallet("B", 1)))) }, deliveries).Status);
            Assert.AreEqual(T.Outcome.InvalidData, T.Plan(Pallets,
                new[] { new Hall("H", (Stand[])null) }, deliveries).Status);
            Assert.AreEqual(T.Outcome.InvalidData, T.Plan(Pallets,
                new[] { new Hall("H", new Stand(" ", new Row("R", new Pallet("A", 1)))) }, deliveries).Status);
            Assert.AreEqual(T.Outcome.InvalidData, T.Plan(Pallets,
                new[] { new Hall("H", new Stand("S", new Row("R", new Pallet("A", 1))),
                                     new Stand("S", new Row("R", new Pallet("B", 1)))) }, deliveries).Status);
            Assert.AreEqual(T.Outcome.InvalidData, T.Plan(Pallets,
                new[] { new Hall("H", new Stand("S", (Row[])null)) }, deliveries).Status);
            Assert.AreEqual(T.Outcome.InvalidData, T.Plan(Pallets,
                new[] { new Hall("H", new Stand("S", new Row(" ", new Pallet("A", 1)))) }, deliveries).Status);
            Assert.AreEqual(T.Outcome.InvalidData, T.Plan(Pallets,
                new[] { new Hall("H", new Stand("S", new Row("R", new Pallet("A", 1)), new Row("R", new Pallet("B", 1)))) },
                deliveries).Status);
            Assert.AreEqual(T.Outcome.InvalidData, T.Plan(Pallets,
                new[] { new Hall("H", new Stand("S", new Row("R", (Pallet[])null))) }, deliveries).Status);
            Assert.AreEqual(T.Outcome.InvalidData, T.Plan(Pallets,
                new[] { new Hall("H", new Stand("S", new Row("R", new Pallet(" ", 1)))) }, deliveries).Status);
            // Duplicate pallet IDs are invalid even across stands.
            Assert.AreEqual(T.Outcome.InvalidData, T.Plan(Pallets,
                new[] { new Hall("H", new Stand("S1", new Row("R", new Pallet("A", 1))),
                                     new Stand("S2", new Row("R", new Pallet("A", 2)))) }, deliveries).Status);
            Assert.AreEqual(T.Outcome.InvalidData, T.Plan(Pallets,
                new[] { new Hall("H", new Stand("S", new Row("R", new Pallet("A", -1)))) }, deliveries).Status);
            Assert.AreEqual(T.Outcome.InvalidData, T.Plan(Pallets, halls,
                new[] { new Delivery(" ") }).Status);
        }

        [Test]
        public void RejectsOverflowOfMassTotals()
        {
            var halls = new[]
            {
                new Hall("H",
                    new Stand("S",
                        new Row("R1", new Pallet("A", long.MaxValue)),
                        new Row("R2", new Pallet("B", 1))))
            };
            Assert.AreEqual(T.Outcome.InvalidData, T.Plan(Pallets, halls, new[] { new Delivery("A") }).Status);
        }

        [Test]
        public void GatePrecedesValidationAndCoversThreeVerdicts()
        {
            var unknown = T.Plan(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(T.Outcome.FitBlocked, unknown.Status);
            Assert.IsNull(unknown.Result);

            var unknownBits = T.Plan((CargoFit.Feature)8, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Fit);
            Assert.AreEqual(T.Outcome.FitBlocked, unknownBits.Status);
            Assert.IsNull(unknownBits.Result);

            var incompatible = T.Plan(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(T.Outcome.FitBlocked, incompatible.Status);
            Assert.IsNull(incompatible.Result);

            var compatible = T.Plan(Pallets, TypicalHalls(), TypicalDeliveries());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.Fit);
            Assert.AreEqual(T.Outcome.Planned, compatible.Status);
            Assert.IsNotNull(compatible.Result);
        }

        [Test]
        public void DistinguishesNoSolutionFromInvalidData()
        {
            var halls = TypicalHalls();

            // Well-formed but the referenced pallet does not exist: infeasible.
            var unknown = T.Plan(Pallets, halls, new[] { new Delivery("ZZZ") });
            Assert.AreEqual(CargoFit.Verdict.Compatible, unknown.Fit);
            Assert.AreEqual(T.Outcome.NoSolution, unknown.Status);
            Assert.IsNull(unknown.Result);

            // The same pallet cannot be delivered twice.
            var twice = T.Plan(Pallets, halls, new[] { new Delivery("P1"), new Delivery("P1") });
            Assert.AreEqual(T.Outcome.NoSolution, twice.Status);
            Assert.IsNull(twice.Result);

            // An empty event stream is feasible: nothing to plan.
            var empty = T.Plan(Pallets, halls, Array.Empty<Delivery>());
            Assert.AreEqual(T.Outcome.Planned, empty.Status);
            Assert.IsNotNull(empty.Result);
            Assert.AreEqual(0, empty.Result.Stands.Count);
        }

        [Test]
        public void RepeatDoesNotMutateInputs()
        {
            var halls = TypicalHalls();
            var deliveries = TypicalDeliveries();
            var hallsCopy = (Hall[])halls.Clone();
            var deliveriesCopy = (Delivery[])deliveries.Clone();

            var first = T.Plan(Pallets, halls, deliveries);
            var second = T.Plan(Pallets, halls, deliveries);

            Assert.AreEqual(first.Fit, second.Fit);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Result.Stands.Count, second.Result.Stands.Count);
            for (int i = 0; i < first.Result.Stands.Count; i++)
            {
                var a = first.Result.Stands[i];
                var b = second.Result.Stands[i];
                Assert.AreEqual(a.StandId, b.StandId);
                Assert.AreEqual(a.RemoveMassG, b.RemoveMassG);
                CollectionAssert.AreEqual(a.DeliverIds, b.DeliverIds);
                CollectionAssert.AreEqual(a.RemoveIds, b.RemoveIds);
                CollectionAssert.AreEqual(a.RestoreIds, b.RestoreIds);
            }

            // Inputs keep their order and values.
            Assert.AreEqual(hallsCopy.Length, halls.Length);
            for (int i = 0; i < halls.Length; i++)
                Assert.AreEqual(hallsCopy[i].Id, halls[i].Id);
            CollectionAssert.AreEqual(deliveriesCopy, deliveries);
            Assert.AreEqual("P4", halls[0].Stands[0].Rows[0].FromDoor[3].Id);
            Assert.AreEqual(4000L, halls[0].Stands[0].Rows[0].FromDoor[3].MassG);
        }
    }
}
