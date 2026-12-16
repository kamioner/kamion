using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B1017Tests
    {
        // WORKING_VALUE: fictional gates of the same plant.
        readonly CompanyDirectory directory = new CompanyDirectory(CompanyDirectory.Schema, new[]
        {
            new CompanyDirectory.Gate("r", "c", "A", "Zakład", 771234.125, 612345.375, 141.25),
            new CompanyDirectory.Gate("r", "c", "B", "Zakład", 771299.625, 612301.875, 142.5)
        });

        [TestCase("B", 771299.625, 612301.875, 142.5)]
        [TestCase("A", 771234.125, 612345.375, 141.25)]
        public void PreservesExactGateAndPosition(string gate, double east, double north, double height)
        {
            Assert.That(GateWaypoint.TryCreate(directory, "r", "c", gate, out var point), Is.True);
            Assert.That(point.RegionId, Is.EqualTo("r"));
            Assert.That(point.CompanyId, Is.EqualTo("c"));
            Assert.That(point.GateId, Is.EqualTo(gate));
            Assert.That(point.GlobalPosition, Is.EqualTo((east, north, height)));
        }

        [TestCase("x", "c", "A")]
        [TestCase("r", "x", "A")]
        [TestCase("r", "c", "Z")]
        [TestCase("r", "c", "a")]
        [TestCase("r", "c", null)]
        public void MissingKeyReturnsNoWaypoint(string region, string company, string gate)
        {
            Assert.That(GateWaypoint.TryCreate(directory, region, company, gate, out var point), Is.False);
            Assert.That(point, Is.Null);
        }
    }
}
