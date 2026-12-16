using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class Wave26B702Tests
    {
        // WORKING_VALUE: synthetic keys, company names and coordinates.
        static readonly (string, string, string) Target = ("r", "f", "B");
        static readonly CompanyDirectory Directory = new CompanyDirectory(CompanyDirectory.Schema, new[]
        {
            new CompanyDirectory.Gate("r", "f", "A", "Skład Lipowy", 1, 2, 3),
            new CompanyDirectory.Gate("s", "f", "B", "Skład Lipowy", 4, 5, 6),
            new CompanyDirectory.Gate("r", "g", "B", "Magazyn", 7, 8, 9),
            new CompanyDirectory.Gate("r", "f", "B", "Skład Lipowy", 10.25, 11.5, 12.75)
        });

        [TestCase("r", "f", "A")]
        [TestCase("s", "f", "B")]
        [TestCase("r", "g", "B")]
        [TestCase("r", "f", "b")]
        public void WrongEntranceKeepsDestinationAndBlocksUnload(string region, string company, string gate)
        {
            var result = GateRedirect.Evaluate(Directory, Target, (region, company, gate));
            Assert.AreEqual(GateRedirect.State.WrongGate, result.Status);
            StringAssert.Contains("Skład Lipowy", result.Hint);
            StringAssert.Contains("bramy B", result.Hint);
            Assert.AreEqual((10.25, 11.5, 12.75), result.NavigationPoint);
            Assert.AreEqual(UnloadGate.Result.WrongDock, UnloadGate.Evaluate(result.DockMatches, true, true, true));
        }

        [Test]
        public void ArrivalClearsWarningAndKeepsManeuverChecks()
        {
            var arrival = GateRedirect.Evaluate(Directory, Target, Target);
            Assert.AreEqual(GateRedirect.State.CorrectGate, arrival.Status);
            Assert.IsEmpty(arrival.Hint);
            Assert.AreEqual(UnloadGate.Result.Moving, UnloadGate.Evaluate(arrival.DockMatches, true, false, true));
            Assert.AreEqual(UnloadGate.Result.Ready, UnloadGate.Evaluate(arrival.DockMatches, true, true, true));
        }

        [Test]
        public void IdenticalUnknownKeysCannotAuthorizeUnload()
        {
            var missing = ("r", "f", "C");
            var result = GateRedirect.Evaluate(Directory, missing, missing);
            Assert.AreEqual(GateRedirect.State.NoData, result.Status);
            StringAssert.Contains("Brak danych", result.Hint);
            Assert.IsNull(result.NavigationPoint);
            Assert.IsFalse(result.DockMatches);
        }
    }
}
