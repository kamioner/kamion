using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class KtlContractTests
    {
        // TileLab is deliberately not auto-referenced. Keep the probes in its editor build.
        [TestCase("ReaderRejectsTruncatedHeader", typeof(InvalidDataException))]
        [TestCase("TerrainRejectsEmptyGridBeforeWritingMesh", typeof(ArgumentOutOfRangeException))]
        [TestCase("RoadKeepsCrownAndSignedGrades", null)]
        [TestCase("JunctionRejectsMissingScratchAndClearsOutput", null)]
        [TestCase("BuildingSkipsRoofBelowEaves", null)]
        [TestCase("PointsRequireLibrary", typeof(ArgumentException))]
        [TestCase("ContactRejectsIncompleteProfile", typeof(ArgumentException))]
        [TestCase("SchedulerRequiresStagingRoot", typeof(ArgumentNullException))]
        [TestCase("ProviderRequiresBuildCallback", typeof(ArgumentNullException))]
        [TestCase("SaveMapRejectsMissingSafeStart", typeof(ArgumentException))]
        public void Contract(string name, Type expected)
        {
            var probes = Type.GetType("TileLab.KtlContractProbes, TileLab", true);
            var method = probes.GetMethod(name, BindingFlags.Public | BindingFlags.Static);
            Assert.NotNull(method, name);
            var run = (Action)method.CreateDelegate(typeof(Action));
            if (expected == null) run();
            else Assert.Throws(expected, () => run());
        }
    }
}
