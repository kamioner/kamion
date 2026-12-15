using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Skins.M08
{
    public sealed class Contract
    {
        public readonly string Page;
        internal readonly string[] Fields, Actions;
        internal readonly Func<Model, string[]> Read;

        Contract(string page, string fields, string actions, Func<Model, string[]> read)
        {
            Page = page;
            Fields = fields.Split(' ');
            Actions = actions.Split(' ');
            Read = read;
        }

        public static readonly Contract Cab =
            new("kabina", "klaster din zegar gps", "przelacz-widok", m => m.Cab);
        public static readonly Contract Alerts =
            new("ostrzezenia", "abs hamulec cisnienie odmowa-biegu skrajnia", "usun-przyczyne", m => m.Alerts);
        public static readonly Contract Gps =
            new("gps", "manewr metry wies eta objazd", "otworz-mape", m => m.Route);
        public static readonly Contract Cameras =
            new("kamery-i-lustra", "kabina zza cofanie boki", "zmien-kamere profil", m => m.Views);

        public VisualElement Create(Skin skin)
        {
            string path = "M08/" + Page;
            var tree = Resources.Load<VisualTreeAsset>(skin.Root + path);
            if (!tree) tree = Resources.Load<VisualTreeAsset>("Skins/dysp/" + path);
            if (!tree) throw new FormatException(path);
            var view = tree.CloneTree();
            view.pickingMode = PickingMode.Ignore;
            view.style.position = Position.Absolute;
            view.style.bottom = 0;
            view.style.left = 0;
            view.style.right = 0;
            foreach (var sheet in new[] { "variables", "M08/panel" })
            {
                var style = Resources.Load<StyleSheet>(skin.Root + sheet);
                if (!style) style = Resources.Load<StyleSheet>("Skins/dysp/" + sheet);
                if (!style) throw new FormatException(sheet);
                view.styleSheets.Add(style);
            }
            foreach (string field in Fields) Skin.Require<Label>(view, "data-" + field);
            foreach (string action in Actions) Skin.Require<Button>(view, "action-" + action);
            return view;
        }
    }

    // One active instrument page. Host controls input capture and calls Dispose on return.
    public sealed class Binder : IDisposable
    {
        readonly Model model;
        readonly Contract page;
        readonly VisualElement host, origin;
        readonly Label[] labels;
        readonly Button[] actions;
        VisualElement view;
        Label status;

        public Binder(VisualElement host, Contract page, Model model, VisualElement origin = null)
        {
            this.host = host;
            this.page = page;
            this.model = model;
            this.origin = origin;
            labels = new Label[page.Fields.Length];
            actions = new Button[page.Actions.Length];
            Rebuild();
            SkinCatalog.Changed += Rebuild;
        }

        Action Command(int index)
        {
            if (page == Contract.Cab) return model.SwitchView;
            if (page == Contract.Alerts) return model.Resolve;
            if (page == Contract.Gps) return model.OpenMap;
            return index == 0 ? model.CycleCamera : model.Profile;
        }

        void Rebuild()
        {
            var focused = host.panel?.focusController.focusedElement as VisualElement;
            int index = focused is Button button ? Array.IndexOf(actions, button) : -1;
            bool enter = view == null && origin != null;
            var next = page.Create(SkinCatalog.Current);
            view?.RemoveFromHierarchy();
            view = next;
            status = Skin.Require<Label>(view, "status");
            for (int i = 0; i < labels.Length; i++)
                labels[i] = Skin.Require<Label>(view, "data-" + page.Fields[i]);
            for (int i = 0; i < actions.Length; i++)
            {
                int slot = i;
                actions[i] = Skin.Require<Button>(view, "action-" + page.Actions[i]);
                actions[i].clicked += () => Command(slot)?.Invoke();
            }
            Refresh();
            host.Add(view);
            if (index >= 0 || enter)
            {
                var target = index >= 0 ? actions[index] : Array.Find(actions, b => b.enabledSelf);
                if (target != null) target.schedule.Execute(target.Focus);
            }
        }

        static void Set(Label label, string value)
        {
            if (label.text != value) label.text = value;
        }

        public void Refresh()
        {
            var values = page.Read(model);
            bool any = false;
            for (int i = 0; i < labels.Length; i++)
            {
                bool present = !string.IsNullOrEmpty(values[i]);
                any |= present;
                Set(labels[i], present ? values[i] : "—");
                if (page == Contract.Alerts && labels[i].ClassListContains("alert") != present)
                    labels[i].EnableInClassList("alert", present);
            }
            Set(status, page == Contract.Alerts && !any && model.HasVehicle ? "Brak ostrzeżeń" :
                !any ? "Brak danych" : page == Contract.Cameras ? model.CameraName ?? "" : "");
            for (int i = 0; i < actions.Length; i++)
            {
                bool enabled = Command(i) != null && (page != Contract.Alerts || any);
                if (actions[i].enabledSelf != enabled) actions[i].SetEnabled(enabled);
            }
        }

        public void Dispose()
        {
            if (view == null) return;
            SkinCatalog.Changed -= Rebuild;
            view.RemoveFromHierarchy();
            view = null;
            origin?.Focus();
        }
    }
}
