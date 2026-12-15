using System;
using Game.Controls;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Game.UI.Skins.M03
{
    // One instance per open settings page. The caller retains the model on return.
    public sealed class M03Binder : IDisposable
    {
        readonly VisualElement host;
        readonly M03Model model;
        readonly string page;
        readonly Action back;
        readonly VisualElement opener;
        VisualElement root;
        string focus;
        bool gps;
        float ui, engine, ambient, look, exponent;
        string status = "";

        public M03Binder(VisualElement host, M03Model model, string page, Action back, VisualElement opener = null)
        {
            this.host = host;
            this.model = model;
            this.page = page;
            this.back = back;
            this.opener = opener;
            gps = model.Audio?.gpsVoice ?? false;
            ui = model.Audio?.ui ?? 0;
            engine = model.Audio?.engine ?? 0;
            ambient = model.Audio?.ambient ?? 0;
            look = model.Camera?.lookSensitivity ?? 1;
            exponent = model.Bindings?.Tuning.StickExponent ?? 1;
            Build();
            SkinCatalog.Changed += Build;
            model.Changed += Refresh;
            InputSystem.onDeviceChange += DeviceChanged;
        }

        void DeviceChanged(InputDevice device, InputDeviceChange change)
        {
            if (page != "dzwiek") root?.schedule.Execute(Refresh);
        }

        Button Btn(string name) => root.Q<Button>(name);
        void Text(string name, string text) => root.Q<Label>(name).text = text;
        void SliderField(string name, float initial, Action<float> edit, bool enabled)
        {
            var field = root.Q<Slider>(name);
            field.SetValueWithoutNotify(initial);
            field.SetEnabled(enabled);
            string title = field.label;
            void Display(float value) => field.label = title + "   " +
                (page == "dzwiek" ? value.ToString("P0") : value.ToString("F2"));
            Display(field.value);
            field.RegisterValueChangedCallback(e =>
            {
                Display(e.newValue);
                edit(e.newValue);
            });
        }

        void Build()
        {
            var next = M03Contract.Create(SkinCatalog.Current, page);
            root?.RemoveFromHierarchy();
            root = next;
            host.Add(root);
            root.RegisterCallback<FocusInEvent>(e =>
            {
                var field = e.target as VisualElement;
                while (field != null && field != root && !(field is Button || field is Toggle || field is Slider))
                    field = field.parent;
                if (field != null && field != root) focus = field.name;
            });
            Btn("back").clicked += Close;
            switch (page)
            {
                case "dzwiek":
                    var toggle = root.Q<Toggle>("data-gps");
                    toggle.SetValueWithoutNotify(gps);
                    toggle.RegisterValueChangedCallback(e => gps = e.newValue);
                    toggle.SetEnabled(model.Audio != null);
                    SliderField("data-ui", ui, x => ui = x, model.Audio != null);
                    SliderField("data-kabina", engine, x => engine = x, model.Audio != null);
                    SliderField("data-plac", ambient, x => ambient = x, model.Audio != null);
                    Btn("action-reguluj").clicked += () =>
                    {
                        model.Mix(gps, ui, engine, ambient);
                        status = "Miks ustawiony";
                        Refresh();
                    };
                    Btn("action-wycisz").clicked += model.Mute;
                    break;
                case "sterowanie":
                    SliderField("data-kamera", look, x => look = x, model.Camera != null);
                    SliderField("data-pad", exponent, x => exponent = x, model.Bindings != null);
                    Btn("action-zmien-czulosc").clicked += () =>
                    {
                        model.Tune(look, exponent);
                        status = "Czułość ustawiona";
                        Refresh();
                    };
                    break;
                case "przypisania":
                    Btn("device").clicked += () => model.SelectDevice(!model.Pad);
                    Btn("prev").clicked += () => model.Move(-1);
                    Btn("next").clicked += () => model.Move(1);
                    Btn("action-przypisz").clicked += model.Listen;
                    Btn("action-anuluj").clicked += model.Cancel;
                    break;
                case "kierownica":
                    Btn("action-testuj-na-postoju").clicked += model.TestWheel;
                    break;
            }
            Refresh();
            root.schedule.Execute(RestoreFocus);
        }

        public void RestoreFocus()
        {
            if (root == null) return;
            var target = focus == null ? null : root.Q(focus);
            if (target == null || !target.enabledInHierarchy)
                target = root.Query<Button>().Where(b => b.enabledInHierarchy).First();
            target?.Focus();
        }

        public void Refresh()
        {
            if (root == null) return;
            string info = status;
            switch (page)
            {
                case "dzwiek":
                    bool muted = model.Audio?.master == 0;
                    Btn("action-wycisz").text = muted ? "Przywróć dźwięk" : "Wycisz";
                    Btn("action-wycisz").SetEnabled(model.Audio != null);
                    Btn("action-reguluj").SetEnabled(model.Audio != null);
                    if (model.Audio == null) info = "Brak ustawień dźwięku";
                    else if (muted) info = "Dźwięk wyciszony";
                    break;
                case "sterowanie":
                    Text("data-mysz", (Mouse.current == null ? "Brak myszy" : "Mysz podłączona") +
                        (model.PadPresent ? "   ·   Pad podłączony" : "   ·   Brak pada"));
                    bool available = model.Camera != null || model.Bindings != null;
                    Btn("action-zmien-czulosc").SetEnabled(available);
                    if (!available) info = "Brak ustawień sterowania";
                    break;
                case "przypisania":
                    bool ready = model.Actions != null && !model.Listening;
                    Btn("device").text = model.Pad ? "Pad   ·   Zmień na klawiaturę" : "Klawiatura   ·   Zmień na pad";
                    Btn("device").SetEnabled(ready);
                    Btn("prev").SetEnabled(ready && model.Index > 0);
                    Btn("next").SetEnabled(ready && model.HasNext);
                    Btn("action-przypisz").SetEnabled(ready && (!model.Pad || model.PadPresent));
                    Btn("action-anuluj").SetEnabled(model.Listening);
                    Text("target", model.Target);
                    Text("data-nasluch", model.Message);
                    Text("data-konflikt", model.Conflict);
                    Text("data-utrata-pada", model.Pad && !model.PadPresent ? "Podłącz pad" : "");
                    if (model.Listening) Btn("action-anuluj").Focus();
                    else if (focus == "action-anuluj") RestoreFocus();
                    break;
                case "kierownica":
                    var wheel = model.Wheel;
                    bool connected = wheel?.Connected == true;
                    Text("data-osie", connected ? $"Zakres kierownicy   {wheel.RangeDeg:F0}°" : "Brak kierownicy");
                    var profile = connected ? wheel.Profile : null;
                    Text("data-pedaly", profile == null ? "" : profile.combinedPedals ? "Pedały na wspólnej osi" : "Oddzielne osie pedałów");
                    var saved = profile == null ? null : wheel.Settings?.CalibrationFor(profile.id);
                    var cal = saved?.hasSteer == true ? saved.steer : profile?.steer?.calibration;
                    Text("data-strefy", cal == null ? "" : $"Martwa strefa skrętu   {cal.deadZoneLow:P1}");
                    Btn("action-testuj-na-postoju").SetEnabled(connected && model.Parked != null);
                    info = !connected ? "Podłącz urządzenie" : model.Parked == null ? "Brak informacji o postoju" : model.Sample;
                    break;
            }
            Text("status", info);
        }

        public void Close()
        {
            if (root == null) return;
            Dispose();
            back?.Invoke();
            opener?.Focus();
        }

        public void Dispose()
        {
            SkinCatalog.Changed -= Build;
            model.Changed -= Refresh;
            InputSystem.onDeviceChange -= DeviceChanged;
            root?.RemoveFromHierarchy();
            root = null;
            if (page == "przypisania") model.Cancel();
        }
    }
}
