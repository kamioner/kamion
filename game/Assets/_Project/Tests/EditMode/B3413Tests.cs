using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.GritReturnLoad;

namespace Game.Tests.EditMode
{
    public class B3413Tests
    {
        // WORKING_VALUE: fictional distances, times and loads.
        const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;

        static Depot Offer(string id, long kg = 50, string kind = "salt", long travel = 5,
            long service = 5, long leg = 40, long home = 80, long open = 105, long close = 110)
            => new Depot(id, kind, kg, open, close, travel, service, leg, home);

        static void Check(Outcome expected, Depot[] offers, string id = null, long extra = 0,
            CargoFit.Feature? declared = Bulk, long kg = 50, string kind = "salt",
            long start = 100, long direct = 100)
        {
            var result = Plan(declared, kind, kg, start, direct, offers);
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(id, result.DepotId);
            Assert.AreEqual(extra, result.ExtraMeters);
        }

        [Test]
        public void MinimizesBothLegsAndPreservesOrder()
        {
            var offers = new[] { Offer("A", leg: 10, home: 130), Offer("B"), Offer("C", home: 90) };
            Check(Outcome.ViaDepot, offers, "B", 20);
            Assert.AreEqual("A", offers[0].Id);
            Assert.AreEqual("B", offers[1].Id);
        }

        [Test]
        public void TieIsOrdinalInEitherOrder()
        {
            Check(Outcome.ViaDepot, new[] { Offer("a"), Offer("Z") }, "Z", 20);
            Check(Outcome.ViaDepot, new[] { Offer("Z"), Offer("a") }, "Z", 20);
        }

        [Test]
        public void RequiresOneDepotForTheWholeMaterial()
        {
            Check(Outcome.NoDepot, new[] { Offer("A", 30), Offer("B", 20), Offer("C", kind: "sand") });
            Check(Outcome.NoDepot, new Depot[0]);
        }

        [Test]
        public void ZeroGoesDirect()
        {
            Check(Outcome.Direct, new[] { Offer("A") }, kg: 0);
        }

        [Test]
        public void NoWaitingOrStartingAtCloseButFinishAtCloseAllowed()
        {
            Check(Outcome.NoDepot, new[] { Offer("A", travel: 4) });
            Check(Outcome.NoDepot, new[] { Offer("B", travel: 10, service: 0) });
            Check(Outcome.NoDepot, new[] { Offer("C", service: 6) });
            Check(Outcome.ViaDepot, new[] { Offer("D") }, "D", 20);
        }

        [Test]
        public void CargoFitPrecedesPlanning()
        {
            Check(Outcome.Unknown, null, declared: null);
            Check(Outcome.Unknown, null, declared: (CargoFit.Feature)8);
            Check(Outcome.Incompatible, null, declared: CargoFit.Feature.None);
            Check(Outcome.ViaDepot, new[] { Offer("A") }, "A", 20, Bulk | CargoFit.Feature.Pallets);
        }

        [Test]
        public void RejectsBadIdsAndWindowsEvenAfterValidOffer()
        {
            Check(Outcome.InvalidInput, null);
            Check(Outcome.InvalidInput, new[] { Offer("A"), Offer("A") });
            Check(Outcome.InvalidInput, new[] { Offer(" ") });
            Check(Outcome.InvalidInput, new[] { Offer("A", kind: null) });
            Check(Outcome.InvalidInput, new Depot[0], kind: "");
            Check(Outcome.InvalidInput, new[] { Offer("A"), Offer("B", close: 105) });
        }

        [Test]
        public void RejectsNegativeInputs()
        {
            Check(Outcome.InvalidInput, new Depot[0], kg: -1);
            Check(Outcome.InvalidInput, new Depot[0], start: -1);
            Check(Outcome.InvalidInput, new Depot[0], direct: -1);
            Check(Outcome.InvalidInput, new[] { Offer("A", kg: -1) });
            Check(Outcome.InvalidInput, new[] { Offer("A", travel: -1) });
            Check(Outcome.InvalidInput, new[] { Offer("A", service: -1) });
            Check(Outcome.InvalidInput, new[] { Offer("A", leg: -1) });
            Check(Outcome.InvalidInput, new[] { Offer("A", home: -1) });
            Check(Outcome.InvalidInput, new[] { Offer("A", open: -1) });
        }

        [Test]
        public void GuardsSumsAndAcceptsExactLimit()
        {
            Check(Outcome.InvalidInput, new[] { Offer("A", travel: long.MaxValue) });
            Check(Outcome.InvalidInput, new[] { Offer("A", service: long.MaxValue) });
            Check(Outcome.InvalidInput, new[] { Offer("A", home: long.MaxValue) });
            Check(Outcome.ViaDepot, new[] { Offer("A", leg: 0, home: long.MaxValue) },
                "A", long.MaxValue, direct: 0);
            Check(Outcome.ViaDepot, new[] { Offer("A") }, "A", -10, direct: 130);
        }
    }
}
