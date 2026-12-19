using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ReliefMapProof;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fikcyjny manifest i historia skanów.
    public class B8810Tests
    {
        private readonly string[] manifest = { "mapa", "legenda" };

        [Test]
        public void ReplaysCopiesAndIgnoresRepeatedStates()
        {
            var scans = new[]
            {
                new Scan("f", "legenda", 1450, true),
                new Scan("a", "mapa", 0, true),
                new Scan("b", "legenda", 1430, true),
                new Scan("c", "legenda", 1431, true),
                new Scan("d", "legenda", 1440, false),
                new Scan("e", "legenda", 1441, false)
            };
            var original = (Scan[])scans.Clone();
            var result = Replay(Feature.Pallets, manifest, scans);
            Assert.That(result.Fit, Is.EqualTo(Verdict.Compatible));
            Assert.That(result.Status, Is.EqualTo(Outcome.CompleteIntervals));
            Assert.That(result.Intervals, Is.EqualTo(new (long, long?)[] { (1430, 1440), (1450, null) }));
            Assert.That(Replay(Feature.Pallets, manifest, scans).Intervals, Is.EqualTo(result.Intervals));
            Assert.That(scans, Is.EqualTo(original));
            Assert.That(manifest, Is.EqualTo(new[] { "mapa", "legenda" }));
        }

        [Test]
        public void LegendRestoredInSameMinuteKeepsOriginalStart()
        {
            var result = Replay(Feature.Pallets, manifest, new[]
            {
                new Scan("1", "mapa", 0, true),
                new Scan("2", "legenda", 0, true),
                new Scan("a", "legenda", 7, true),
                new Scan("Z", "legenda", 7, false),
                new Scan("3", "mapa", long.MaxValue, false)
            });
            Assert.That(result.Intervals, Is.EqualTo(new (long, long?)[] { (0, long.MaxValue) }));
        }

        [Test]
        public void ZeroLengthCompletionIsOmitted()
        {
            var result = Replay(Feature.Pallets, manifest, new[]
            {
                new Scan("1", "mapa", 0, true),
                new Scan("2", "legenda", 1, true),
                new Scan("3", "legenda", 1, false)
            });
            Assert.That(result.Status, Is.EqualTo(Outcome.NeverComplete));
            Assert.That(result.Intervals, Is.Empty);
        }

        [Test]
        public void ChecksFitBeforeReadingInputs()
        {
            var unknown = Replay(null, null, null);
            Assert.That(unknown.Fit, Is.EqualTo(Verdict.Unknown));
            Assert.That(unknown.Status, Is.EqualTo(Outcome.Skipped));
            Assert.That(unknown.Intervals, Is.Empty);
            var incompatible = Replay(Feature.LooseBulk, null, null);
            Assert.That(incompatible.Fit, Is.EqualTo(Verdict.Incompatible));
            Assert.That(incompatible.Status, Is.EqualTo(Outcome.Skipped));
            Assert.That(incompatible.Intervals, Is.Empty);
        }

        [Test]
        public void RejectsInvalidInputsWithoutPartialProof()
        {
            var none = Array.Empty<Scan>();
            Assert.That(Replay(Feature.Pallets, manifest, none).Status, Is.EqualTo(Outcome.NeverComplete));
            Assert.That(Replay(Feature.Pallets, null, none).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Replay(Feature.Pallets, manifest, null).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Replay(Feature.Pallets, Array.Empty<string>(), none).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Replay(Feature.Pallets, new[] { " " }, none).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Replay(Feature.Pallets, new[] { "x", "x" }, none).Status, Is.EqualTo(Outcome.InvalidData));
            foreach (var bad in new[]
            {
                new Scan("3", "Mapa", 4, true),
                new Scan("3", "mapa", -1, true),
                new Scan(" ", "mapa", 4, true),
                new Scan("1", "mapa", 4, false)
            })
            {
                var result = Replay(Feature.Pallets, manifest, new[]
                {
                    new Scan("1", "mapa", 0, true), new Scan("2", "legenda", 1, true), bad
                });
                Assert.That(result.Status, Is.EqualTo(Outcome.InvalidData));
                Assert.That(result.Intervals, Is.Empty);
            }
        }
    }
}
