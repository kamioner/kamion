using System;
using UnityEngine.UIElements;

namespace Game.UI.Skins.M17
{
    public sealed class M17Binder : IDisposable
    {
        readonly VisualElement host, opener;
        readonly M17Model model;
        VisualElement root;
        Button cycle, add, submit;

        public M17Binder(VisualElement host, M17Model model, VisualElement opener = null)
        {
            this.host = host;
            this.model = model;
            this.opener = opener;
            Build();
            SkinCatalog.Changed += Build;
        }

        bool driving;

        public void SetDriving(bool moving)
        {
            if (root == null || moving == driving) return;
            driving = moving;
            root.style.display = moving ? DisplayStyle.None : DisplayStyle.Flex;
        }

        void Build()
        {
            var focus = host.panel?.focusController.focusedElement as VisualElement;
            bool restore = root == null || (focus != null && root.Contains(focus));
            var next = M17Contract.Create(SkinCatalog.Current, model.Page);
            Detach();
            root = next;
            root.pickingMode = PickingMode.Ignore;
            var names = M17Contract.Names(model.Page);
            cycle = root.Q<Button>(names.cycle);
            cycle.clicked += Cycle;
            add = root.Q<Button>("action-dodaj-wizyte");
            if (add != null) add.clicked += Add;
            submit = root.Q<Button>(names.submit);
            submit.clicked += model.Submit;
            Refresh();
            host.Add(root);
            if (driving) root.style.display = DisplayStyle.None;
            else if (restore)
            {
                var previous = focus is Button && !string.IsNullOrEmpty(focus.name)
                    ? root.Q<Button>(focus.name) : null;
                (previous ?? Default()).Focus();
            }
        }

        Button Default() => cycle.enabledSelf ? cycle : add?.enabledSelf == true ? add : submit;

        void Cycle()
        {
            model.Cycle();
            Refresh();
        }

        void Add()
        {
            model.Add();
            Refresh();
            Default().Focus();
        }

        void Refresh()
        {
            var entry = model.Current;
            var fields = M17Contract.Names(model.Page).fields;
            for (int i = 0; i < fields.Length; i++)
                root.Q<Label>(fields[i]).text = entry == null ? (i == 0 ? "Brak danych" : "—") :
                    fields[i] == "data-kolejnosc" ? model.Order : entry.Values[i];
            cycle.SetEnabled(model.CanCycle);
            if (model.Page == M17Model.Plan) cycle.text = "Następne stanowisko   ›";
            else if (model.Page != M17Model.Client)
                cycle.text = entry == null ? "Brak stanowisk" : model.CanCycle ? entry.Name + "   ›" : entry.Name;
            else cycle.text = "Filtruj według oddziału   ›";
            add?.SetEnabled(model.CanAdd);
            submit.SetEnabled(model.CanSubmit);
        }

        void Detach()
        {
            if (root == null) return;
            cycle.clicked -= Cycle;
            if (add != null) add.clicked -= Add;
            submit.clicked -= model.Submit;
            root.RemoveFromHierarchy();
            root = null;
        }

        public void Dispose()
        {
            if (root == null) return;
            SkinCatalog.Changed -= Build;
            Detach();
            opener?.Focus();
        }
    }
}
