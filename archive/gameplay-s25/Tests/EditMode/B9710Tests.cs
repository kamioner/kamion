using System;
using Game.Gameplay;
using NUnit.Framework;
using Ttl = Game.Gameplay.TableTennisSwapLoad;
using Table = Game.Gameplay.TableTennisSwapLoad.Table;
using Stop = Game.Gameplay.TableTennisSwapLoad.Stop;

namespace Game.Tests.EditMode
{
    // B-9710: fikcyjny scenariusz turnieju tenisa stołowego, wszystkie wartości
    // WORKING_VALUE (masa w g, długość w mm, czas w ciągłych minutach, przedziały [od, do)).
    public sealed class B9710Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Table[] TypicalInitial() => new[]
        {
            new Table("T-1", 25000, 2740), new Table("T-2", 30000, 2740), new Table("T-3", 28000, 2740)
        };

        private static Stop[] TypicalStops() => new[]
        {
            new Stop("S1", 10.5, 25.0, new[] { "T-2" }, new[] { new Table("T-4", 35000, 2740) }),
            new Stop("S2", 40.0, 55.5, new[] { "T-1", "T-3" },
                new[] { new Table("T-5", 20000, 1525), new Table("T-6", 22000, 1525) })
        };

        [Test]
        public void TypicalSwapAcrossTwoStopsMatchesExactly()
        {
            var r = Ttl.Simulate(Pallets, 400000, 3, TypicalInitial(), TypicalStops());

            Assert.AreEqual(CargoFit.Verdict.Compatible, r.Fit);
            Assert.AreEqual(Ttl.Outcome.Simulated, r.Status);
            Assert.AreEqual(Ttl.Reason.None, r.Failure);
            Assert.IsNull(r.StopId);
            Assert.IsNull(r.ItemId);

            Assert.AreEqual(83000L, r.StartMassG);
            Assert.AreEqual(88000L, r.PeakMassG);
            Assert.AreEqual(77000L, r.FinalMassG);
            Assert.AreEqual(3, r.StartSlots);
            Assert.AreEqual(3, r.PeakSlots);
            Assert.AreEqual(3, r.FinalSlots);

            // Szczyt masy po załadunku T-4 na S1; szczyt miejsc już na odjeździe.
            Assert.AreEqual(1, r.PeakMassStage.Index);
            Assert.AreEqual(Ttl.Phase.Load, r.PeakMassStage.Kind);
            Assert.AreEqual("S1", r.PeakMassStage.StopId);
            Assert.AreEqual(10.5, r.PeakMassStage.FromMinute);
            Assert.AreEqual(25.0, r.PeakMassStage.ToMinute);
            Assert.AreEqual(0, r.PeakSlotsStage.Index);
            Assert.AreEqual(Ttl.Phase.Departure, r.PeakSlotsStage.Kind);
            Assert.IsNull(r.PeakSlotsStage.StopId);

            Assert.IsNull(r.FirstExceed);
            Assert.AreEqual(Ttl.Cause.None, r.FirstExceedCauses);

            // Ładunek końcowy po ID ordinal.
            Assert.AreEqual(3, r.Load.Count);
            Assert.AreEqual("T-4", r.Load[0].Id);
            Assert.AreEqual(35000L, r.Load[0].MassG);
            Assert.AreEqual(2740L, r.Load[0].LengthMm);
            Assert.AreEqual("T-5", r.Load[1].Id);
            Assert.AreEqual("T-6", r.Load[2].Id);
        }

        [Test]
        public void FullTrailerAcceptsReturnOnlyAfterUnloadingTable()
        {
            // Pełna naczepa (3/3): zwrot przyjęty dopiero po zdjęciu T-2 na tym samym postoju.
            var swap = Ttl.Simulate(Pallets, 400000, 3, TypicalInitial(), new[]
            {
                new Stop("FULL", 5.0, 15.0, new[] { "T-2" }, new[] { new Table("T-9", 31000, 2740) })
            });
            Assert.AreEqual(Ttl.Outcome.Simulated, swap.Status);
            Assert.AreEqual(84000L, swap.FinalMassG);
            Assert.AreEqual(3, swap.FinalSlots);
            Assert.AreEqual(3, swap.Load.Count);
            Assert.AreEqual("T-1", swap.Load[0].Id);
            Assert.AreEqual("T-3", swap.Load[1].Id);
            Assert.AreEqual("T-9", swap.Load[2].Id);
            Assert.AreEqual(84000L, swap.PeakMassG); // 83000 na odjeździe, 84000 po załadunku T-9
            Assert.AreEqual(1, swap.PeakMassStage.Index);
            Assert.AreEqual("FULL", swap.PeakMassStage.StopId);

            // Bez zdejmowania stołu pełna naczepa zwrotu nie przyjmie.
            var blocked = Ttl.Simulate(Pallets, 400000, 3, TypicalInitial(), new[]
            {
                new Stop("FULL2", 5.0, 15.0, new string[0], new[] { new Table("T-9", 31000, 2740) })
            });
            Assert.AreEqual(Ttl.Outcome.NoSolution, blocked.Status);
            Assert.AreEqual(Ttl.Reason.NoSpace, blocked.Failure);
            Assert.AreEqual("FULL2", blocked.StopId);
            Assert.AreEqual("T-9", blocked.ItemId);
            Assert.AreEqual(83000L, blocked.FinalMassG);
            Assert.AreEqual(3, blocked.Load.Count); // stan na postoju: jeszcze nic nie zdjęto
        }

        [Test]
        public void ReportsFirstExceedStageWithCausesAndPeaks()
        {
            // Przekroczenie masy po załadunku zwrotu cięższego niż zdjęty stół.
            var over = Ttl.Simulate(Pallets, 80000, 2,
                new[] { new Table("T-1", 25000, 2740), new Table("T-2", 30000, 2740) },
                new[] { new Stop("S1", 10.0, 20.0, new[] { "T-1" }, new[] { new Table("T-8", 60000, 2740) }) });
            Assert.AreEqual(Ttl.Outcome.Simulated, over.Status);
            Assert.IsNotNull(over.FirstExceed);
            Assert.AreEqual(1, over.FirstExceed.Value.Index);
            Assert.AreEqual(Ttl.Phase.Load, over.FirstExceed.Value.Kind);
            Assert.AreEqual("S1", over.FirstExceed.Value.StopId);
            Assert.AreEqual(10.0, over.FirstExceed.Value.FromMinute);
            Assert.AreEqual(20.0, over.FirstExceed.Value.ToMinute);
            Assert.AreEqual(Ttl.Cause.OverMass, over.FirstExceedCauses);
            Assert.AreEqual(90000L, over.PeakMassG);
            Assert.AreEqual(90000L, over.FinalMassG);
            Assert.AreEqual(2, over.FinalSlots);

            // Przekroczenie masy już w stanie początkowym: etap 0 (odjazd).
            var initial = Ttl.Simulate(Pallets, 50000, 3,
                new[] { new Table("T-1", 25000, 2740), new Table("T-2", 30000, 2740) },
                new Stop[0]);
            Assert.AreEqual(Ttl.Outcome.Simulated, initial.Status);
            Assert.IsNotNull(initial.FirstExceed);
            Assert.AreEqual(0, initial.FirstExceed.Value.Index);
            Assert.AreEqual(Ttl.Phase.Departure, initial.FirstExceed.Value.Kind);
            Assert.IsNull(initial.FirstExceed.Value.StopId);
            Assert.AreEqual(Ttl.Cause.OverMass, initial.FirstExceedCauses);
            Assert.AreEqual(55000L, initial.PeakMassG);
            Assert.AreEqual(0, initial.PeakMassStage.Index);

            // Przekroczenie miejsc paletowych w stanie początkowym.
            var slots = Ttl.Simulate(Pallets, 400000, 1,
                new[] { new Table("T-1", 25000, 2740), new Table("T-2", 30000, 2740) },
                new[] { new Stop("S1", 5.0, 9.0, new[] { "T-1" }, new[] { new Table("T-3", 28000, 2740) }) });
            Assert.AreEqual(Ttl.Cause.OverSlots, slots.FirstExceedCauses);
            Assert.AreEqual(0, slots.FirstExceed.Value.Index);
            // Po zdjęciu T-1 jest 1/1 — kolejny zwrot już nie wejdzie.
            Assert.AreEqual(Ttl.Outcome.NoSolution, slots.Status);
            Assert.AreEqual(Ttl.Reason.NoSpace, slots.Failure);
            Assert.AreEqual("S1", slots.StopId);
            Assert.AreEqual("T-3", slots.ItemId);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var init = TypicalInitial();
            var stops = TypicalStops();

            Assert.AreEqual(Ttl.Outcome.InvalidData, Ttl.Simulate(Pallets, -1, 3, init, stops).Status);
            Assert.AreEqual(Ttl.Reason.InvalidLimit, Ttl.Simulate(Pallets, -1, 3, init, stops).Failure);
            Assert.AreEqual(Ttl.Reason.InvalidLimit, Ttl.Simulate(Pallets, 1, -1, init, stops).Failure);
            Assert.AreEqual(Ttl.Outcome.InvalidData, Ttl.Simulate(Pallets, 1, 3, null, stops).Status);
            Assert.AreEqual(Ttl.Outcome.InvalidData, Ttl.Simulate(Pallets, 1, 3, init, null).Status);
            Assert.AreEqual(Ttl.Reason.InvalidList, Ttl.Simulate(Pallets, 1, 3, init, null).Failure);

            // Błędne identyfikatory i zakresy stołów.
            Assert.AreEqual(Ttl.Reason.InvalidId,
                Ttl.Simulate(Pallets, 1, 3, new[] { new Table(" ", 1, 1) }, stops).Failure);
            Assert.AreEqual(Ttl.Reason.InvalidId,
                Ttl.Simulate(Pallets, 1, 3, new[] { new Table(" T-1", 1, 1) }, stops).Failure);
            Assert.AreEqual(Ttl.Reason.DuplicateId,
                Ttl.Simulate(Pallets, 1, 3, new[] { new Table("T-1", 1, 1), new Table("T-1", 2, 2) }, stops).Failure);
            Assert.AreEqual(Ttl.Reason.InvalidRange,
                Ttl.Simulate(Pallets, 1, 3, new[] { new Table("T-1", 0, 1) }, stops).Failure);
            Assert.AreEqual(Ttl.Reason.InvalidRange,
                Ttl.Simulate(Pallets, 1, 3, new[] { new Table("T-1", -5, 1) }, stops).Failure);
            Assert.AreEqual(Ttl.Reason.InvalidRange,
                Ttl.Simulate(Pallets, 1, 3, new[] { new Table("T-1", 1, 0) }, stops).Failure);
            // Przepełnienie sumy mas.
            Assert.AreEqual(Ttl.Reason.Overflow, Ttl.Simulate(Pallets, 1, 3,
                new[] { new Table("A", long.MaxValue, 1), new Table("B", 1, 1) }, stops).Failure);

            // Błędne postoje.
            Assert.AreEqual(Ttl.Reason.InvalidId,
                Ttl.Simulate(Pallets, 1, 3, init, new[] { new Stop("", 0, 1, new string[0], new Table[0]) }).Failure);
            Assert.AreEqual(Ttl.Reason.DuplicateId, Ttl.Simulate(Pallets, 1, 3, init, new[]
            {
                new Stop("S", 0, 1, new string[0], new Table[0]),
                new Stop("S", 2, 3, new string[0], new Table[0])
            }).Failure);
            Assert.AreEqual(Ttl.Reason.InvalidRange, Ttl.Simulate(Pallets, 1, 3, init,
                new[] { new Stop("S", -1, 1, new string[0], new Table[0]) }).Failure);
            Assert.AreEqual(Ttl.Reason.InvalidRange, Ttl.Simulate(Pallets, 1, 3, init,
                new[] { new Stop("S", 0, 0, new string[0], new Table[0]) }).Failure); // [od, do) pusty
            Assert.AreEqual(Ttl.Reason.InvalidRange, Ttl.Simulate(Pallets, 1, 3, init,
                new[] { new Stop("S", 5, 2, new string[0], new Table[0]) }).Failure);
            Assert.AreEqual(Ttl.Reason.InvalidRange, Ttl.Simulate(Pallets, 1, 3, init,
                new[] { new Stop("S", double.NaN, 2, new string[0], new Table[0]) }).Failure);
            Assert.AreEqual(Ttl.Reason.InvalidList, Ttl.Simulate(Pallets, 1, 3, init,
                new[] { new Stop("S", 0, 1, null, new Table[0]) }).Failure);
            Assert.AreEqual(Ttl.Reason.InvalidList, Ttl.Simulate(Pallets, 1, 3, init,
                new[] { new Stop("S", 0, 1, new string[0], null) }).Failure);
            Assert.AreEqual(Ttl.Reason.InvalidId, Ttl.Simulate(Pallets, 1, 3, init,
                new[] { new Stop("S", 0, 1, new[] { " " }, new Table[0]) }).Failure);
            Assert.AreEqual(Ttl.Reason.InvalidRange, Ttl.Simulate(Pallets, 1, 3, init,
                new[] { new Stop("S", 0, 1, new string[0], new[] { new Table("T-9", 0, 1) }) }).Failure);
            // Przepełnienie masy przy załadunku zwrotu.
            Assert.AreEqual(Ttl.Reason.Overflow, Ttl.Simulate(Pallets, long.MaxValue, 3,
                new[] { new Table("T-1", long.MaxValue - 1, 1) },
                new[] { new Stop("S", 0, 1, new string[0], new[] { new Table("T-9", 5, 1) }) }).Failure);
        }

        [Test]
        public void DistinguishesNoSolutionFromInvalidData()
        {
            var init = new[] { new Table("T-1", 25000, 2740) };

            // Odwołanie do stołu, którego nie ma na naczepie.
            var missing = Ttl.Simulate(Pallets, 400000, 3, init, new[]
            {
                new Stop("S1", 0, 10, new[] { "X-9" }, new Table[0])
            });
            Assert.AreEqual(Ttl.Outcome.NoSolution, missing.Status);
            Assert.AreEqual(Ttl.Reason.Missing, missing.Failure);
            Assert.AreEqual("S1", missing.StopId);
            Assert.AreEqual("X-9", missing.ItemId);

            // Ten sam stół dwa razy do zdjęcia na jednym postoju.
            var dup = Ttl.Simulate(Pallets, 400000, 3, init, new[]
            {
                new Stop("S1", 0, 10, new[] { "T-1", "T-1" }, new Table[0])
            });
            Assert.AreEqual(Ttl.Reason.DuplicateUnload, dup.Failure);
            Assert.AreEqual("T-1", dup.ItemId);

            // Zwrot stołu, który już jedzie na naczepie.
            var loaded = Ttl.Simulate(Pallets, 400000, 3, init, new[]
            {
                new Stop("S1", 0, 10, new string[0], new[] { new Table("T-1", 1000, 1000) })
            });
            Assert.AreEqual(Ttl.Reason.AlreadyLoaded, loaded.Failure);

            // Ten sam zwrot dwa razy na jednym postoju.
            var dupReturn = Ttl.Simulate(Pallets, 400000, 3, init, new[]
            {
                new Stop("S1", 0, 10, new string[0],
                    new[] { new Table("T-7", 1000, 1000), new Table("T-7", 2000, 2000) })
            });
            Assert.AreEqual(Ttl.Reason.AlreadyLoaded, dupReturn.Failure);
            Assert.AreEqual("T-7", dupReturn.ItemId);

            // Stół zdjęty na postoju może wrócić jako zwrot na tym samym postoju.
            var back = Ttl.Simulate(Pallets, 400000, 3, init, new[]
            {
                new Stop("S1", 0, 10, new[] { "T-1" }, new[] { new Table("T-1", 26000, 2740) })
            });
            Assert.AreEqual(Ttl.Outcome.Simulated, back.Status);
            Assert.AreEqual(1, back.Load.Count);
            Assert.AreEqual(26000L, back.Load[0].MassG);
            Assert.AreEqual(26000L, back.FinalMassG);
        }

        [Test]
        public void GatePrecedesValidationAndCoversThreeVerdicts()
        {
            var unknown = Ttl.Simulate(null, 400000, 3, TypicalInitial(), TypicalStops());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Ttl.Outcome.Skipped, unknown.Status);
            Assert.AreEqual(0, unknown.Load.Count);
            Assert.AreEqual(0L, unknown.StartMassG);
            Assert.IsNull(unknown.FirstExceed);

            var unknownBits = Ttl.Simulate((CargoFit.Feature)8, 400000, 3, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Fit);
            Assert.AreEqual(Ttl.Outcome.Skipped, unknownBits.Status);

            var incompatible = Ttl.Simulate(CargoFit.Feature.None, 400000, 3, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Ttl.Outcome.Skipped, incompatible.Status);
            Assert.AreEqual(0, incompatible.Load.Count);

            // Deklaracja z zbędnymi flagami nadal zgodna: Pallets | Refrigeration.
            var extra = Ttl.Simulate(Pallets | CargoFit.Feature.Refrigeration, 400000, 3,
                TypicalInitial(), TypicalStops());
            Assert.AreEqual(CargoFit.Verdict.Compatible, extra.Fit);
            Assert.AreEqual(Ttl.Outcome.Simulated, extra.Status);
            Assert.AreEqual(77000L, extra.FinalMassG);
        }

        [Test]
        public void RepeatIsDeterministicAndLeavesInputsUntouched()
        {
            var init = TypicalInitial();
            var stops = TypicalStops();
            var first = Ttl.Simulate(Pallets, 400000, 3, init, stops);
            var second = Ttl.Simulate(Pallets, 400000, 3, init, stops);

            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.StartMassG, second.StartMassG);
            Assert.AreEqual(first.PeakMassG, second.PeakMassG);
            Assert.AreEqual(first.FinalMassG, second.FinalMassG);
            Assert.AreEqual(first.PeakMassStage.Index, second.PeakMassStage.Index);
            Assert.AreEqual(first.PeakMassStage.StopId, second.PeakMassStage.StopId);
            Assert.AreEqual(first.FirstExceed.HasValue, second.FirstExceed.HasValue);
            Assert.AreEqual(first.Load.Count, second.Load.Count);
            for (int i = 0; i < first.Load.Count; i++)
            {
                Assert.AreEqual(first.Load[i].Id, second.Load[i].Id);
                Assert.AreEqual(first.Load[i].MassG, second.Load[i].MassG);
                Assert.AreEqual(first.Load[i].LengthMm, second.Load[i].LengthMm);
            }

            // Wejście bez zmian: kolejność i wartości tablic jak przed wywołaniem.
            Assert.AreEqual("T-1", init[0].Id);
            Assert.AreEqual(25000L, init[0].MassG);
            Assert.AreEqual("T-2", init[1].Id);
            Assert.AreEqual("T-3", init[2].Id);
            Assert.AreEqual("S1", stops[0].Id);
            Assert.AreEqual(10.5, stops[0].FromMinute);
            Assert.AreEqual("T-2", stops[0].Unload[0]);
            Assert.AreEqual("T-4", stops[0].Returns[0].Id);
            Assert.AreEqual("S2", stops[1].Id);
            Assert.AreEqual(2, stops[1].Unload.Count);
            Assert.AreEqual(2, stops[1].Returns.Count);
        }
    }
}
