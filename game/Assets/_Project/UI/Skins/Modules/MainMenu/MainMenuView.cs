using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Skins.MainMenu
{
    /// <summary>Draws <see cref="MainMenuModel"/> with the template and style of the current skin.</summary>
    public sealed class MainMenuView : IDisposable
    {
        static readonly (MenuCommand command, string name)[] Buttons =
        {
            (MenuCommand.Continue, "action-continue"), (MenuCommand.NewGame, "action-new"),
            (MenuCommand.Companies, "action-companies"), (MenuCommand.Settings, "action-settings"),
            (MenuCommand.About, "action-about"), (MenuCommand.Quit, "action-quit")
        };

        readonly VisualElement root;
        readonly MainMenuModel model;
        readonly Texture2D photo;
        readonly string version;
        VisualElement tree, focused;
        string homeFocus;
        int changedFrame = -1;
        bool covered;

        public MainMenuView(VisualElement container, MainMenuModel data, Texture2D background, string versionText)
        {
            root = container;
            model = data;
            photo = background;
            version = versionText;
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
            if (photo) Skin.Require<VisualElement>(view, "photo").style.backgroundImage = new StyleBackground(photo);
            var strong = FontDefinition.FromFont(UiFonts.Strong);
            view.Query(className: "strong").ForEach(e => e.style.unityFontDefinition = strong);
            Skin.Require<Label>(view, "version").text = version;

            foreach (var (command, name) in Buttons)
                Bind(Skin.Require<Button>(view, name), () => { homeFocus = name; model.Run(command); });
            Bind(Skin.Require<Button>(view, "action-start"), () => model.ConfirmNewGame());
            Bind(Skin.Require<Button>(view, "action-cancel"), () => model.Back());
            Bind(Skin.Require<Button>(view, "action-back"), () => model.Back());

            var field = Skin.Require<TextField>(view, "company-name");
            field.maxLength = MainMenuModel.MaxNameLength;
            field.SetValueWithoutNotify(model.DraftName);
            field.RegisterValueChangedCallback(e => model.DraftName = e.newValue);
            field.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode != KeyCode.Return && e.keyCode != KeyCode.KeypadEnter) return;
                e.StopPropagation();
                Act(() => model.ConfirmNewGame());
            }, TrickleDown.TrickleDown);

            var list = Skin.Require<ScrollView>(view, "company-list");
            foreach (var company in model.Companies)
            {
                var button = new Button();
                button.AddToClassList("item");
                button.Add(Line(company.Name, "title"));
                button.Add(Line(ReceiptMoney.Amount(company.Balance), "detail"));
                string id = company.Id;
                Bind(button, () => model.Choose(id));
                button.RegisterCallback<FocusInEvent>(_ => list.ScrollTo(button));
                list.Add(button);
            }

            tree?.RemoveFromHierarchy();
            tree = view;
            root.Add(view);
            Refresh();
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
            button.RegisterCallback<PointerEnterEvent>(_ => { if (button.enabledInHierarchy) button.Focus(); });
        }

        void Act(Action action)
        {
            // The key that opened a page must not also press the button that gets the focus there.
            if (covered || Time.frameCount == changedFrame) return;
            var page = model.Page;
            action();
            if (tree == null) return; // The host closed the menu.
            if (page != model.Page) changedFrame = Time.frameCount;
            Refresh();
        }

        void OnCancel(NavigationCancelEvent e)
        {
            if (covered || Time.frameCount == changedFrame) return;
            if (model.Page == MenuPage.Home) tree?.Q<Button>("action-quit").Focus();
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
            if (value) focused = null;
            else Refresh();
        }

        /// <summary>Every frame: a click on empty space must not leave the pad without a selection.</summary>
        public void KeepFocus()
        {
            if (covered || model.Loading || tree?.panel == null) return;
            if (tree.panel.focusController.focusedElement == null) (focused?.panel != null ? focused : Default()).Focus();
        }

        VisualElement Default() => tree.Q(model.Page switch
        {
            MenuPage.NewGame => "action-start",
            MenuPage.Companies => "action-back",
            _ => homeFocus ?? Array.Find(Buttons, b => b.command == model.First).name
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
            Show(tree.Q("save"), model.Save != null);
            SetText(tree.Q<Label>("company"), model.Save?.Company);
            SetText(tree.Q<Label>("balance"), model.Balance);
            SetText(tree.Q<Label>("notice"), model.Notice);
            SetText(tree.Q<Label>("new-note"), model.NewGameNote);
            SetText(tree.Q<Label>("new-error"), model.Error);
            SetText(tree.Q<Label>("companies-error"), model.Error);
            Show(tree.Q("page-home"), model.Page == MenuPage.Home);
            Show(tree.Q("page-new"), model.Page == MenuPage.NewGame);
            Show(tree.Q("page-companies"), model.Page == MenuPage.Companies);
            tree.Q("page-new").SetEnabled(!model.Loading);
            tree.Q("page-companies").SetEnabled(!model.Loading);
            if (model.Loading || covered) return;
            focused = model.Page == MenuPage.Companies ? tree.Q("company-list").Q<Button>() ?? Default() : Default();
            if (!focused.enabledInHierarchy) focused = tree.Q<Button>("action-new");
            focused.Focus();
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
