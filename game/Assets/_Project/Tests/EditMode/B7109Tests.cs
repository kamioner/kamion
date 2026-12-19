using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.KilnTileDoor;

namespace Game.Tests.EditMode
{
    public sealed class B7109Tests
    {
        // WORKING_VALUE: synthetic clearances in mm.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        const Orientation Both = Orientation.Original | Orientation.Rotated90;
        static readonly Dimensions Box = new Dimensions("box", 800, 600, 900);
        static readonly Dimensions A = new Dimensions("a", 800, 600, 900);
        static readonly Dimensions B = new Dimensions("b", 600, 800, 900);
        static readonly Dimensions Wide = new Dimensions("A", 800, 800, 900);

        [Test]
        public void ExactFitAndRepeatability()
        {
            var route = new[] { Wide, A };
            var first = Check(Pallets | CargoFit.Feature.LooseBulk, Box, route);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            Assert.AreEqual(Orientation.Original, first.Allowed);
            Assert.AreEqual(first, Check(Pallets | CargoFit.Feature.LooseBulk, Box, route));
            Assert.AreEqual(Wide, route[0]);
            Assert.AreEqual(A, route[1]);
            Assert.AreEqual(Both, Check(Pallets, Box, new[] { Wide }).Allowed);
        }

        [Test]
        public void CannotTurnBetweenOpenings()
        {
            Assert.AreEqual(Orientation.Original, Check(Pallets, Box, new[] { A }).Allowed);
            Assert.AreEqual(Orientation.Rotated90, Check(Pallets, Box, new[] { B }).Allowed);
            Assert.AreEqual(Orientation.None, Check(Pallets, Box, new[] { A, B }).Allowed);
            Assert.AreEqual(Orientation.None, Check(Pallets, Box, new[] { B, A }).Allowed);
        }

        [Test]
        public void NoTiltOrExtraMillimetre()
        {
            Assert.AreEqual(Orientation.None, Check(Pallets, Box, new[] { new Dimensions("h", 900, 900, 899) }).Allowed);
            Assert.AreEqual(Orientation.None, Check(Pallets, Box, new[] { new Dimensions("x", 799, 600, 900) }).Allowed);
            Assert.AreEqual(Orientation.None, Check(Pallets, Box, new[] { new Dimensions("y", 800, 599, 900) }).Allowed);
        }

        [Test]
        public void ExtremeDimensions()
        {
            var box = new Dimensions("max", int.MaxValue, 1, int.MaxValue);
            var door = new Dimensions("min", 1, int.MaxValue, int.MaxValue);
            Assert.AreEqual(Orientation.Rotated90, Check(Pallets, box, new[] { door }).Allowed);
        }

        [Test]
        public void CargoFirst()
        {
            var unknown = Check(null, default, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Allowed);
            var invalid = Check((CargoFit.Feature)int.MaxValue, default, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalid.Status);
            Assert.IsNull(invalid.Allowed);
            var missing = Check(CargoFit.Feature.None, default, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Status);
            Assert.IsNull(missing.Allowed);
        }

        [Test]
        public void InvalidRouteEvenAfterConflict()
        {
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, Box, null));
            Assert.Throws<ArgumentException>(() => Check(Pallets, Box, Array.Empty<Dimensions>()));
            Assert.Throws<ArgumentException>(() => Check(Pallets, Box, new[] { A, B, new Dimensions("a", 1, 1, 1) }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, default, new[] { A }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, Box, new[] { new Dimensions(" ", 1, 1, 1) }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, Box, new[] { new Dimensions(" a", 1, 1, 1) }));
        }

        [Test]
        public void InvalidRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, new Dimensions("x", 0, 1, 1), new[] { A }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, Box, new[] { new Dimensions("y", 1, int.MinValue, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, Box, new[] { A, B, new Dimensions("h", 1, 1, 0) }));
        }
    }
}
