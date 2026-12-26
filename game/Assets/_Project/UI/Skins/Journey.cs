using Game.UI.CabDisplays;
using Game.UI.Navigation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI.Skins
{
    internal sealed class Journey : System.IDisposable
    {
        readonly NavigationService nav;
        readonly CabScreens cab;
        readonly UIDocument document;
        readonly PanelSettings panel;
        Label goal, eta, drive, clock, durationLabel;
        int arrival, minutes, now;
        string tripLabel, destination; // Parsed once per trip, not every frame.

        public Journey(NavigationService source, Transform host)
        {
            _ = Station.TimeText(0);
            nav = source;
            cab = nav.truck ? nav.truck.GetComponentInParent<CabScreens>() :
                Object.FindAnyObjectByType<CabScreens>();
            panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Skins/Runtime");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1920, 1080);
            panel.screenMatchMode = PanelScreenMatchMode.Expand;
            var go = new GameObject("Journey");
            go.SetActive(false);
            go.transform.SetParent(host, false);
            document = go.AddComponent<UIDocument>();
            document.panelSettings = panel;
            go.SetActive(true);
            SkinCatalog.Changed += Bind;
            Bind();
        }

        public void Dispose()
        {
            SkinCatalog.Changed -= Bind;
            if (document) Object.Destroy(document.gameObject);
            Object.Destroy(panel);
        }

        void Bind()
        {
            var root = document.rootVisualElement;
            if (root == null) return;
            root.Clear();
            root.Add(SkinCatalog.Current.Fragment("Journey"));
            root.Query().ForEach(v => v.pickingMode = PickingMode.Ignore);
            root.pickingMode = PickingMode.Ignore;
            goal = root.Q<Label>("goal");
            eta = root.Q<Label>("eta");
            drive = root.Q<Label>("drive");
            durationLabel = root.Q<Label>("duration-label");
            clock = root.Q<Label>("time");
            arrival = minutes = now = -1;
        }

        public void Tick(bool visible)
        {
            visible &= !nav.ShowingFinale;
            var root = document.rootVisualElement;
            if (root == null) return;
            if (goal?.panel == null) Bind();
            if (root.visible != visible) root.visible = visible;
            if (!visible) return;
            var g = nav.Guidance;
            var trip = nav.Trip?.Label;
            if (!ReferenceEquals(trip, tripLabel)) destination = CourseCard.Destination(tripLabel = trip);
            var name = destination ?? (nav.HasPin ? nav.NameOf(nav.PinName) : null);
            if (string.IsNullOrEmpty(name))
                name = nav.DeliveryDock.HasValue ? "Dojazd do rampy" : nav.HasPin ? "Punkt na mapie" : "Jazda swobodna";
            if (goal.text != name) goal.text = name;
            if (!cab) return;
            var state = cab.State;
            if (now != state.ClockMinutes) clock.text = Station.TimeText(now = state.ClockMinutes);
            bool course = !string.IsNullOrEmpty(nav.ActiveCargoId);
            string caption = !course ? "Czas jazdy" : nav.CourseFromStart ? "Czas kursu" : "Od wczytania";
            if (durationLabel != null && durationLabel.text != caption) durationLabel.text = caption;
            int elapsed = course ? PayoutCard.ElapsedMinutes(nav.CourseSeconds) : state.DrivingMinutes;
            if (minutes != elapsed) drive.text = Station.TimeText(minutes = elapsed);
            int next = (g.HasRoute && g.OnRoute || course && nav.DeliveryDock.HasValue)
                ? (now + nav.MinutesLeft(g.RemainingSeconds)) % 1440 : -2;
            if (arrival != next) eta.text = next < 0 ? "—" : Station.TimeText(next);
            arrival = next;
        }
    }
}
