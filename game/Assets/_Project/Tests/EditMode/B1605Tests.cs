using Game.Gameplay;
using NUnit.Framework;
using F = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.PalletFreeRectangle;

namespace Game.Tests.EditMode
{
    public class B1605Tests
    {
        [Test]
        public void DeclarationPrecedesGeometry()
        {
            Assert.AreEqual(Status.Unknown, Find(null, 0, 0, null, 0, 0).Status);
            Assert.AreEqual(Status.Unknown, Find((F)9, 0, 0, null, 0, 0).Status);
            Assert.AreEqual(Status.Incompatible, Find(F.None, 0, 0, null, 0, 0).Status);
        }

        [Test]
        public void FragmentedFloorNeedsBothEdgeCoordinatesAfterRemoval()
        {
            var rear = new Rect(0, 0, 3000, 500);
            var left = new Rect(0, 500, 500, 1500);
            var divider = new Rect(1500, 500, 500, 1500);
            var plan = new[] { divider, rear, left };
            var blocked = Find(F.Pallets, 3000, 2000, plan, 1200, 1000);
            Assert.AreEqual(Status.NoSpace, blocked.Status);
            Assert.IsNull(blocked.Placement);
            CollectionAssert.AreEqual(new[] { divider, rear, left }, plan);

            var free = Find(F.Pallets, 3000, 2000, new[] { rear, left }, 1200, 1000);
            Assert.AreEqual(Status.Found, free.Status);
            Assert.AreEqual(new Rect(500, 500, 1200, 1000), free.Placement);
        }

        [Test]
        public void FirstRowThenLeftmostWithoutRotation()
        {
            var plan = new[] { new Rect(0, 0, 2, 1), new Rect(3, 0, 1, 1) };
            Assert.AreEqual(new Rect(2, 0, 1, 1), Find(F.Pallets, 5, 2, plan, 1, 1).Placement);
            Assert.AreEqual(Status.NoSpace, Find(F.Pallets, 1, 2, new Rect[0], 2, 1).Status);
            Assert.AreEqual(new Rect(0, 0, 1, 2), Find(F.Pallets, 1, 2, new Rect[0], 1, 2).Placement);
        }

        [Test]
        public void RejectsInvalidPlansAndHandlesIntBoundary()
        {
            const int max = int.MaxValue;
            var r = new Rect(0, 0, 1, 1);
            Assert.AreEqual(Status.InvalidInput, Find(F.Pallets, 1, 1, null, 1, 1).Status);
            Assert.AreEqual(Status.InvalidInput, Find(F.Pallets, 1, 1, new[] { r, r }, 1, 1).Status);
            Assert.AreEqual(Status.InvalidInput, Find(F.Pallets, 1, 1, new Rect[0], 0, 1).Status);
            foreach (var bad in new[] { default(Rect), new Rect(-1, 0, 1, 1), new Rect(max, 0, 1, 1), new Rect(0, max, 1, 1) })
                Assert.AreEqual(Status.InvalidInput, Find(F.Pallets, max, max, new[] { bad }, 1, 1).Status);
            Assert.AreEqual(new Rect(1, 0, max - 1, max),
                Find(F.Pallets, max, max, new[] { r }, max - 1, max).Placement);
        }
    }
}
