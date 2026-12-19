using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LetterpressRollerKit;

namespace Game.Tests.EditMode
{
    // All scenario values are WORKING_VALUE.
    public class B9405Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void GivesUniversalRollerToSecondSocket()
        {
            var result = Match(Pallets, new[] { ("A","m",100,200), ("B","m",100,100) },
                new[] { ("1","m",100), ("2","m",200) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { ("A","2"), ("B","1") }, result.Plan.Assignments);
            Assert.AreEqual(0, result.Plan.Missing.Count);
        }

        [Test]
        public void ReassignsAlongChain()
        {
            var plan = Match(Pallets, new[] { ("A","m",1,2), ("B","m",2,3), ("C","m",1,1) },
                new[] { ("1","m",1), ("2","m",2), ("3","m",3) }).Plan;
            CollectionAssert.AreEqual(new[] { ("A","2"), ("B","3"), ("C","1") }, plan.Assignments);
        }

        [Test]
        public void ReportsShortageInOrdinalOrder()
        {
            var plan = Match(Pallets, new[] { ("a","m",2,3), ("Z","m",2,3), ("B","m",2,3) },
                new[] { ("1","M",2), ("2","m",1), ("3","m",4), ("4","m",3) }).Plan;
            CollectionAssert.AreEqual(new[] { ("B","4") }, plan.Assignments);
            CollectionAssert.AreEqual(new[] { "Z","a" }, plan.Missing);
        }

        [Test]
        public void StableAcrossPermutationsWithoutSortingInputs()
        {
            var sockets = new[] { ("a","m",1,int.MaxValue), ("Z","m",1,int.MaxValue) };
            var rollers = new[] { ("b","m",1), ("Y","m",int.MaxValue) };
            var first = Match(Pallets, sockets, rollers).Plan;
            Assert.AreEqual("a", sockets[0].Item1);
            Assert.AreEqual("b", rollers[0].Item1);
            CollectionAssert.AreEqual(new[] { ("Z","Y"), ("a","b") }, first.Assignments);
            CollectionAssert.AreEqual(first.Assignments,
                Match(Pallets, sockets.Reverse().ToArray(), rollers.Reverse().ToArray()).Plan.Assignments);
        }

        [Test]
        public void ChecksDeclarationBeforeInputs()
        {
            var unknown = Match(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            var blocked = Match(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Plan);
        }

        [Test]
        public void RejectsInvalidDefinitions()
        {
            var s = new[] { ("A","m",1,2) };
            var r = new[] { ("1","m",1) };
            Assert.Throws<ArgumentNullException>(() => Match(Pallets, null, r));
            Assert.Throws<ArgumentNullException>(() => Match(Pallets, s, null));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { s[0], s[0] }, r));
            Assert.Throws<ArgumentException>(() => Match(Pallets, s, new[] { r[0], r[0] }));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { ("A","m",2,1) }, r));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { ("A","m",0,1) }, r));
            Assert.Throws<ArgumentException>(() => Match(Pallets, s, new[] { ("1","m",-1) }));
            Assert.Throws<ArgumentException>(() => Match(Pallets, s, new[] { ("1"," ",1) }));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { ("","m",1,2) }, r));
        }
    }
}
