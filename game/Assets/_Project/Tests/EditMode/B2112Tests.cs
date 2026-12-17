using System;
using Game.Gameplay;
using NUnit.Framework;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    public sealed class B2112Tests
    {
        // WORKING_VALUE. Each character represents one unit ID.
        static string[] Ids(string value) => Array.ConvertAll(value.ToCharArray(), c => c.ToString());

        [TestCase("ABCD", "AD", "ABCD", "BC", "")]
        [TestCase("ABCD", "A", "A", "", "")]
        [TestCase("ABCD", "D", "ABCD", "ABC", "")]
        [TestCase("ABCD", "ZY", "", "", "YZ")]
        [TestCase("ABCD", "", "", "", "")]
        [TestCase("", "A", "", "", "A")]
        [TestCase("aABC", "ZBBAx", "aAB", "a", "Zx")]
        public void MinimalPrefix(string lane, string request, string prefix, string aside, string missing)
        {
            var units = Ids(lane);
            var wanted = Ids(request);
            var result = DockTransferLane.Plan(units, wanted, F.Pallets);
            Assert.AreEqual(V.Compatible, result.Status);
            CollectionAssert.AreEqual(Ids(prefix), result.Prefix);
            CollectionAssert.AreEqual(Ids(aside), result.SetAside);
            CollectionAssert.AreEqual(Ids(missing), result.Missing);
            CollectionAssert.AreEqual(Ids(lane), units);
            CollectionAssert.AreEqual(Ids(request), wanted);
        }

        [Test]
        public void Gate()
        {
            CheckBlocked(null, V.Unknown);
            CheckBlocked(F.None, V.Incompatible);
            CheckBlocked((F)8, V.Unknown);
        }

        static void CheckBlocked(F? declared, V expected)
        {
            var result = DockTransferLane.Plan(Ids("AB"), Ids("BZ"), declared);
            Assert.AreEqual(expected, result.Status);
            Assert.IsEmpty(result.Prefix);
            Assert.IsEmpty(result.SetAside);
            Assert.IsEmpty(result.Missing);
        }

        [Test]
        public void InvalidInputs()
        {
            Assert.Throws<ArgumentNullException>(() => DockTransferLane.Plan(null, Ids("A"), F.Pallets));
            Assert.Throws<ArgumentNullException>(() => DockTransferLane.Plan(Ids("A"), null, F.Pallets));
            Assert.Throws<ArgumentException>(() => DockTransferLane.Plan(Ids("ABB"), Ids("A"), F.Pallets));
            Assert.Throws<ArgumentException>(() => DockTransferLane.Plan(Ids(" "), Ids("A"), F.Pallets));
            Assert.Throws<ArgumentException>(() => DockTransferLane.Plan(Ids("A"), new string[] { null }, F.Pallets));
        }
    }
}
