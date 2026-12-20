using System;
using NUnit.Framework;
using F = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.ChillExposureSum;

namespace Game.Tests.EditMode
{
    public sealed class B1709Tests
    {
        private static void Check(string name, Status expected, Sample[] samples,
            long? cold = null, long? heat = null, F? declared = F.Refrigeration,
            long from = 10, long to = 20, int min = 20, int max = 80)
        {
            var before = (Sample[])samples?.Clone();
            var actual = Calculate(declared, from, to, min, max, samples);
            Assert.AreEqual(expected, actual.State, name);
            Assert.AreEqual(cold, actual.Cold, name);
            Assert.AreEqual(heat, actual.Heat, name);
            if (samples != null) CollectionAssert.AreEqual(before, samples, name);
        }

        // WORKING_VALUE
        private readonly Sample[] data = { new(13, 20, 85), new(10, 13, 10) };

        [Test]
        public void Exposure_null() =>
            Check("null", Status.Unknown, data, declared: null);

        [Test]
        public void Exposure_None() =>
            Check("None", Status.Incompatible, data, declared: F.None);

        [Test]
        public void Exposure_Refrigeration() =>
            Check("Refrigeration", Status.Complete, data, 30, 35);

        [Test]
        public void Exposure_reverse() =>
            Check("reverse", Status.Complete, new Sample[] { data[1], data[0] }, 30, 35);

        [Test]
        public void Exposure_equal() =>
            Check("equal", Status.Complete, new Sample[] { new(10, 15, 19), new(15, 20, 81) }, 5, 5);

        [Test]
        public void Exposure_clip() =>
            Check("clip", Status.Complete, new Sample[] { new(0, 10, 99), new(9, 12, 10), new(12, 21, 81) }, 20, 8);

        [Test]
        public void Exposure_bounds() =>
            Check("bounds", Status.Complete, new Sample[] { new(10, 15, 20), new(15, 20, 80) }, 0, 0);

        [Test]
        public void Exposure_gap() =>
            Check("gap", Status.Incomplete, new Sample[] { new(10, 12, 10), data[0] });

        [Test]
        public void Exposure_start() =>
            Check("start", Status.Incomplete, new Sample[] { data[0] });

        [Test]
        public void Exposure_end() =>
            Check("end", Status.Incomplete, new Sample[] { data[1] });

        [Test]
        public void Exposure_empty() =>
            Check("empty", Status.Incomplete, Array.Empty<Sample>());

        [Test]
        public void Exposure_overlap() =>
            Check("overlap", Status.Invalid, new Sample[] { new(10, 14, 10), data[0] });

        [Test]
        public void Exposure_duplicate() =>
            Check("duplicate", Status.Invalid, new Sample[] { data[0], data[0] });

        [Test]
        public void Exposure_missing() =>
            Check("missing", Status.Invalid, null);

        [Test]
        public void Exposure_window() =>
            Check("window", Status.Invalid, data, to: 10);

        [Test]
        public void Exposure_band() =>
            Check("band", Status.Invalid, data, min: 81);

        [Test]
        public void Exposure_duration() =>
            Check("duration", Status.Invalid, new Sample[] { new(11, 11, 0) });

        [Test]
        public void Exposure_negative() =>
            Check("negative", Status.Invalid, new Sample[] { new(-1, 20, 0) });

        [Test]
        public void Exposure_gate() =>
            Check("gate", Status.Unknown, null, declared: (F)8);

        [Test]
        public void Exposure_wide() =>
            Check("wide", Status.Complete, new Sample[] { new(10, 20, int.MinValue) }, 42949672950L, 0, min: int.MaxValue, max: int.MaxValue);

        [Test]
        public void Exposure_product() =>
            Check("product", Status.Overflow, new Sample[] { new(0, long.MaxValue, 82) }, from: 0, to: long.MaxValue);

        [Test]
        public void Exposure_sum() =>
            Check("sum", Status.Overflow, new Sample[] { new(0, 1, 18), new(1, long.MaxValue, 19) }, from: 0, to: long.MaxValue);
    }
}
