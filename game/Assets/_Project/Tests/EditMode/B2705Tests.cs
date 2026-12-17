using System.Collections.Generic;
using Game.Gameplay;
using D = Game.Gameplay.GrainWash.Decision;
using V = Game.Gameplay.CargoFit.Verdict;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2705Tests
    {
        // WORKING_VALUE
        private const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;
        private static readonly Dictionary<(string, string), GrainWash.Rule> Matrix =
            new Dictionary<(string, string), GrainWash.Rule>
            {
                { ("owies", "zyto"), GrainWash.Rule.WashRequired },
                { ("zyto", "owies"), GrainWash.Rule.Forbidden },
                { ("owies", "owies"), GrainWash.Rule.Allowed }
            };

        [Test]
        public void BeforeUnload()
        {
            var actual = GrainWash.Check(Bulk, "owies", "zyto", 100, 99, 120, Matrix);
            Assert.That(actual.Fit, Is.EqualTo(V.Compatible));
            Assert.That(actual.Result, Is.EqualTo(D.WashRequired));
        }

        [Test]
        public void AtUnload()
        {
            var actual = GrainWash.Check(Bulk, "owies", "zyto", 100, 100, 120, Matrix);
            Assert.That(actual.Fit, Is.EqualTo(V.Compatible));
            Assert.That(actual.Result, Is.EqualTo(D.Allowed));
        }

        [Test]
        public void BetweenLoads()
        {
            var actual = GrainWash.Check(Bulk, "owies", "zyto", 100, 110, 120, Matrix);
            Assert.That(actual.Fit, Is.EqualTo(V.Compatible));
            Assert.That(actual.Result, Is.EqualTo(D.Allowed));
        }

        [Test]
        public void AtLoading()
        {
            var actual = GrainWash.Check(Bulk, "owies", "zyto", 100, 120, 120, Matrix);
            Assert.That(actual.Fit, Is.EqualTo(V.Compatible));
            Assert.That(actual.Result, Is.EqualTo(D.Allowed));
        }

        [Test]
        public void AfterLoading()
        {
            var actual = GrainWash.Check(Bulk, "owies", "zyto", 100, 121, 120, Matrix);
            Assert.That(actual.Fit, Is.EqualTo(V.Compatible));
            Assert.That(actual.Result, Is.EqualTo(D.WashRequired));
        }

        [Test]
        public void NoWash()
        {
            var actual = GrainWash.Check(Bulk, "owies", "zyto", 100, null, 120, Matrix);
            Assert.That(actual.Fit, Is.EqualTo(V.Compatible));
            Assert.That(actual.Result, Is.EqualTo(D.WashRequired));
        }

        [Test]
        public void NegativeWash()
        {
            var actual = GrainWash.Check(Bulk, "owies", "zyto", 100, -1, 120, Matrix);
            Assert.That(actual.Fit, Is.EqualTo(V.Compatible));
            Assert.That(actual.Result, Is.EqualTo(D.InvalidInput));
        }

        [Test]
        public void ReverseForbiddenEvenAfterWash()
        {
            var actual = GrainWash.Check(Bulk, "zyto", "owies", 100, 110, 120, Matrix);
            Assert.That(actual.Fit, Is.EqualTo(V.Compatible));
            Assert.That(actual.Result, Is.EqualTo(D.Forbidden));
        }

        [Test]
        public void AllowedWithoutWash()
        {
            var actual = GrainWash.Check(Bulk, "owies", "owies", 100, null, 120, Matrix);
            Assert.That(actual.Fit, Is.EqualTo(V.Compatible));
            Assert.That(actual.Result, Is.EqualTo(D.Allowed));
        }

        [Test]
        public void CaseSensitiveIds()
        {
            var actual = GrainWash.Check(Bulk, "OWIES", "zyto", 100, null, 120, Matrix);
            Assert.That(actual.Fit, Is.EqualTo(V.Compatible));
            Assert.That(actual.Result, Is.EqualTo(D.MissingRule));
        }

        [Test]
        public void MissingPair()
        {
            var actual = GrainWash.Check(Bulk, "zyto", "zyto", 100, 110, 120, Matrix);
            Assert.That(actual.Fit, Is.EqualTo(V.Compatible));
            Assert.That(actual.Result, Is.EqualTo(D.MissingRule));
        }

        [Test]
        public void ReversedTimes()
        {
            var actual = GrainWash.Check(Bulk, "owies", "zyto", 121, null, 120, Matrix);
            Assert.That(actual.Fit, Is.EqualTo(V.Compatible));
            Assert.That(actual.Result, Is.EqualTo(D.InvalidInput));
        }

        [Test]
        public void BlankId()
        {
            var actual = GrainWash.Check(Bulk, " ", "zyto", 100, null, 120, Matrix);
            Assert.That(actual.Fit, Is.EqualTo(V.Compatible));
            Assert.That(actual.Result, Is.EqualTo(D.InvalidInput));
        }

        [Test]
        public void EqualAtMaxMinute()
        {
            var actual = GrainWash.Check(Bulk, "owies", "zyto", long.MaxValue, long.MaxValue, long.MaxValue, Matrix);
            Assert.That(actual.Fit, Is.EqualTo(V.Compatible));
            Assert.That(actual.Result, Is.EqualTo(D.Allowed));
        }

        [Test]
        public void NegativeUnload()
        {
            var actual = GrainWash.Check(Bulk, "owies", "zyto", -1, null, 120, Matrix);
            Assert.That(actual.Fit, Is.EqualTo(V.Compatible));
            Assert.That(actual.Result, Is.EqualTo(D.InvalidInput));
        }

        [Test]
        public void NullMatrix()
        {
            var actual = GrainWash.Check(Bulk, "owies", "zyto", 100, null, 120, null);
            Assert.That(actual.Fit, Is.EqualTo(V.Compatible));
            Assert.That(actual.Result, Is.EqualTo(D.InvalidInput));
        }

        [Test]
        public void UnknownSkipsValidation()
        {
            var actual = GrainWash.Check(null, null, null, -1, null, -1, null);
            Assert.That(actual.Fit, Is.EqualTo(V.Unknown));
            Assert.That(actual.Result, Is.Null);
        }

        [Test]
        public void IncompatibleSkipsValidation()
        {
            var actual = GrainWash.Check(CargoFit.Feature.None, null, null, -1, null, -1, null);
            Assert.That(actual.Fit, Is.EqualTo(V.Incompatible));
            Assert.That(actual.Result, Is.Null);
        }
    }
}
