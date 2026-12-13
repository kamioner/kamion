using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class Wave15TrailerMatchTests
    {
        // WORKING_VALUE: synthetic trailer IDs.
        const string Assigned = "TR-01";
        const string Other = "TR-02";

        [TestCase(Assigned, Assigned, true, true)]
        [TestCase(Assigned, Assigned, false, false)]
        [TestCase(Assigned, Other, true, false)]
        [TestCase(Assigned, Other, false, false)]
        [TestCase(Assigned, "tr-01", true, false)]
        [TestCase(Assigned, "TR-01 ", true, false)]
        [TestCase(null, null, true, false)]
        [TestCase("", "", true, false)]
        [TestCase(" ", " ", true, false)]
        [TestCase(null, Assigned, true, false)]
        [TestCase(Assigned, null, true, false)]
        public void RequiresClosedWheelAndExactNonBlankIds(
            string requiredId, string observedId, bool coupled, bool expected)
        {
            Assert.That(TrailerMatch.IsReady(requiredId, observedId, coupled), Is.EqualTo(expected));
        }

        [Test]
        public void AtRest_ChangesTakeEffectWithoutRecoupling()
        {
            const bool coupled = true;
            Assert.That(TrailerMatch.IsReady(Assigned, Assigned, coupled), Is.True);
            Assert.That(TrailerMatch.IsReady(Assigned, Other, coupled), Is.False);
            Assert.That(TrailerMatch.IsReady(Other, Other, coupled), Is.True);
            Assert.That(TrailerMatch.IsReady(Other, null, coupled), Is.False);
        }
    }
}
