using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UIElements;

namespace Game.UI.Skins.MainMenu
{
    /// <summary>Draws <see cref="MainMenuModel"/> with the template and style of the current skin.</summary>
    public sealed class MainMenuView : IDisposable
    {
        static readonly (MenuCommand command, string name)[] Buttons =
        {
            (MenuCommand.Continue, "action-continue"), (MenuCommand.FirstCourse, "action-first"),
            (MenuCommand.NewGame, "action-new"), (MenuCommand.FreeDrive, "action-free"),
            (MenuCommand.Companies, "action-companies"), (MenuCommand.Resume, "action-resume"),
            (MenuCommand.Keys, "action-keys"), (MenuCommand.Settings, "action-settings"), (MenuCommand.Exit, "action-exit"),
            (MenuCommand.About, "action-about"), (MenuCommand.Quit, "action-quit")
        };

        readonly VisualElement root;
        readonly MainMenuModel model;
        readonly Texture2D photo;
        VisualElement tree, focused;
        string homeFocus;
        int changedFrame = -1;
        bool covered;

        public MainMenuView(VisualElement container, MainMenuModel data, Texture2D background)
        {
            root = container;
            model = data;
            if (model.Pause != null) changedFrame = Time.frameCount;
            photo = background;
            root.RegisterCallback<NavigationCancelEvent>(OnCancel, TrickleDown.TrickleDown);
            SkinCatalog.Changed += Rebuild;
            Rebuild();
        }

        public void Dispose()
        {
            SkinCatalog.Changed -= Rebuild;
            root.UnregisterCallback<NavigationCancelEvent>(OnCancel, TrickleDown.TrickleDown);
            tree?.RemoveFromHierarchy();
            tree = null;
        }

        static T Load<T>(string file) where T : UnityEngine.Object
        {
            var asset = Resources.Load<T>(SkinCatalog.Current.Root + file);
            if (!asset) asset = Resources.Load<T>("Skins/dysp/" + file);
            return asset ? asset : throw new FormatException(file);
        }

        void Rebuild()
        {
            var view = Load<VisualTreeAsset>("MainMenu/menu").CloneTree();
            view.StretchToParentSize();
            view.styleSheets.Add(Load<StyleSheet>("variables"));
            view.styleSheets.Add(Load<StyleSheet>("MainMenu/menu"));
            if (model.Pause != null)
                view.Q(className: "mainmenu").style.backgroundColor = new Color(0f, 0f, 0f, .26f);
            else if (photo) Skin.Require<VisualElement>(view, "photo").style.backgroundImage = new StyleBackground(photo);
            var strong = FontDefinition.FromFont(UiFonts.Strong);
            view.Query(className: "strong").ForEach(e => e.style.unityFontDefinition = strong);

            if (model.ReadFailed)
                Skin.Require<Button>(view, "action-continue").Q<Label>(className: "title").text = "Ponów odczyt";
            foreach (var (command, name) in Buttons)
                Bind(Skin.Require<Button>(view, name), () => { homeFocus = name; model.Run(command); });
            Bind(Skin.Require<Button>(view, "action-name"), () => model.ConfirmName());
            view.Query<Button>(className: "back").ForEach(b => Bind(b, () => model.Back()));

            var field = Skin.Require<TextField>(view, "company-name");
            field.maxLength = MainMenuModel.MaxNameLength;
            field.SetValueWithoutNotify(model.DraftName);
            field.RegisterValueChangedCallback(e => model.DraftName = e.newValue);
            field.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode != KeyCode.Return && e.keyCode != KeyCode.KeypadEnter) return;
                e.StopPropagation();
                Act(() => model.ConfirmName());
            }, TrickleDown.TrickleDown);

            var list = Skin.Require<ScrollView>(view, "company-list");
            foreach (var company in model.Companies)
            {
                string id = company.Id;
                AddRow(list, company.Name, ReceiptMoney.Amount(company.Balance), () => model.Choose(id));
            }
            var places = Skin.Require<ScrollView>(view, "place-list");
            foreach (var place in model.Places)
            {
                string id = place.Id;
                AddRow(places, place.Name, null, () => model.DriveFrom(id));
            }

            tree?.RemoveFromHierarchy();
            tree = view;
            if (covered) tree.Q("rail").style.visibility = Visibility.Hidden;
            root.Add(view);
            Refresh();
        }

        void AddRow(ScrollView list, string title, string detail, Action action)
        {
            var button = new Button();
            button.AddToClassList("item");
            button.Add(Line(title, "title"));
            if (detail != null) button.Add(Line(detail, "detail"));
            Bind(button, action);
            button.RegisterCallback<FocusInEvent>(_ => list.ScrollTo(button));
            list.Add(button);
        }

        static Label Line(string text, string style)
        {
            var label = new Label(text) { enableRichText = false, pickingMode = PickingMode.Ignore };
            label.AddToClassList(style);
            return label;
        }

        void Bind(Button button, Action action)
        {
            button.clicked += () => Act(action);
            // One highlight on the screen: the mouse moves the same focus as the arrows and the pad.
            // Only a real move counts, a pointer resting under a new page must not take the focus.
            button.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (e.deltaPosition.sqrMagnitude > 0f && button.enabledInHierarchy && button.panel.focusController.focusedElement != button) button.Focus();
            });
        }

        void Act(Action action)
        {
            // The key that opened a page must not also press the button that gets the focus there.
            if (covered || Time.frameCount == changedFrame) return;
            var page = model.Page;
            action();
            if (tree == null) return; // The host closed the menu.
            if (model.Loading && model.Pause != null) return;
            if (page != model.Page || model.Pause != null) changedFrame = Time.frameCount;
            Refresh();
        }

        public void Back() => Act(() => model.Back());

        void OnCancel(NavigationCancelEvent e)
        {
            if (covered || Time.frameCount == changedFrame) return;
            if (model.Page == MenuPage.Home && model.Pause == null) tree?.Q<Button>("action-quit").Focus();
            else Act(() => model.Back());
            e.StopPropagation();
        }

        /// <summary>Another screen is open above the menu, or it has just closed.</summary>
        public void SetCovered(bool value)
        {
            if (covered == value) return;
            covered = value;
            changedFrame = Time.frameCount;
            if (tree == null) return;
            tree.Q("rail").style.visibility = value ? Visibility.Hidden : StyleKeyword.Null;
            if (value)
            {
                focused = null;
                Show(tree.Q("keys"), false);
            }
            else Refresh();
        }

        /// <summary>Every frame: a click on empty space must not leave the pad without a selection.</summary>
        public void KeepFocus()
        {
            if (covered || model.Loading || tree?.panel == null) return;
            if (tree.panel.focusController.focusedElement == null) (focused?.panel != null ? focused : Default()).Focus();
            // Boot can focus the first button before the EventSystem creates its panel handlers.
            var events = EventSystem.current;
            if (events == null || events.alreadySelecting || events.currentSelectedGameObject != null) return;
            foreach (var handler in events.GetComponentsInChildren<PanelEventHandler>())
                if (handler.panel == tree.panel)
                {
                    events.SetSelectedGameObject(handler.gameObject);
                    break;
                }
        }

        VisualElement Default() => tree.Q(model.Page switch
        {
            MenuPage.NewGame => "action-name",
            MenuPage.FreeDrive => "back-places",
            MenuPage.Companies => "back-companies",
            _ => Array.Find(Buttons, b => b.name == homeFocus && model.Enabled(b.command)).name
                ?? Array.Find(Buttons, b => b.command == model.First).name
        });

        public void Refresh()
        {
            if (tree == null) return;
            foreach (var (command, name) in Buttons)
            {
                var button = tree.Q<Button>(name);
                Show(button, model.Shows(command));
                button.SetEnabled(model.Enabled(command));
                var detail = button.Q<Label>(className: "detail");
                if (detail != null) SetText(detail, model.Detail(command));
            }
            Show(tree.Q("course"), model.Pause != null);
            Show(tree.Q("keys"), !covered && model.Page == MenuPage.Keys);
            if (model.Pause != null) RefreshPause(model.Pause);
            Show(tree.Q("save"), model.Save != null);
            SetText(tree.Q<Label>("company"), model.Save?.Company);
            SetText(tree.Q<Label>("balance"), model.Balance);
            SetText(tree.Q<Label>("notice"), model.Notice);
            SetText(tree.Q<Label>("new-note"), model.NewGameNote);
            SetText(tree.Q<Label>("new-error"), model.Error);
            SetText(tree.Q<Label>("companies-error"), model.Error);
            Show(tree.Q("page-home"), model.Page == MenuPage.Home || model.Page == MenuPage.Keys);
            Page("page-new", MenuPage.NewGame);
            Page("page-places", MenuPage.FreeDrive);
            Page("page-companies", MenuPage.Companies);
            Show(tree.Q("loading"), model.Loading);
            if (model.Loading || covered) return;
            string list = model.Page == MenuPage.Companies ? "company-list" : model.Page == MenuPage.FreeDrive ? "place-list" : null;
            focused = (list == null ? null : tree.Q(list).Q<Button>()) ?? Default();
            focused.Focus();
        }

        void RefreshPause(PauseState state)
        {
            SetText(tree.Q<Label>(className: "place"), "Pauza");
            SetText(tree.Q<Label>("cargo"), state.Cargo);
            SetText(tree.Q<Label>("destination"), state.Destination);
            SetText(tree.Q<Label>("remaining"), state.Remaining);
            SetText(tree.Q<Label>("checkpoint"), state.Checkpoint);
            SetText(tree.Q<Label>("keys-label"), model.Page == MenuPage.Keys ? "Ukryj klawisze" : "Klawisze");
            if (model.Page != MenuPage.Keys || covered) return;
            var keys = tree.Q("keys");
            keys.Clear();
            AddKeys("Sterowanie", "Klawiatura", "Pad");
            foreach (var binding in state.Bindings()) AddKeys(binding.action, binding.keyboard, binding.pad);

            void AddKeys(string title, string keyboard, string pad)
            {
                var row = new VisualElement();
                row.AddToClassList("key-row");
                if (keys.childCount == 0) row.AddToClassList("header");
                else if (keys.childCount % 2 == 0) row.AddToClassList("alt");
                row.Add(Line(title, "action"));
                var key = Line(keyboard, "binding");
                key.AddToClassList("keyboard");
                row.Add(key);
                row.Add(Line(pad, "binding"));
                keys.Add(row);
            }
        }

        void Page(string name, MenuPage page)
        {
            var element = tree.Q(name);
            Show(element, model.Page == page);
            element.SetEnabled(!model.Loading);
        }

        static void Show(VisualElement element, bool visible) =>
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

        static void SetText(Label label, string text)
        {
            label.enableRichText = false; // Company names come from the player.
            label.text = text ?? "";
            Show(label, !string.IsNullOrEmpty(text));
        }
    }
}
