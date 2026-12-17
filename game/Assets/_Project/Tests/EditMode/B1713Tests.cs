using System;
using System.Linq;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.ChillLotHistory;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public sealed class B1713Tests
    {
        [Test]
        public void Declaration()
        {
            var unknown = Calculate(null, null, null);
            var missing = Calculate(F.None, null, null);
            Assert.IsTrue(unknown.Status == CargoFit.Verdict.Unknown && unknown.Exposure.Count == 0);
            Assert.IsTrue(missing.Status == CargoFit.Verdict.Incompatible && missing.Exposure.Count == 0);
        }

        [Test]
        public void UnloadingOtherChamberAndPartialCoverage()
        {
            var stays = new[] { ("C","Y",11L,14L), ("B","X",15L,25L), ("A","X",0L,10L), ("B","X",8L,12L) };
            var alarms = new[] { ("X",10L,20L) };
            var result = Calculate(F.Refrigeration, stays, alarms);
            Assert.IsTrue(result.Status == CargoFit.Verdict.Compatible);
            Assert.IsTrue(result.Exposure.SequenceEqual(new[] { ("A",0L), ("B",7L), ("C",0L) }));
            Assert.IsTrue(stays[0].Item1 == "C" && stays[1].Item3 == 15L);
        }

        [Test]
        public void AdjacentPeriodsAndMaximumTime()
        {
            var alarms = new[] { ("X",5L,long.MaxValue), ("Y",0L,5L), ("X",0L,5L) };
            var stays = new[] { ("A","X",0L,8L), ("A","X",8L,long.MaxValue), ("B","Y",5L,6L) };
            var result = Calculate(F.Refrigeration | F.Pallets, stays, alarms);
            Assert.IsTrue(result.Exposure.SequenceEqual(new[] { ("A",long.MaxValue), ("B",0L) }));
            Assert.IsTrue(alarms[0].Item2 == 5L);
        }

        [Test]
        public void InvalidHistory()
        {
            var stays = new[] { ("A","X",0L,2L) };
            var alarms = new[] { ("X",0L,2L) };
            Assert.Catch<ArgumentException>(() => Calculate(F.Refrigeration, null, alarms));
            Assert.Catch<ArgumentException>(() => Calculate(F.Refrigeration, stays, null));
            Assert.Catch<ArgumentException>(() => Calculate(F.Refrigeration, stays, new[] { ("X",0L,2L), ("X",1L,3L) }));
            Assert.Catch<ArgumentException>(() => Calculate(F.Refrigeration, new[] { ("A","X",0L,2L), ("A","Y",1L,3L) }, alarms));
            Assert.Catch<ArgumentException>(() => Calculate(F.Refrigeration, new[] { (" ","X",0L,1L) }, alarms));
            Assert.Catch<ArgumentException>(() => Calculate(F.Refrigeration, stays, new[] { ("",0L,1L) }));
            Assert.Catch<ArgumentException>(() => Calculate(F.Refrigeration, stays, new[] { ("X",-1L,1L) }));
            Assert.Catch<ArgumentException>(() => Calculate(F.Refrigeration, stays, new[] { ("X",2L,2L) }));
            Assert.Catch<ArgumentException>(() => Calculate(F.Refrigeration, stays, new[] { ("X",3L,2L) }));
        }
    }
}
