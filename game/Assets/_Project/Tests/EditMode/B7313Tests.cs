using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BalloonMeetDrying;
using static Game.Gameplay.BalloonMeetDrying.Condition;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // All sample IDs and capacities are WORKING_VALUE.
    public class B7313Tests
    {
        [Test]
        public void SeparateOwnersAndConditionsBeforeRounding()
        {
            var mats = new[]
            {
                new Mat("z", "a", Wet), new Mat("3", "Z", Wet),
                new Mat("2", "Z", Dry), new Mat("1", "Z", Wet),
                new Mat("A", "a", Wet), new Mat("4", "Z", Wet),
                new Mat("5", "Z", Dry)
            };
            var before = mats.ToArray();
            var (status, plan) = Calculate(Pallets | Refrigeration, mats, 3, 2);
            Assert.AreEqual(CargoFit.Verdict.Compatible, status);
            Assert.AreEqual(4, plan.TotalRacks);
            Assert.AreEqual(3, plan.Groups.Count);
            var expected = new[] { "Z/Dry/1/2,5", "Z/Wet/2/1,3,4", "a/Wet/1/A,z" };
            Assert.AreEqual(expected, Describe(plan));
            Assert.AreEqual(expected, Describe(Calculate(Pallets, mats, 3, 2).Result));
            Assert.AreEqual(expected, Describe(Calculate(Pallets, mats.Reverse().ToArray(), 3, 2).Result));
            Assert.AreEqual(before, mats);
        }

        static string[] Describe(Plan plan) => plan.Groups.Select(g =>
            $"{g.OwnerId}/{g.State}/{g.RackCount}/{string.Join(",", g.MatIds)}").ToArray();

        [Test]
        public void EmptyAndExtremeCapacities()
        {
            var empty = Calculate(Pallets, Array.Empty<Mat>(), 1, 1).Result;
            Assert.AreEqual(0, empty.TotalRacks);
            Assert.AreEqual(0, empty.Groups.Count);
            var mats = new[] { new Mat("x", "Z", Dry), new Mat("X", "Z", Dry) };
            Assert.AreEqual(1, Calculate(Pallets, mats, int.MaxValue, 1).Result.TotalRacks);
            Assert.AreEqual(2, Calculate(Pallets, mats, 1, 1).Result.TotalRacks);
        }

        [Test]
        public void TruckVerdictPrecedesManifestValidation()
        {
            var unknown = Calculate(null, null, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var bits = Calculate((CargoFit.Feature)128, Array.Empty<Mat>(), 1, 1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, bits.Status);
            Assert.IsNull(bits.Result);
            var refused = Calculate(None, new[] { new Mat("m", "Z", Wet) }, 1, 1);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, refused.Status);
            Assert.IsNull(refused.Result);
        }

        [Test]
        public void RejectUnknownConditions()
        {
            Assert.Throws<ArgumentException>(() => Calculate(Pallets,
                new[] { new Mat("m", "Z", Unknown) }, 1, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets,
                new[] { new Mat("m", "Z", (Condition)99) }, 1, 1));
        }

        [Test]
        public void RejectInvalidManifestAndCapacities()
        {
            var mats = new[] { new Mat("m", "Z", Dry), new Mat("m", "a", Wet) };
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, mats, 1, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets,
                new[] { new Mat(" ", "Z", Wet) }, 1, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets,
                new[] { new Mat("m", null, Dry) }, 1, 1));
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, null, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, Array.Empty<Mat>(), 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, Array.Empty<Mat>(), 1, -1));
        }
    }
}
