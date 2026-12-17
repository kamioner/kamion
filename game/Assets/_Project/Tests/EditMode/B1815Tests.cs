using System;
using static Game.Gameplay.CargoFit;
using static Game.Gameplay.BulkHaulQuote;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B1815Tests
    {
        private static void Verify(bool value) => Assert.IsTrue(value);
        private static void Reject<T>(Action action) where T : Exception =>
            Assert.Throws<T>(() => action());

        [Test]
        public void QuoteUsesAcceptedMassAndRoundsOnce()
        {
            var bands = new[] { new Band(1000,501), new Band(null,250) };
            foreach (var (kg,min,expected) in new[] {
                (0,100,0), (1,100,100), (500,0,251), (999,0,500),
                (1000,0,501), (1001,0,501), (1002,0,502), (2000,0,751) })
            foreach (var declared in new Feature?[] { null, Feature.None, Feature.LooseBulk })
            {
                var q = Calculate(declared, kg, bands, min);
                var status = declared == null ? Verdict.Unknown :
                    declared == Feature.None ? Verdict.Incompatible : Verdict.Compatible;
                bool ok = status == Verdict.Compatible;
                Verify(q.Status == status && q.TotalGrosz == (ok ? (long?)expected : null));
                Verify(q.Lines.Count == (!ok || kg == 0 ? 0 : kg <= 1000 ? 1 : 2));
                Verify(q.MinimumAdjustmentGrosz == (ok ? (long?)(kg == 1 ? 99 : 0) : null));
                if (ok && kg == 1002)
                    Verify(q.Lines[0].Kg == 1000 && q.Lines[1].Kg == 2 && q.Lines[1].ExactGrosz == 0.5m);
            }
            const Feature bulk = Feature.LooseBulk;
            Verify(Calculate(bulk, 2, new[] { new Band(1,300), new Band(null,200) }, 0).RoundedGrosz == 1);
            Verify(Calculate(null, -1, null, -1).Status == Verdict.Unknown);
            Verify(Calculate(bulk, long.MaxValue, new[] { new Band(null,1000) }, 0).TotalGrosz == long.MaxValue);
            Reject<OverflowException>(() => Calculate(bulk, long.MaxValue, new[] { new Band(null,1001) }, 0));
            Reject<ArgumentOutOfRangeException>(() => Calculate(bulk, -1, bands, 0));
            Reject<ArgumentOutOfRangeException>(() => Calculate(bulk, 0, bands, -1));
            Reject<ArgumentNullException>(() => Calculate(bulk, 0, null, 0));
            foreach (var invalid in new[] {
                Array.Empty<Band>(), new[] { new Band(1,1) }, new[] { new Band(null,-1) },
                new[] { new Band(null,1), new Band(null,2) },
                new[] { new Band(2,1), new Band(2,2), new Band(null,3) } })
                Reject<ArgumentException>(() => Calculate(bulk, 0, invalid, 0));
        }
    }
}
