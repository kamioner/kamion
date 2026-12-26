using System.Collections;
using Game.Gameplay;
using Game.UI.Settings;
using Game.UI.Skins;
using Game.UI.Skins.MainMenu;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests
{
    public sealed class MainMenuScreenTests
    {
        string skin;

        [SetUp]
        public void Remember() => skin = SkinCatalog.Current.Info.id;

        [TearDown]
        public void Restore() => SkinCatalog.Select(skin, false);

        static VisualElement Root() => GameObject.Find("MainMenu").GetComponent<UIDocument>().rootVisualElement;
        static VisualElement Focused(VisualElement root) => root.panel.focusController.focusedElement as VisualElement;

        static void Send<T>(VisualElement target) where T : NavigationEventBase<T>, new()
        {
            using var e = NavigationEventBase<T>.GetPooled();
            e.target = target;
            target.SendEvent(e);
        }

        [Test]
        public void RegularCourseHasAMenuDescription()
        {
            var save = new SavedGame();
            Assert.IsNotNull(MainMenuSession.DescribeDelivery(save, "etap2-tam-staly"));
            Assert.AreEqual("Pełny zestaw palet", save.Cargo);
            Assert.AreEqual("Zakład przy DW678", save.Destination);
        }

        [UnityTest]
        public IEnumerator EveryPageHasAFocusInBothSkins()
        {
            foreach (string id in new[] { "dysp", "list" })
            {
                SkinCatalog.Select(id, false);
                int starts = 0;
                var model = new MainMenuModel(new SavedGame { Company = "Trans Biebrza", Balance = 1246m, Place = "Tykocin" },
                    new[] { new CompanyChoice("a", "Trans Biebrza", 1246m), new CompanyChoice("b", "Druga", 0m) })
                {
                    Places = new[] { new PlaceChoice("tykocin", "Tykocin") }, StartNew = _ => { starts++; return null; }
                };
                var screen = MainMenuScreen.Create(model);
                yield return null; yield return null;
                var root = screen.GetComponent<UIDocument>().rootVisualElement;
                Assert.IsNotNull(Focused(root), id);
                Assert.AreEqual("action-continue", Focused(root).name);
                var selection = EventSystem.current.currentSelectedGameObject;
                Assert.IsNotNull(selection, "Enter must reach the focused button after Boot");
                Assert.AreSame(root.panel, selection.GetComponent<PanelEventHandler>().panel);
                foreach (var button in root.Q("page-home").Query<Button>().ToList())
                    if (button.resolvedStyle.display == DisplayStyle.Flex)
                        Assert.LessOrEqual(button.worldBound.yMax, root.Q(className: "foot").worldBound.yMin, id + " " + button.name);
                foreach (var (open, page) in new[] { ("action-free", MenuPage.FreeDrive), ("action-companies", MenuPage.Companies), ("action-new", MenuPage.NewGame) })
                {
                    Send<NavigationSubmitEvent>(root.Q<Button>(open));
                    yield return null; yield return null;
                    Assert.AreEqual(page, model.Page);
                    Assert.IsNotNull(Focused(root), open);
                    if (page == MenuPage.NewGame) break;
                    Send<NavigationCancelEvent>(Focused(root));
                    yield return null; yield return null;
                    Assert.AreEqual(MenuPage.Home, model.Page);
                    Assert.AreEqual(open, Focused(root).name, "back to the same command");
                }
                Assert.Zero(starts);
                Send<NavigationSubmitEvent>(root.Q<Button>("action-name"));
                Assert.AreEqual(1, starts);
                Object.Destroy(screen.gameObject);
                yield return null;
            }
        }

        [Test]
        public void RebindingWhilePausedAtTheDockRefreshesTheUnloadButton()
        {
            var host = new GameObject("Dock shortcut");
            try
            {
                var dock = host.AddComponent<DeliveryDockAdapter>();
                const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic;
                var present = typeof(DeliveryDockAdapter).GetMethod("Present", flags);
                present.Invoke(dock, new object[] { true, null, "Enter lub Y" });
                var view = (DeliveryReceiptView)typeof(DeliveryDockAdapter).GetField("view", flags).GetValue(dock);
                var button = view.Root.Q<Button>("unload");
                StringAssert.Contains("Enter lub Y", button.text);
                present.Invoke(dock, new object[] { true, null, "Enter lub RB" });
                StringAssert.Contains("Enter lub RB", button.text);
                present.Invoke(dock, new object[] { true, null, "Enter" });
                StringAssert.DoesNotContain("RB", button.text);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [UnityTest]
        public IEnumerator PauseSharesBothSkinsAndKeepsKeysInThePanel()
        {
            foreach (string id in new[] { "dysp", "list" })
            {
                SkinCatalog.Select(id, false);
                var state = new PauseState(true, "Pełny zestaw opakowań · Zakład → magazyn przy węźle Wiadukt",
                    5240, null, System.DateTime.Now);
                state.Bindings = Rows;
                float scale = Time.timeScale;
                bool audio = AudioListener.pause;
                var screen = MainMenuScreen.Create(new MainMenuModel(pause: state));
                Assert.Zero(Time.timeScale);
                Assert.IsTrue(AudioListener.pause);
                yield return null; yield return null;
                var root = screen.GetComponent<UIDocument>().rootVisualElement;
                Assert.AreEqual("action-resume", Focused(root).name);
                Assert.AreEqual(1f, root.Q("rail").resolvedStyle.backgroundColor.a);
                Assert.AreEqual("Zostało 5,2 km", root.Q<Label>("remaining").text);
                Send<NavigationSubmitEvent>(root.Q<Button>("action-keys"));
                yield return null; yield return null;
                var keys = root.Q("keys");
                Assert.AreEqual(1f, keys.resolvedStyle.backgroundColor.a);
                Assert.AreEqual(28, keys.childCount);
                Assert.LessOrEqual(keys[27].worldBound.yMax, root.worldBound.yMax);
                Assert.Less(root.Q("action-exit").worldBound.yMax, root.Q(className: "foot").worldBound.yMin);
                Send<NavigationCancelEvent>(Focused(root));
                yield return null; yield return null;
                Assert.AreEqual(DisplayStyle.None, keys.resolvedStyle.display);
                Assert.AreEqual("action-keys", Focused(root).name);
                screen.ClosePause();
                Assert.AreEqual(scale, Time.timeScale);
                Assert.AreEqual(audio, AudioListener.pause);
                yield return null;
            }

            System.Collections.Generic.IEnumerable<(string, string, string)> Rows()
            {
                for (int i = 0; i < 27; i++)
                    yield return ("Kierunkowskaz w prawo", "Strzałka w prawo", "wciśnięcie prawej gałki");
            }
        }

        [UnityTest]
        public IEnumerator Boot_SettingsAndCreatorMenuReturnToTheMainMenu()
        {
            SceneManager.LoadScene("Boot", LoadSceneMode.Single);
            yield return null; yield return null;
            var boot = Object.FindAnyObjectByType<GameBootstrap>();
            Assert.IsNotNull(boot.MainMenu);
            Assert.IsNull(boot.Menu, "the creator menu is hidden");
            Send<NavigationSubmitEvent>(Root().Q<Button>("action-settings"));
            yield return null; yield return null;
            var settings = Object.FindAnyObjectByType<PcSettingsPanel>();
            Assert.IsNotNull(settings);
            Assert.AreEqual(Visibility.Hidden, Root().Q("rail").resolvedStyle.visibility);
            Assert.AreSame(boot, PcSettingsPanel.OpenControlSettings?.Target);
            settings.Cancel();
            Assert.IsNull(PcSettingsPanel.OpenControlSettings, "The closed settings must release Boot.");
            yield return null; yield return null; yield return null;
            Assert.AreEqual("action-settings", Focused(Root()).name);
            Assert.IsNotNull(boot.OpenCreatorMenu());
            yield return null;
            Assert.IsNull(boot.MainMenu);
            Object.Destroy(boot.Menu.gameObject);
            yield return null; yield return null;
            Assert.IsNotNull(boot.MainMenu, "the main menu comes back");
            // A second menu in the next test would compete for the same EventSystem selection.
            Object.Destroy(boot.gameObject);
            yield return null;
        }
    }
}
