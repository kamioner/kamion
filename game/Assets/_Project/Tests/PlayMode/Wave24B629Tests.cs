using System.Collections;
using Game.Gameplay;
using Game.UI.CabDisplays;
using Game.UI.Skins;
using Game.UI.Skins.M06;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public sealed class Wave24B629Tests
    {
        [UnityTest]
        public IEnumerator MousePurchase() => Compare(true);

        [UnityTest]
        public IEnumerator KeyboardPurchase() => Compare(false);

        static IEnumerator Compare(bool mouse)
        {
            var original = SkinCatalog.Current.Info.id;
            PanelSettings settings = null;
            GameObject owner = null;
            TruckPanel panel = null;
            try
            {
                settings = ScriptableObject.CreateInstance<PanelSettings>();
                settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
                owner = new GameObject("B629");
                var document = owner.AddComponent<UIDocument>();
                document.panelSettings = settings;
                var root = document.rootVisualElement;
                (int calls, double litres, decimal pln) baseline = default;

                // WORKING_VALUE: synthetic tank, order, price and switch count.
                foreach (int cycles in new[] { 0, 3 })
                {
                    SkinCatalog.Select("dysp", false);
                    string series = SkinCatalog.Current.Info.id;
                    Assert.AreEqual("dysp", series);
                    (int calls, double litres, decimal pln) total = default;
                    int closed = 0;
                    var model = new TruckModel();
                    model.Sample(new CabDisplayState { FuelLitres = 90, FuelCapacityLitres = 100 }, null);
                    model.Purchase = (litres, price) =>
                    {
                        total.calls++;
                        total.litres += litres;
                        total.pln += price;
                    };
                    model.PrepareFuel(20, 6m, FuelQuote.Calculate);
                    Assert.IsTrue(model.CanBuy);
                    var quote = model.Quote.Value;
                    panel = new TruckPanel(root, model, TruckPage.Fuel, () => closed++);
                    yield return null;

                    void Record(string stage)
                    {
                        string input = mouse ? "mouse" : "keyboard";
                        Debug.Log($"[B629] {input} {series} {stage} Purchase={total.calls} l={total.litres} PLN={total.pln} closed={closed}");
                    }

                    Button current = root.Q<Button>("action-tankuj");
                    Assert.NotNull(current);
                    Button previous = null;
                    for (int i = 0; i < cycles * 2; i++)
                    {
                        previous = current;
                        string id = i % 2 == 0 ? "list" : "dysp";
                        SkinCatalog.Select(id, false);
                        yield return null;
                        series += ">" + SkinCatalog.Current.Info.id;
                        Record("switch");
                        Assert.AreEqual(id, SkinCatalog.Current.Info.id);
                        Assert.AreEqual(0, total.calls);
                        Assert.IsNull(previous.panel);
                        current = root.Q<Button>("action-tankuj");
                        Assert.NotNull(current);
                        Assert.AreNotSame(previous, current);
                    }

                    if (previous != null)
                    {
                        // An element without a panel silently drops events. Probe the obsolete
                        // binding on a live surface outside the current TruckPanel view.
                        root.Add(previous);
                        yield return null;
                        Activate(previous, mouse);
                        yield return null;
                        previous.RemoveFromHierarchy();
                        Record("obsolete");
                    }
                    Assert.AreEqual(0, total.calls);
                    Assert.AreEqual(0, closed);
                    Assert.AreEqual(quote, model.Quote);
                    Assert.AreSame(current, root.Q<Button>("action-tankuj"));
                    Activate(current, mouse);
                    yield return null;
                    Record("active");
                    Assert.AreEqual(1, total.calls);
                    Assert.AreEqual(quote.AddedLitres, total.litres);
                    Assert.AreEqual(quote.CostPln, total.pln);
                    Assert.AreEqual(1, closed);
                    Assert.IsFalse(model.CanBuy);
                    if (cycles == 0) baseline = total;
                    else Assert.AreEqual(baseline, total);
                    panel.Dispose();
                    panel = null;
                }
            }
            finally
            {
                panel?.Dispose();
                SkinCatalog.Select(original, false);
                if (owner != null) Object.Destroy(owner);
                if (settings != null) Object.Destroy(settings);
            }
        }

        static void Activate(Button button, bool mouse)
        {
            Assert.NotNull(button.panel);
            Assert.IsTrue(button.enabledInHierarchy);
            int clicks = 0;
            void Count() => clicks++;
            button.clicked += Count;
            try
            {
                if (mouse)
                {
                    var input = new Event { type = EventType.MouseDown, button = 0,
                        clickCount = 1, mousePosition = button.worldBound.center };
                    using var down = PointerDownEvent.GetPooled(input);
                    down.target = button;
                    button.SendEvent(down);
                    input.type = EventType.MouseUp;
                    using var up = PointerUpEvent.GetPooled(input);
                    up.target = button;
                    button.SendEvent(up);
                }
                else
                {
                    button.Focus();
                    using var submit = NavigationSubmitEvent.GetPooled();
                    submit.target = button;
                    button.SendEvent(submit);
                }
                Assert.AreEqual(1, clicks, "Expected one UI click on " + button.name);
            }
            finally
            {
                button.clicked -= Count;
            }
        }
    }
}
