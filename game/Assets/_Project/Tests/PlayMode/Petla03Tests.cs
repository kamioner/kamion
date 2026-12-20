using System.Collections;
using System.Collections.Generic;
using Game.UI.Skins;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests.PlayMode
{
    public sealed class Petla03Tests
    {
        static void Submit(Button button)
        {
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = button;
            button.SendEvent(submit);
        }

        [UnityTest]
        public IEnumerator SkinChangePreservesTermsAndRejectedSelection()
        {
            var original = SkinCatalog.Current.Info.id;
            var requests = new List<string>();
            var ids = new[] { "gps", "job" };
            var model = new DispatchModel();
            model.ReadOffer = id => id == "job"
                ? new DispatchModel.Offer("Test", "Cel", "Palety", 12.34m) : null;
            model.Sync(ids, ids, null, null, requests.Add);
            bool closed = false;
            try
            {
                SkinCatalog.Select("dysp", false);
                using var board = new DispatchBoard(model, () => closed = true);
                board.ShowOffers();
                yield return null;
                var root = GameObject.Find("Dispatch").GetComponent<UIDocument>().rootVisualElement;
                Submit(root.Q<ScrollView>("choices").Query<Button>().ToList()[1]);
                foreach (var skin in new[] { "dysp", "list" })
                {
                    SkinCatalog.Select(skin, false);
                    yield return null;
                    Assert.AreEqual("job", model.Selected);
                    Assert.AreEqual("Cel", root.Q<Label>("end").text);
                    Assert.AreEqual("Palety", root.Q<Label>("freight").text);
                    StringAssert.Contains("Test", root.Q<Label>("terms").text);
                    StringAssert.Contains("12,34 zł", root.Q<Label>("terms").text);
                }
                Assert.IsEmpty(requests);
                Submit(root.Q<Button>("confirm"));
                Assert.IsFalse(closed);
                Assert.IsFalse(model.Confirm());
                model.Sync(ids, ids, null, null, requests.Add);
                board.Refresh();
                StringAssert.Contains("Nie przyjęto", root.Q<Label>("status").text);
                Submit(root.Q<Button>("confirm"));
                CollectionAssert.AreEqual(new[] { "job", "job" }, requests);
                model.Sync(ids, ids, "job", null, requests.Add);
                Assert.IsTrue(model.Accepted);
            }
            finally { SkinCatalog.Select(original, false); }
        }
    }
}
