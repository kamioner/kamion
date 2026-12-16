using Game.UI;
using Game.UI.Skins;
using NUnit.Framework;

namespace Game.Tests.PlayMode
{
    public sealed class Wave27B718Tests
    {
        // WORKING_VALUE: synthetic customers, IDs, labels and ordering.
        static readonly (string, string, string)[] Fresh =
        {
            ("b", "client", "Updated"), ("c", "Client", "Other"), ("a", "client", "First")
        };

        DispatchModel model;
        Wave27OfferFilter filter;

        [SetUp]
        public void OpenMap()
        {
            model = new DispatchModel();
            model.Sync(new[] { "a", "b" }, new[] { "First", "Old" }, null, null, null);
            model.Select("b");
            filter = new Wave27OfferFilter();
            filter.BeforeMap("client", model);
        }

        [Test]
        public void ReorderedOffersRestoreByIdWithoutAccepting()
        {
            model.Select("a");
            filter.Restore(model, Fresh, null, "notice", _ => Assert.Fail("Unexpected acceptance"));
            CollectionAssert.AreEqual(new[] { "b", "a" }, model.Ids);
            CollectionAssert.AreEqual(new[] { "Updated", "First" }, model.Labels);
            Assert.AreEqual("b", model.Selected);
            Assert.AreEqual("notice", model.Status);
            Assert.IsTrue(model.CanConfirm);
        }

        [Test]
        public void ExpiryDropsOnlySelection()
        {
            filter.Restore(model, new[] { Fresh[1], Fresh[2] }, null, null, null);
            Assert.IsNull(model.Selected);
            Assert.AreEqual("client", filter.CustomerKey);
            CollectionAssert.AreEqual(new[] { "a" }, model.Ids);
            filter.Restore(model, Fresh, null, null, null);
            Assert.IsNull(model.Selected);
        }

        [Test]
        public void EmptyResultCanBeCleared()
        {
            filter.Restore(model, new[] { Fresh[1] }, null, null, null);
            Assert.IsEmpty(model.Ids);
            Assert.IsNull(model.Selected);
            filter.Clear();
            filter.Restore(model, Fresh, null, null, null);
            CollectionAssert.AreEqual(new[] { "b", "c", "a" }, model.Ids);
            Assert.IsNull(filter.CustomerKey);
        }

        [Test]
        public void NewProfileSessionClearsEvenReusedModel()
        {
            var second = new Wave27OfferFilter();
            second.Restore(model, Fresh, null, null, null);
            Assert.IsNull(second.CustomerKey);
            Assert.IsNull(model.Selected);
            CollectionAssert.AreEqual(new[] { "b", "c", "a" }, model.Ids);
            Assert.AreEqual("client", filter.CustomerKey);
        }
    }
}
