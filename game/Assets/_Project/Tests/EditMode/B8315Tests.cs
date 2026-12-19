using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ArchiveNightLedger;
using static Game.Gameplay.ArchiveNightLedger.ActionKind;

namespace Game.Tests
{
    // WORKING_VALUE: example manifests and simulation times.
    public sealed class B8315Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly string[] Empty = Array.Empty<string>();
        static readonly Movement[] Idle = Array.Empty<Movement>();

        [Test]
        public void ClosingAndTurnoverAreOrdinalAndRepeatable()
        {
            var opening = new[] { "a", "Z" };
            var moves = new[] {
                new Movement(1440, "a", "Z", Issue),
                new Movement(1500, "Z", "C", Load),
                new Movement(1500, "Z", "B", Load),
                new Movement(2879, "Z", "C", Issue)
            };
            var copy = (Movement[])moves.Clone();
            for (int i = 0; i < 2; i++)
            {
                var day = Close(Pallets, 1440, opening, moves);
                Assert.AreEqual(CargoFit.Verdict.Compatible, day.Fit);
                Assert.AreEqual(Outcome.Closed, day.Status);
                Assert.AreEqual(new[] { "B", "a" }, day.Result.Closing);
                Assert.AreEqual(new[] { ("Z", 2, 1), ("a", 0, 1) }, day.Result.Turnover);
                Assert.AreEqual(new[] { "a", "Z" }, opening);
                Assert.AreEqual(copy, moves);
            }
        }

        [Test]
        public void MidnightIssueBelongsToNextDay()
        {
            var log = new[] { new Movement(1440, "F", "X", Issue) };
            var first = Close(Pallets, 0, new[] { "X" }, log).Result;
            Assert.AreEqual(new[] { "X" }, first.Closing);
            Assert.AreEqual(0, first.Turnover.Count);
            var second = Close(Pallets, 1440, first.Closing, log).Result;
            Assert.AreEqual(0, second.Closing.Count);
            Assert.AreEqual(new[] { ("F", 0, 1) }, second.Turnover);
        }

        [Test]
        public void SameMinuteReloadPreservesInputOrder()
        {
            var issue = new Movement(1, "Z", "X", Issue);
            var load = new Movement(1, "A", "X", Load);
            var opening = new[] { "X" };
            var report = Close(Pallets, 0, opening, new[] { issue, load }).Result;
            Assert.AreEqual(opening, report.Closing);
            Assert.AreEqual(new[] { ("A", 1, 0), ("Z", 0, 1) }, report.Turnover);
            Reject(Outcome.Infeasible, 0, opening, new[] { load, issue });
            Reject(Outcome.Infeasible, 0, Empty, new[] { issue });
        }

        [Test]
        public void FitPrecedesValidation()
        {
            Gate(null, CargoFit.Verdict.Unknown);
            Gate((CargoFit.Feature)128, CargoFit.Verdict.Unknown);
            Gate(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
        }

        static void Gate(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var day = Close(declared, -1, null, null);
            Assert.AreEqual(expected, day.Fit);
            Assert.AreEqual(null, day.Status);
            Assert.AreEqual(null, day.Result);
        }

        [Test]
        public void InvalidDayAndManifest()
        {
            const Outcome bad = Outcome.InvalidData;
            Reject(bad, -1440, Empty, Idle);
            Reject(bad, 1, Empty, Idle);
            Reject(bad, long.MaxValue / 1440 * 1440, Empty, Idle);
            Reject(bad, 0, null, Idle);
            Reject(bad, 0, Empty, null);
            Reject(bad, 0, new[] { "X", "X" }, Idle);
            Reject(bad, 0, new[] { " " }, Idle);
        }

        [Test]
        public void InvalidMovements()
        {
            const Outcome bad = Outcome.InvalidData;
            Reject(bad, 0, Empty, new[] { new Movement(0, null, "X", Load) });
            Reject(bad, 0, Empty, new[] { new Movement(0, "A", " X", Load) });
            Reject(bad, 0, Empty, new[] { new Movement(0, "A", "X", (ActionKind)9) });
            Reject(bad, 1440, Empty, new[] { new Movement(1439, "A", "X", Load) });
            Reject(bad, 0, Empty, new[] {
                new Movement(2, "A", "X", Issue), new Movement(1, "A", "X", Load)
            });
        }

        static void Reject(Outcome reason, long start, string[] opening, Movement[] moves)
        {
            var day = Close(Pallets, start, opening, moves);
            Assert.AreEqual(reason, day.Status);
            Assert.AreEqual(null, day.Result);
        }
    }
}
