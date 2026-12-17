using NUnit.Framework;
using static Game.Gameplay.LibraryLockerFit;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    public class B3310Tests
    {
        // WORKING_VALUE: all sample dimensions in mm.
        static readonly Size Box = new Size(4, 3, 2);

        static Locker Free(string id, int w, int d, int h) =>
            new Locker(id, new Size(w, d, h), true);

        [Test]
        public void Exact()
        {
            var result = Select(Feature.Pallets, Box, new[] {
                Free("A", 4, 3, 2)
            });
            Assert.AreEqual((Outcome.Found, "A", false), result);
        }

        [Test]
        public void Smallest()
        {
            var result = Select(Feature.Pallets, Box, new[] {
                Free("A", 5, 3, 2),
                new Locker("B", Box, false),
                Free("C", 3, 4, 2),
                Free("D", 4, 4, 2)
            });
            Assert.AreEqual((Outcome.Found, "C", true), result);
        }

        [Test]
        public void HeightSwapForbidden()
        {
            var result = Select(Feature.Pallets, Box, new[] {
                Free("A", 2, 3, 4)
            });
            Assert.AreEqual((Outcome.NoFit, (string)null, false), result);
        }

        [Test]
        public void TooLow()
        {
            var result = Select(Feature.Pallets, Box, new[] {
                Free("A", 8, 8, 1)
            });
            Assert.AreEqual((Outcome.NoFit, (string)null, false), result);
        }

        [Test]
        public void Occupied()
        {
            var result = Select(Feature.Pallets, Box, new[] {
                new Locker("A", Box, false)
            });
            Assert.AreEqual((Outcome.NoFit, (string)null, false), result);
        }

        [Test]
        public void Empty()
        {
            var result = Select(Feature.Pallets, Box, System.Array.Empty<Locker>());
            Assert.AreEqual((Outcome.NoFit, (string)null, false), result);
        }

        [Test]
        public void Ordinal()
        {
            var result = Select(Feature.Pallets, Box, new[] {
                Free("a", 4, 3, 2),
                Free("Z", 3, 4, 2)
            });
            Assert.AreEqual((Outcome.Found, "Z", true), result);
        }

        [Test]
        public void ReverseOrder()
        {
            var result = Select(Feature.Pallets, Box, new[] {
                Free("Z", 3, 4, 2),
                Free("a", 4, 3, 2)
            });
            Assert.AreEqual((Outcome.Found, "Z", true), result);
        }

        [Test]
        public void BothOrientations()
        {
            var result = Select(Feature.Pallets, Box, new[] {
                Free("A", 4, 4, 2)
            });
            Assert.AreEqual((Outcome.Found, "A", false), result);
        }

        [Test]
        public void WideProduct()
        {
            var result = Select(Feature.Pallets, Box, new[] {
                Free("A", 50000, 50000, 3),
                Free("B", 5, 5, 2)
            });
            Assert.AreEqual((Outcome.Found, "B", false), result);
        }

        [Test]
        public void Missing()
        {
            var result = Select(null, default, null);
            Assert.AreEqual((Outcome.Unknown, (string)null, false), result);
        }

        [Test]
        public void NoPallets()
        {
            var result = Select(Feature.None, default, null);
            Assert.AreEqual((Outcome.Incompatible, (string)null, false), result);
        }

        [Test]
        public void NullList()
        {
            var result = Select(Feature.Pallets, Box, null);
            Assert.AreEqual((Outcome.InvalidData, (string)null, false), result);
        }

        [Test]
        public void Blank()
        {
            var result = Select(Feature.Pallets, Box, new[] {
                Free("A", 4, 3, 2),
                Free(" ", 4, 3, 2)
            });
            Assert.AreEqual((Outcome.InvalidData, (string)null, false), result);
        }

        [Test]
        public void Duplicate()
        {
            var result = Select(Feature.Pallets, Box, new[] {
                Free("A", 4, 3, 2),
                Free("A", 3, 4, 2)
            });
            Assert.AreEqual((Outcome.InvalidData, (string)null, false), result);
        }

        [Test]
        public void Negative()
        {
            var result = Select(Feature.Pallets, Box, new[] {
                Free("A", 4, -3, 2)
            });
            Assert.AreEqual((Outcome.InvalidData, (string)null, false), result);
        }

        [Test]
        public void Zero()
        {
            var result = Select(Feature.Pallets, new Size(4, 3, 0), System.Array.Empty<Locker>());
            Assert.AreEqual((Outcome.InvalidData, (string)null, false), result);
        }

        [Test]
        public void Overflow()
        {
            var result = Select(Feature.Pallets, Box, new[] {
                Free("A", int.MaxValue, int.MaxValue, 3)
            });
            Assert.AreEqual((Outcome.InvalidData, (string)null, false), result);
        }

        [Test]
        public void CrateOverflow()
        {
            var result = Select(Feature.Pallets, new Size(int.MaxValue, int.MaxValue, 3), System.Array.Empty<Locker>());
            Assert.AreEqual((Outcome.InvalidData, (string)null, false), result);
        }
    }
}
