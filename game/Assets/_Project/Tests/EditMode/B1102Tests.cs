using System;
using System.Collections.Generic;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B1102Tests
    {
        [Test]
        public void GroupsDistinctOffersOnlyForObservedClosures()
        {
            // WORKING_VALUE: repeat rows after the index has removed duplicate IDs.
            var ids = new[] { "A", "B", "C", "D", "E", "F", "G" };
            var previous = new BackhaulIndex(ids.Select(id => (id, "D", "B", true)));
            var current = new BackhaulIndex(Array.Empty<(string,string,string,bool)>());
            var ramps = new Dictionary<string,string> {
                ["A"]="R1", ["B"]="R1", ["C"]="R2", ["D"]="R3", ["E"]="R4", ["F"]="R5"
            };
            var before = new Dictionary<string,bool> { ["R1"]=true, ["R2"]=true, ["R3"]=true, ["R4"]=true, ["R5"]=false };
            var after = new Dictionary<string,bool> { ["R1"]=false, ["R2"]=true, ["R4"]=false, ["R5"]=false };
            var rows = RampWithdrawal.ChangesSince(current, previous, "D", "B", ramps, before, after);
            var input = rows.Concat(new[] { rows[0], rows[3] }).ToArray();
            var result = new RampLossGroups(input);
            Assert.That(result.OfferIdsByRamp.Count, Is.EqualTo(2));
            CollectionAssert.AreEqual(new[] { "A", "B" }, result.OfferIdsByRamp["R1"]);
            CollectionAssert.AreEqual(new[] { "E" }, result.OfferIdsByRamp["R4"]);
            CollectionAssert.AreEqual(new[] { "D", "G" }, result.IncompleteOfferIds);
        }

        [Test]
        public void EmptyInputProducesNoGroupsOrIncompleteIds()
        {
            var result = new RampLossGroups(Array.Empty<RampWithdrawal>());
            Assert.That(result.OfferIdsByRamp, Is.Empty);
            Assert.That(result.IncompleteOfferIds, Is.Empty);
        }
    }
}
