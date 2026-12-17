using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.RailTrace;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    public class B2408Tests
    {
        // WORKING_VALUE: fictional journey, minutes from the simulation epoch.
        static readonly Event A = new Event(1, "a", Stage.Accepted, 0);
        static readonly Event B = new Event(2, "b", Stage.Loaded, 10);
        static readonly Event C = new Event(3, "c", Stage.Departed, 10);
        static readonly Event D = new Event(4, "d", Stage.Arrived, 45);
        static readonly Event E = new Event(5, "e", Stage.Unloaded, 50);

        static void Check(Feature? declared, Event[] events, Outcome status, Event? last)
        {
            var result = Replay(declared, events);
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(last, result.Last);
        }

        [Test]
        public void DeclarationGatesReplay()
        {
            Check(null, new[] { A }, Outcome.MissingDeclaration, null);
            Check((Feature)8, new[] { A }, Outcome.MissingDeclaration, null);
            Check(Feature.None, new[] { A }, Outcome.Incompatible, null);
            Check(Feature.Pallets, new[] { A }, Outcome.Confirmed, A);
            Check(Feature.Pallets, null, Outcome.MissingEvents, null);
            Check(Feature.Pallets, new Event[0], Outcome.NoConfirmation, null);
        }

        [Test]
        public void ReplaysByNumberAndIgnoresDuplicates()
        {
            Check(Feature.Pallets, new[] { E, B, D, A, C }, Outcome.Confirmed, E);
            Check(Feature.Pallets, new[] { E, B, B, D, A, C, E }, Outcome.Confirmed, E);
            var tie = new Event(2, "Z", Stage.Loaded, 10);
            Check(Feature.Pallets, new[] { A, B, tie }, Outcome.Confirmed, tie);
            Check(Feature.Pallets, new[] { tie, B, A }, Outcome.Confirmed, tie);
            var limit = new Event(2, "b", Stage.Loaded, long.MaxValue);
            Check(Feature.Pallets, new[] { A, limit }, Outcome.Confirmed, limit);
        }

        [Test]
        public void StopsBeforeFirstGap()
        {
            Check(Feature.Pallets, new[] { D, A, E, B }, Outcome.Gap, B);
            Check(Feature.Pallets, new[] { B }, Outcome.Gap, null);
        }

        [Test]
        public void RejectsConflictsAndMalformedEvents()
        {
            foreach (var bad in new[]
            {
                new Event(2, "b", Stage.Loaded, 11),
                new Event(3, "a", Stage.Departed, 12),
                new Event(3, "c", Stage.Arrived, 12),
                new Event(3, " ", Stage.Departed, 12),
                new Event(3, "c", Stage.Departed, -1),
                new Event(4, "d", Stage.Arrived, 9),
                new Event(int.MaxValue, "x", (Stage)int.MaxValue, 12),
                default(Event)
            })
                Check(Feature.Pallets, new[] { A, B, bad }, Outcome.InvalidInput, null);
        }
    }
}
