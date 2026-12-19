using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LibraryRunHold;

namespace Game.Tests
{
    // WORKING_VALUE: all scenario inputs are fictional.
    public sealed class B8601Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void TypicalExactResult()
        {
            var result = Allocate(Pallets, 2, 600, 720, new[] {
                new Reservation("r-b", 610),
                new Reservation("r-a", 610),
                new Reservation("r-c", 600),
                new Reservation("r-d", 650),
                new Reservation("r-out-end", 720),
                new Reservation("r-out-before", 599)
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(Outcome.Success, result.Result);
            Assert.AreEqual("r-c,r-a", string.Join(",", result.Served));
            Assert.AreEqual("r-b,r-d", string.Join(",", result.Waiting));
        }

        [Test]
        public void LastCopyTwoReaders()
        {
            var result = Allocate(Pallets, 1, 600, 660, new[] {
                new Reservation("zenon", 630),
                new Reservation("ania", 630)
            });
            Assert.AreEqual(Outcome.Success, result.Result);
            Assert.AreEqual("ania", string.Join(",", result.Served));
            Assert.AreEqual("zenon", string.Join(",", result.Waiting));
        }

        [Test]
        public void WindowBoundaries()
        {
            var result = Allocate(Pallets, 5, 600, 660, new[] {
                new Reservation("in-start", 600),
                new Reservation("in-end", 659),
                new Reservation("out-end", 660),
                new Reservation("out-before", 599)
            });
            Assert.AreEqual(Outcome.Success, result.Result);
            Assert.AreEqual("in-start,in-end", string.Join(",", result.Served));
            Assert.AreEqual(0, result.Waiting.Count);
        }

        [Test]
        public void CargoFitVerdicts()
        {
            var unknown = Allocate(null, 1, 0, 10, new[] { new Reservation("a", 0) });
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.AreEqual(Outcome.NotEvaluated, unknown.Result);
            Assert.IsNull(unknown.Served);
            Assert.IsNull(unknown.Waiting);

            var incompatible = Allocate(CargoFit.Feature.None, 1, 0, 10, new[] { new Reservation("a", 0) });
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.AreEqual(Outcome.NotEvaluated, incompatible.Result);
            Assert.IsNull(incompatible.Served);
            Assert.IsNull(incompatible.Waiting);

            Assert.AreEqual(CargoFit.Verdict.Unknown,
                Allocate((CargoFit.Feature)128, 1, 0, 10, Array.Empty<Reservation>()).Status);

            var extra = Allocate(Pallets | CargoFit.Feature.Refrigeration, 1, 0, 10,
                new[] { new Reservation("a", 0) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, extra.Status);
            Assert.AreEqual(Outcome.Success, extra.Result);
            Assert.AreEqual("a", string.Join(",", extra.Served));
        }

        [Test]
        public void InvalidData()
        {
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, 1, 0, 10, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, -1, 0, 10,
                Array.Empty<Reservation>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, 1, -1, 10,
                Array.Empty<Reservation>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, 1, 10, 10,
                Array.Empty<Reservation>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, 1, 20, 10,
                Array.Empty<Reservation>()));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, 1, 0, 10, new[] {
                new Reservation("a", 0), new Reservation("a", 1)
            }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, 1, 0, 10, new[] {
                new Reservation(" ", 0)
            }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, 1, 0, 10, new[] {
                new Reservation("a", -1)
            }));
        }

        [Test]
        public void NoCopiesIsNoSolution()
        {
            var result = Allocate(Pallets, 0, 600, 660, new[] {
                new Reservation("b", 610),
                new Reservation("a", 610)
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(Outcome.NoSolution, result.Result);
            Assert.AreEqual(0, result.Served.Count);
            Assert.AreEqual("a,b", string.Join(",", result.Waiting));
        }

        [Test]
        public void RepeatableOrdinalOrderPreservesInput()
        {
            var input = new[] {
                new Reservation("a", 7),
                new Reservation("Z", 7),
                new Reservation("z", 6)
            };
            for (int i = 0; i < 2; i++)
            {
                var result = Allocate(Pallets, 2, 0, 100, input);
                Assert.AreEqual("z,Z", string.Join(",", result.Served));
                Assert.AreEqual("a", string.Join(",", result.Waiting));
                Assert.AreEqual("a,Z,z", string.Join(",", input.Select(r => r.Id)));
            }
        }
    }
}
