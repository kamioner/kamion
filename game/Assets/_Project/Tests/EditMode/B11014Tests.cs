using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PuppetSetBond;

namespace Game.Tests.EditMode
{
    public class B11014Tests
    {
        // WORKING_VALUE — fictional rates, limits and rental times.
        static Rental[] Items() => new[]
        {
            new Rental { Id = "z", TeamId = "a", ModelId = "P", FromMinute = 10, DueMinute = 1450 },
            new Rental { Id = "b", TeamId = "A", ModelId = "S", FromMinute = 10, DueMinute = 1451 },
            new Rental { Id = "a", TeamId = "a", ModelId = "S", FromMinute = 1449, DueMinute = 1450 },
            new Rental { Id = "c", TeamId = "B", ModelId = "P", FromMinute = 1450, DueMinute = 1500 }
        };

        static (Status State, CargoFit.Verdict Fit, Report Result) Run(
            long limit = 1000, CargoFit.Feature? declared = CargoFit.Feature.Pallets,
            Rental[] rows = null, long rate = 101) =>
            Calculate(declared, 1450, new[] { ("T", limit), ("U", 200L) },
                new[] { ("a", "T"), ("B", "U"), ("A", "T") },
                new[] { new Model { Id = "P", Type = Kind.Screen, DailyGr = 200 },
                        new Model { Id = "S", Type = Kind.Crate, DailyGr = rate } },
                rows ?? Items());

        [Test]
        public void TotalsAndDeadline()
        {
            var answer = Run();
            Assert.AreEqual(Status.Success, answer.State);
            Assert.AreEqual(CargoFit.Verdict.Compatible, answer.Fit);
            var r = answer.Result;
            Assert.AreEqual(("z", 1L, 200L, true), r.Items[0]);
            Assert.AreEqual(("b", 2L, 202L, false), r.Items[1]);
            Assert.AreEqual(("a", 1L, 101L, true), r.Items[2]);
            Assert.AreEqual(("c", 1L, 200L, false), r.Items[3]);
            Assert.AreEqual(301L, r.TeamGr["a"]);
            Assert.AreEqual(202L, r.TeamGr["A"]);
            Assert.AreEqual(200L, r.TeamGr["B"]);
            Assert.AreEqual(503L, r.TheatreGr["T"]);
            Assert.AreEqual(200L, r.TheatreGr["U"]);
        }

        [Test]
        public void InclusiveLimit()
        {
            Assert.AreEqual(503L, Run(503).Result.TheatreGr["T"]);
            var excess = Run(502);
            Assert.AreEqual(Status.LimitExceeded, excess.State);
            Assert.IsNull(excess.Result);
        }

        [Test]
        public void CargoStopsBeforeValidation()
        {
            var unknown = Run(-1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Status.CargoBlocked, unknown.State);
            Assert.IsNull(unknown.Result);
            var blocked = Run(declared: CargoFit.Feature.None);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.AreEqual(Status.CargoBlocked, blocked.State);
            Assert.IsNull(blocked.Result);
        }

        [Test]
        public void InvalidRows()
        {
            var rows = Items();
            rows[3].Id = "z";
            Assert.AreEqual(Status.InvalidData, Run(rows: rows).State);
            rows[3].Id = " ";
            Assert.AreEqual(Status.InvalidData, Run(rows: rows).State);
            rows = Items();
            rows[3].TeamId = "X";
            Assert.AreEqual(Status.InvalidData, Run(rows: rows).State);
            rows = Items();
            rows[3].ModelId = null;
            Assert.AreEqual(Status.InvalidData, Run(rows: rows).State);
            rows = Items();
            rows[3].DueMinute = 1450;
            Assert.AreEqual(Status.InvalidData, Run(rows: rows).State);
            Assert.IsNull(Run(rows: rows).Result);
            Assert.AreEqual(Status.InvalidData, Run(rate: -1).State);
        }

        [Test]
        public void OverflowInProductOrSum()
        {
            Assert.AreEqual(Status.InvalidData, Run(rate: long.MaxValue).State);
            Assert.AreEqual(Status.InvalidData, Run(rate: long.MaxValue / 2).State);
        }

        [Test]
        public void RepeatPreservesInputAndOrdering()
        {
            var rows = Items();
            var first = Run(rows: rows).Result;
            var second = Run(rows: rows).Result;
            Assert.IsTrue(rows.SequenceEqual(Items()));
            Assert.IsTrue(first.Items.SequenceEqual(second.Items));
            Assert.IsTrue(first.TeamGr.SequenceEqual(second.TeamGr));
            Assert.IsTrue(first.TheatreGr.SequenceEqual(second.TheatreGr));
            Assert.AreEqual("A,B,a", string.Join(",", first.TeamGr.Keys));
        }
    }
}
