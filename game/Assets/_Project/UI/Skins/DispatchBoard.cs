using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Skins
{
    public sealed class DispatchModel
    {
        public string Selected { get; private set; }
        public string[] Ids { get; private set; } = Array.Empty<string>();
        public string[] Labels { get; private set; } = Array.Empty<string>();
        public string Status { get; private set; }
        public bool CanConfirm => request != null && Selected != null && Selected != active &&
            (active == null || Array.IndexOf(Ids, active) >= 0);
        string active;
        Action<string> request;

        public bool Sync(string[] ids, string[] labels, string current, string notice, Action<string> choose)
        {
            if (Ids == ids && Labels == labels && active == current && Status == notice && request == choose)
                return false;
            Ids = ids ?? Array.Empty<string>();
            Labels = labels ?? Array.Empty<string>();
            active = current;
            Status = notice;
            request = choose;
            if (Array.IndexOf(Ids, Selected) < 0) Selected = null;
            return true;
        }

        public void Select(string id) => Selected = Array.IndexOf(Ids, id) >= 0 ? id : null;

        public bool Confirm()
        {
            if (!CanConfirm) return false;
            var id = Selected;
            Selected = null;
            request(id);
            return true;
        }
    }

    public sealed class DispatchBoard : IDisposable
    {
        readonly DispatchModel model;
        readonly Action close;
        readonly Texture map;
        readonly PanelSettings panel;
        readonly UIDocument document;
        bool offers;

        public DispatchBoard(DispatchModel data, Action back, Texture map = null)
        {
            model = data;
            this.map = map;
            close = back;
            panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1920, 1080);
            panel.screenMatchMode = PanelScreenMatchMode.Expand;
            panel.sortingOrder = 951;
            var host = new GameObject("Dispatch");
            host.SetActive(false);
            document = host.AddComponent<UIDocument>();
            document.panelSettings = panel;
            host.SetActive(true);
            SkinCatalog.Changed += Refresh;
            Refresh();
        }

        public void Dispose()
        {
            SkinCatalog.Changed -= Refresh;
            if (document) { document.gameObject.SetActive(false); UnityEngine.Object.Destroy(document.gameObject); }
            UnityEngine.Object.Destroy(panel);
        }

        public void ShowOffers() { offers = true; Refresh(); }

        public void Refresh()
        {
            var root = document.rootVisualElement;
            root.Clear();
            var view = SkinCatalog.Current.Create(offers ? "Offers" : "Base");
            root.Add(view);
            view.Q<Label>("status").text = model.Status;
            view.Q<Button>("back").clicked += () =>
            {
                if (!offers) close();
                else { offers = false; Refresh(); }
            };
            if (!offers)
            {
                var open = view.Q<Button>("offers");
                open.clicked += ShowOffers;
                open.Focus();
                return;
            }

            var preview = view.Q<Image>("map");
            if (preview != null)
            {
                preview.image = map;
                preview.scaleMode = ScaleMode.ScaleToFit;
                if (!map) preview.style.display = DisplayStyle.None;
            }
            var choices = view.Q<ScrollView>("choices");
            var confirm = view.Q<Button>("confirm");
            confirm.clicked += () => { if (model.Confirm()) close(); };
            confirm.SetEnabled(model.CanConfirm);
            Button selected = null;
            for (int i = 0; i < model.Ids.Length; i++)
            {
                string id = model.Ids[i];
                var b = new Button { text = i < model.Labels.Length ? model.Labels[i] : id };
                choices.Add(b);
                if (id == model.Selected) { selected = b; b.AddToClassList("selected"); }
                b.clicked += () =>
                {
                    selected?.RemoveFromClassList("selected");
                    selected = b;
                    b.AddToClassList("selected");
                    model.Select(id);
                    confirm.SetEnabled(model.CanConfirm);
                };
            }
            if (model.Ids.Length == 0) choices.Add(new Label("Brak dostępnych kursów"));
            (selected ?? choices.Q<Button>() ?? view.Q<Button>("back")).Focus();
        }
    }
}
