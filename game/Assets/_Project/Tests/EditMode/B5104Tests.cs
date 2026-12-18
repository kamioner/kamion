using System;
using NUnit.Framework;
using Game.Gameplay;
using Covers = Game.Gameplay.FencingCovers;

namespace Game.Tests.EditMode
{
    // Wymiary przykładów w mm, WORKING_VALUE.
    public class B5104Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(9, 5, 1, 6, 11, 2, 2, 5, 5)]
        [TestCase(10, 5, 1, 6, 13, 3, 2, 1, 7)]
        [TestCase(5, 5, 4, 6, 6, 1, 1, 0, 0)]
        [TestCase(1, 5, 0, 6, 12, 1, 1, 6, 6)]
        [TestCase(10, 5, 0, 6, 12, 2, 1, 0, 0)]
        [TestCase(int.MaxValue, 1, 0, 1, 1, int.MaxValue, int.MaxValue, 0, 0)]
        public void CutsWholeStrips(int width, int strip, int overlap, int length, int roll,
            int strips, int rolls, int first, int last)
        {
            var answer = Covers.Calculate(Pallets, width, strip, overlap, length, roll);
            Assert.AreEqual(Covers.Status.Success, answer.Status);
            var plan = answer.Result;
            Assert.AreEqual(strips, plan.StripCount);
            Assert.AreEqual(rolls, plan.RollCount);
            Assert.AreEqual(first, plan.RemainderMm(0));
            Assert.AreEqual(last, plan.RemainderMm(rolls - 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => plan.RemainderMm(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => plan.RemainderMm(rolls));
        }

        [TestCase(9, 5, 5, 6, 11)]
        [TestCase(9, 5, 6, 6, 11)]
        [TestCase(9, 5, -1, 6, 11)]
        [TestCase(0, 5, 1, 6, 11)]
        [TestCase(9, 0, 0, 6, 11)]
        [TestCase(9, 5, 1, -1, 11)]
        [TestCase(9, 5, 1, 6, 0)]
        public void InvalidDimensions(int width, int strip, int overlap, int length, int roll)
        {
            var answer = Covers.Calculate(Pallets, width, strip, overlap, length, roll);
            Assert.AreEqual(Covers.Status.InvalidInput, answer.Status);
            Assert.IsNull(answer.Result);
        }

        [Test]
        public void CannotJoinShortLengths()
        {
            var answer = Covers.Calculate(Pallets, 9, 5, 1, 6, 5);
            Assert.AreEqual(Covers.Status.NoSolution, answer.Status);
            Assert.IsNull(answer.Result);
        }

        [Test]
        public void MissingDeclaration()
        {
            var answer = Covers.Calculate(null, 9, 5, 1, 6, 11);
            Assert.AreEqual(Covers.Status.Unknown, answer.Status);
            Assert.IsNull(answer.Result);
        }

        [Test]
        public void MissingPallets()
        {
            var answer = Covers.Calculate(CargoFit.Feature.None, 9, 5, 1, 6, 11);
            Assert.AreEqual(Covers.Status.Incompatible, answer.Status);
            Assert.IsNull(answer.Result);
        }
    }
}
