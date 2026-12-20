using Game.Gameplay;
using NUnit.Framework;
using BallClass = Game.Gameplay.TableTennisBallTubes.BallClass;
using Hall = Game.Gameplay.TableTennisBallTubes.Hall;
using Line = Game.Gameplay.TableTennisBallTubes.Line;
using Match = Game.Gameplay.TableTennisBallTubes.Match;
using Status = Game.Gameplay.TableTennisBallTubes.Status;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie table-tennis tube capacities and match demand (WORKING_VALUE).
    public sealed class B9703Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Hall[] TypicalHalls() => new[]
        {
            new Hall("hala-a"),
            new Hall("hala-Z")
        };

        private static BallClass[] TypicalClasses() => new[]
        {
            new BallClass("trening", 12),
            new BallClass("meczowa", 6)
        };

        private static Match[] TypicalMatches() => new[]
        {
            new Match("m4", "hala-a", "trening", 40, 6),
            new Match("m1", "hala-Z", "meczowa", 10, 8),
            new Match("m3", "hala-Z", "trening", 30, 12),
            new Match("m2", "hala-a", "trening", 20, 7)
        };

        private static void CheckLine(Line line, string hall, string kind, long demand,
            long tubes, long surplus, long minute, string matchId)
        {
            Assert.AreEqual(hall, line.HallId);
            Assert.AreEqual(kind, line.ClassId);
            Assert.AreEqual(demand, line.Demand);
            Assert.AreEqual(tubes, line.Tubes);
            Assert.AreEqual(surplus, line.Surplus);
            Assert.AreEqual(minute, line.FirstMinute);
            Assert.AreEqual(matchId, line.FirstMatchId);
        }

        [Test]
        public void TypicalDemandRoundsUpPerHallAndClass()
        {
            var result = TableTennisBallTubes.Plan(
                Pallets, TypicalHalls(), TypicalClasses(), TypicalMatches());

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Packed, result.State);
            Assert.IsTrue(result.HasPlan);
            Assert.AreEqual(3, result.Lines.Count);
            Assert.AreEqual(5L, result.TotalTubes);
            Assert.AreEqual(15L, result.TotalSurplus);
            CheckLine(result.Lines[0], "hala-Z", "meczowa", 8, 2, 4, 10, "m1");
            CheckLine(result.Lines[1], "hala-a", "trening", 13, 2, 11, 20, "m2");
            CheckLine(result.Lines[2], "hala-Z", "trening", 12, 1, 0, 30, "m3");
        }

        [Test]
        public void TwoMatchesShareOneTubeWhileTwoHallsCannot()
        {
            var halls = TypicalHalls();
            var classes = new[] { new BallClass("meczowa", 6) };
            var matches = new[]
            {
                new Match("a1", "hala-a", "meczowa", 5, 2),
                new Match("a2", "hala-a", "meczowa", 8, 3),
                new Match("z1", "hala-Z", "meczowa", 6, 5)
            };

            var result = TableTennisBallTubes.Plan(Pallets, halls, classes, matches);
            Assert.AreEqual(Status.Packed, result.State);
            Assert.AreEqual(2, result.Lines.Count);
            Assert.AreEqual(2L, result.TotalTubes);
            Assert.AreEqual(2L, result.TotalSurplus);
            CheckLine(result.Lines[0], "hala-a", "meczowa", 5, 1, 1, 5, "a1");
            CheckLine(result.Lines[1], "hala-Z", "meczowa", 5, 1, 1, 6, "z1");
        }

        [Test]
        public void SameMinuteKeepsInputOrderThenOrdinalIds()
        {
            var halls = new[] { new Hall("hala-a"), new Hall("hala-Z") };
            var classes = new[] { new BallClass("meczowa", 6) };
            var matches = new[]
            {
                new Match("later", "hala-a", "meczowa", 12, 1),
                new Match("early-a", "hala-a", "meczowa", 4, 1),
                new Match("early-Z", "hala-Z", "meczowa", 4, 1)
            };

            var result = TableTennisBallTubes.Plan(Pallets, halls, classes, matches);
            Assert.AreEqual(2, result.Lines.Count);
            CheckLine(result.Lines[0], "hala-a", "meczowa", 2, 1, 4, 4, "early-a");
            CheckLine(result.Lines[1], "hala-Z", "meczowa", 1, 1, 5, 4, "early-Z");
        }

        [Test]
        public void RejectsInvalidIdentifiersReferencesRangesAndOverflow()
        {
            var halls = TypicalHalls();
            var classes = TypicalClasses();
            var matches = TypicalMatches();

            Assert.AreEqual(Status.InvalidData,
                TableTennisBallTubes.Plan(Pallets, null, classes, matches).State);
            Assert.AreEqual(Status.InvalidData,
                TableTennisBallTubes.Plan(Pallets, halls, null, matches).State);
            Assert.AreEqual(Status.InvalidData,
                TableTennisBallTubes.Plan(Pallets, halls, classes, null).State);
            Assert.AreEqual(Status.InvalidData,
                TableTennisBallTubes.Plan(Pallets,
                    new[] { new Hall("hala-a"), new Hall("hala-a") }, classes, matches).State);
            Assert.AreEqual(Status.InvalidData,
                TableTennisBallTubes.Plan(Pallets,
                    new[] { new Hall(" hala-a") }, classes, matches).State);
            Assert.AreEqual(Status.InvalidData,
                TableTennisBallTubes.Plan(Pallets, halls,
                    new[] { new BallClass("meczowa", 0) }, matches).State);
            Assert.AreEqual(Status.InvalidData,
                TableTennisBallTubes.Plan(Pallets, halls,
                    new[] { new BallClass("meczowa", 6), new BallClass("meczowa", 12) },
                    matches).State);
            Assert.AreEqual(Status.InvalidData,
                TableTennisBallTubes.Plan(Pallets, halls, classes,
                    new[] { matches[0], matches[0] }).State);
            Assert.AreEqual(Status.InvalidData,
                TableTennisBallTubes.Plan(Pallets, halls, classes,
                    new[] { new Match(" ", "hala-a", "trening", 1, 1) }).State);
            Assert.AreEqual(Status.InvalidData,
                TableTennisBallTubes.Plan(Pallets, halls, classes,
                    new[] { new Match("mX", "hala-Q", "trening", 1, 1) }).State);
            Assert.AreEqual(Status.InvalidData,
                TableTennisBallTubes.Plan(Pallets, halls, classes,
                    new[] { new Match("mX", "hala-a", "inna", 1, 1) }).State);
            Assert.AreEqual(Status.InvalidData,
                TableTennisBallTubes.Plan(Pallets, halls, classes,
                    new[] { new Match("mX", "hala-a", "trening", -1, 1) }).State);
            Assert.AreEqual(Status.InvalidData,
                TableTennisBallTubes.Plan(Pallets, halls, classes,
                    new[] { new Match("mX", "hala-a", "trening", 1, -1) }).State);
            Assert.AreEqual(Status.InvalidData,
                TableTennisBallTubes.Plan(Pallets, halls, classes, new[]
                {
                    new Match("max", "hala-a", "trening", 1, long.MaxValue),
                    new Match("one", "hala-a", "trening", 2, 1)
                }).State);
            Assert.IsFalse(TableTennisBallTubes.Plan(Pallets, null, classes, matches).HasPlan);
        }

        [Test]
        public void CargoFitVerdictsGatePlanning()
        {
            var unknown = TableTennisBallTubes.Plan(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(Status.Unknown, unknown.State);
            Assert.IsFalse(unknown.HasPlan);
            Assert.AreEqual(0, unknown.Lines.Count);

            var unknownBits = TableTennisBallTubes.Plan((CargoFit.Feature)8,
                TypicalHalls(), TypicalClasses(), TypicalMatches());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Verdict);
            Assert.AreEqual(Status.Unknown, unknownBits.State);
            Assert.IsFalse(unknownBits.HasPlan);

            var rejected = TableTennisBallTubes.Plan(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Verdict);
            Assert.AreEqual(Status.Incompatible, rejected.State);
            Assert.IsFalse(rejected.HasPlan);

            var extra = TableTennisBallTubes.Plan(
                Pallets | CargoFit.Feature.Refrigeration,
                TypicalHalls(), TypicalClasses(), TypicalMatches());
            Assert.AreEqual(CargoFit.Verdict.Compatible, extra.Verdict);
            Assert.AreEqual(Status.Packed, extra.State);
            Assert.AreEqual(5L, extra.TotalTubes);
        }

        [Test]
        public void RepeatsWithoutChangingInputAndHandlesLimits()
        {
            var halls = TypicalHalls();
            var classes = TypicalClasses();
            var matches = TypicalMatches();
            var originalHalls = (Hall[])halls.Clone();
            var originalClasses = (BallClass[])classes.Clone();
            var originalMatches = (Match[])matches.Clone();

            var first = TableTennisBallTubes.Plan(Pallets, halls, classes, matches);
            var second = TableTennisBallTubes.Plan(Pallets, halls, classes, matches);
            Assert.AreEqual(first.State, second.State);
            Assert.AreEqual(first.TotalTubes, second.TotalTubes);
            Assert.AreEqual(first.Lines.Count, second.Lines.Count);
            CheckLine(second.Lines[0], "hala-Z", "meczowa", 8, 2, 4, 10, "m1");
            CheckLine(second.Lines[1], "hala-a", "trening", 13, 2, 11, 20, "m2");
            CollectionAssert.AreEqual(originalHalls, halls);
            CollectionAssert.AreEqual(originalClasses, classes);
            CollectionAssert.AreEqual(originalMatches, matches);
        }

        [Test]
        public void ZeroDemandEmptyMatchesAndInt64LimitStayPacked()
        {
            var halls = TypicalHalls();
            var classes = TypicalClasses();

            var max = TableTennisBallTubes.Plan(Pallets, halls,
                new[] { new BallClass("trening", 2) },
                new[] { new Match("max", "hala-a", "trening", 0, long.MaxValue) });
            Assert.AreEqual(Status.Packed, max.State);
            CheckLine(max.Lines[0], "hala-a", "trening", long.MaxValue,
                long.MaxValue / 2 + 1, 1, 0, "max");

            var zero = TableTennisBallTubes.Plan(Pallets, halls, classes,
                new[] { new Match("zero", "hala-a", "trening", 0, 0) });
            Assert.AreEqual(Status.Packed, zero.State);
            CheckLine(zero.Lines[0], "hala-a", "trening", 0, 0, 0, 0, "zero");

            var empty = TableTennisBallTubes.Plan(Pallets, halls, classes, new Match[0]);
            Assert.AreEqual(Status.Packed, empty.State);
            Assert.AreEqual(0, empty.Lines.Count);
            Assert.AreNotEqual(Status.InvalidData, empty.State);
            Assert.AreNotEqual(Status.Infeasible, empty.State);
        }
    }
}
