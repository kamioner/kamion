using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ClockDialLoan;

namespace Game.Tests
{
    // WORKING_VALUE: simulation minutes and rates in grosze.
    public sealed class B7513Tests
    {
        const CargoFit.Feature Fit = CargoFit.Feature.Pallets;

        static Entry Issue(string id = "a", string stand = "S", long rate = 125) =>
            new Entry(id, stand, Kind.Issue, 5, 10, rate);

        static Entry Back(long minute, string stand = "S") =>
            new Entry("b", stand, Kind.Return, minute);

        [TestCase(9, 0)]
        [TestCase(10, 0)]
        [TestCase(11, 1)]
        [TestCase(1450, 1)]
        [TestCase(1451, 2)]
        public void ReturnBoundary(int minute, int days)
        {
            var r = Evaluate(Fit, new[] { Issue(), Back(minute) }, 5000);
            Assert.AreEqual(CargoFit.Verdict.Compatible, r.Fit);
            Assert.AreEqual(Failure.None, r.Error);
            Assert.AreEqual((long)days, r.Result.Loans[0].LateDays);
            Assert.AreEqual(days * 125L, r.Result.DueGrosze);
            Assert.AreEqual(0L, r.Result.ForecastGrosze);
        }

        [Test]
        public void ReissueAndReplay()
        {
            var entries = new[] { new Entry("c", "S", Kind.Issue, 11, 15, 70),
                Back(11), Issue("A", "s", 20), Issue() };
            var original = (Entry[])entries.Clone();
            for (int pass = 0; pass < 2; pass++)
            {
                var r = Evaluate(Fit, entries, 16).Result;
                Assert.AreEqual(3, r.Loans.Count);
                Assert.AreEqual("A", r.Loans[0].Issue.Id);
                Assert.IsNull(r.Loans[0].Returned);
                Assert.AreEqual("b", r.Loans[1].Returned.Value.Id);
                Assert.AreEqual("c", r.Loans[2].Issue.Id);
                Assert.AreEqual(125L, r.DueGrosze);
                Assert.AreEqual(90L, r.ForecastGrosze);
                for (int i = 0; i < entries.Length; i++) Assert.AreEqual(original[i], entries[i]);
            }
        }

        [Test]
        public void ForecastBecomesDueOnlyAtReturn()
        {
            var entries = new[] { Issue(), Back(12) };
            Assert.AreEqual(0, Evaluate(Fit, entries, 4).Result.Loans.Count);
            var before = Evaluate(Fit, entries, 11).Result;
            var after = Evaluate(Fit, entries, 12).Result;
            Assert.AreEqual(125L, before.ForecastGrosze);
            Assert.AreEqual(0L, before.DueGrosze);
            Assert.AreEqual(0L, after.ForecastGrosze);
            Assert.AreEqual(125L, after.DueGrosze);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            foreach (CargoFit.Feature? declared in new CargoFit.Feature?[] { null,
                (CargoFit.Feature)8, CargoFit.Feature.None, CargoFit.Feature.LooseBulk })
            {
                var r = Evaluate(declared, null, -1);
                Assert.AreEqual(declared == CargoFit.Feature.None || declared == CargoFit.Feature.LooseBulk
                    ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown, r.Fit);
                Assert.IsNull(r.Result);
                Assert.AreEqual(Failure.None, r.Error);
            }
        }

        static void Reject(Failure error, long now, params Entry[] entries)
        {
            var r = Evaluate(Fit, entries, now);
            Assert.AreEqual(error, r.Error);
            Assert.IsNull(r.Result);
        }

        [Test]
        public void InvalidData()
        {
            const Failure bad = Failure.InvalidData;
            Reject(bad, 10, null);
            Reject(bad, -1, Issue());
            Reject(bad, 10, Issue(" "));
            Reject(bad, 10, Issue("x", null));
            Reject(bad, 10, Issue(), Issue("a", "T"));
            Reject(bad, 10, Issue(rate: -1));
            Reject(bad, 10, new Entry("x", "S", Kind.Issue, 5, 4));
            Reject(bad, 10, Back(-1));
            Reject(bad, 10, new Entry("x", "S", (Kind)99, 0));
            Reject(bad, 10, new Entry("x", "S", Kind.Return, 0, 0, 1));
        }

        [Test]
        public void ImpossibleSequence()
        {
            Reject(Failure.NoOpenLoan, 20, Issue(), Back(11, "T"));
            Reject(Failure.AlreadyIssued, 20, Issue(), Issue("c"));
            Reject(Failure.NoOpenLoan, 20, Issue(), Back(10), new Entry("c", "S", Kind.Return, 11));
        }

        [Test]
        public void ArithmeticLimits()
        {
            var huge = Issue(rate: long.MaxValue);
            Reject(Failure.Overflow, 1451, huge);
            Reject(Failure.Overflow, 11, huge, Issue("c", "T"));
            Reject(Failure.Overflow, 11, huge, Issue("c", "T"), Back(11),
                new Entry("d", "T", Kind.Return, 11));
            Assert.AreEqual(long.MaxValue, Evaluate(Fit, new[] { huge, Back(11) }, long.MaxValue).Result.DueGrosze);
            var zero = new Entry("z", "S", Kind.Issue, 0, 0, 1);
            Assert.AreEqual(long.MaxValue / 1440 + 1, Evaluate(Fit, new[] { zero }, long.MaxValue).Result.ForecastGrosze);
        }
    }
}
