using Game.Gameplay;
using static Game.Gameplay.QuarryDetour;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2508Tests
    {
        // WORKING_VALUE: all fixture inputs and distances.
        private static Segment Free(long meters) => new Segment(meters, Limit.Unlimited);
        private static readonly Segment BridgeLimit = new Segment(200, Limit.Restricted, 30000);
        private static readonly Route Short = new Route("most", Free(1800), BridgeLimit, Free(1000));
        private static readonly Route Detour = new Route("objazd", Free(1200), new Segment(3000, Limit.Restricted, 32000));
        private static readonly Route Longer = new Route("daleka", Free(5000));
        private static readonly Route Uncertain = new Route("brak", new Segment(100, Limit.Unknown));

        [Test]
        public void Bridge()
        {
            Assert.That(Find(CargoFit.Feature.LooseBulk, 32000, new Route[] { Short, Detour, Longer }),
                Is.EqualTo((Status.Found, "objazd", 4200L)));
        }

        [Test]
        public void UnknownCargo()
        {
            Assert.That(Find(null, 32000, new Route[] { Detour }),
                Is.EqualTo((Status.Unknown, (string)null, 0L)));
        }

        [Test]
        public void EmptyCargo()
        {
            Assert.That(Find(CargoFit.Feature.None, 32000, new Route[] { Detour }),
                Is.EqualTo((Status.Incompatible, (string)null, 0L)));
        }

        [Test]
        public void Blocked()
        {
            Assert.That(Find(CargoFit.Feature.LooseBulk, 32000, new Route[] { Short }),
                Is.EqualTo((Status.NoRoute, (string)null, 0L)));
        }

        [Test]
        public void Missing()
        {
            Assert.That(Find(CargoFit.Feature.LooseBulk, 32000, new Route[] { Uncertain }),
                Is.EqualTo((Status.MissingLimit, (string)null, 0L)));
        }

        [Test]
        public void Confirmed()
        {
            Assert.That(Find(CargoFit.Feature.LooseBulk, 32000, new Route[] { Uncertain, Detour }),
                Is.EqualTo((Status.Found, "objazd", 4200L)));
        }

        [Test]
        public void Tie()
        {
            Assert.That(Find(CargoFit.Feature.LooseBulk, 32000, new Route[] { Detour, new Route("Z", Free(4200)) }),
                Is.EqualTo((Status.Found, "Z", 4200L)));
        }

        [Test]
        public void BadGross()
        {
            Assert.That(Find(CargoFit.Feature.LooseBulk, 0, new Route[] { Detour }),
                Is.EqualTo((Status.InvalidInput, (string)null, 0L)));
        }

        [Test]
        public void Duplicate()
        {
            Assert.That(Find(CargoFit.Feature.LooseBulk, 32000, new Route[] { Detour, Detour }),
                Is.EqualTo((Status.InvalidInput, (string)null, 0L)));
        }

        [Test]
        public void Overflow()
        {
            Assert.That(Find(CargoFit.Feature.LooseBulk, 32000, new Route[] { new Route("x", Free(long.MaxValue), Free(1)) }),
                Is.EqualTo((Status.InvalidInput, (string)null, 0L)));
        }

        [Test]
        public void Conflict()
        {
            Assert.That(Find(CargoFit.Feature.LooseBulk, 32000, new Route[] { new Route("x", new Segment(1, Limit.Unlimited, 2)) }),
                Is.EqualTo((Status.InvalidInput, (string)null, 0L)));
        }

        [Test]
        public void Empty()
        {
            Assert.That(Find(CargoFit.Feature.LooseBulk, 32000, new Route[] {  }),
                Is.EqualTo((Status.NoRoute, (string)null, 0L)));
        }

        [Test]
        public void BlockedUnknown()
        {
            Assert.That(Find(CargoFit.Feature.LooseBulk, 32000, new Route[] { new Route("x", new Segment(1, Limit.Unknown), BridgeLimit) }),
                Is.EqualTo((Status.NoRoute, (string)null, 0L)));
        }

    }
}
