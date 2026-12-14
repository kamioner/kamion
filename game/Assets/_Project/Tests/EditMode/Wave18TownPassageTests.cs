using System;
using System.Linq;
using Game.Core.Navigation;
using NUnit.Framework;

namespace Game.Tests
{
    public class Wave18TownPassageTests
    {
        [Test]
        public void SameName_DistinctIdsAndReentry_SurviveInBothDirections()
        {
            // WORKING_VALUE: synthetic boundaries and labels in travel order.
            var a = (Id: "A", Name: "Nowa Wieś");
            var b = (Id: "B", Name: "Nowa Wieś");
            var segments = new[] { a, a, (Id: "", Name: ""), a, b, b, (Id: (string)null, Name: ""), a };
            var ids = segments.Select(segment => segment.Id).ToArray();

            CollectionAssert.AreEqual(new[] { "A", "A", "B", "A" }, TownPassage.Visits(ids));
            Array.Reverse(ids);
            CollectionAssert.AreEqual(new[] { "A", "B", "A", "A" }, TownPassage.Visits(ids));
        }

        [Test]
        public void NullGapSeparatesVisits_OutsideEdgesAddNoVisits()
        {
            // WORKING_VALUE
            string[] ids = { null, "", "A", null, "A", "", null };
            CollectionAssert.AreEqual(new[] { "A", "A" }, TownPassage.Visits(ids));
            CollectionAssert.IsEmpty(TownPassage.Visits(Array.Empty<string>()));
        }
    }
}
