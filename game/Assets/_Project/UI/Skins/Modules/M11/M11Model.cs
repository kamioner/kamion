using System;
using Game.Controls;
using Game.Core;

namespace Game.UI.Skins.M11
{
    // One instance per open view. Gameplay supplies validated commands and owns the transaction.
    public sealed class M11Model
    {
        public readonly struct Step
        {
            public readonly string Name, Reason;
            public readonly Action Select;
            public Step(string name, Action select, string reason = null)
            {
                Name = name;
                Select = select;
                Reason = reason;
            }
        }

        internal string A, B, C, D;
        internal Action Primary, Stop;
        internal Step[] Steps = Array.Empty<Step>();
        public int Index { get; private set; }
        public string Page { get; }
        public event Action Changed;

        public M11Model(string page) => Page = page;

        void Check(string expected)
        {
            if (Page != expected) throw new InvalidOperationException(Page);
        }

        public void Clear()
        {
            A = B = C = D = null;
            Primary = Stop = null;
            Steps = Array.Empty<Step>();
            Index = 0;
            Changed?.Invoke();
        }

        // Host supplies cached readings with units. No formatting on the driving path.
        public void Ramp(string angle, string distance, bool fits, string reason, Action correct, Action stop)
        {
            Check("rampa");
            string outline = fits ? "Cały obrys w stanowisku" : "Obrys poza stanowiskiem";
            reason = string.IsNullOrEmpty(reason) ? "Brak blokady" : reason;
            if (A == angle && B == distance && C == outline && D == reason && Primary == correct && Stop == stop) return;
            A = angle;
            B = distance;
            C = outline;
            D = reason;
            Primary = correct;
            Stop = stop;
            Changed?.Invoke();
        }

        public void Load(string manifest, Guid delivery, Guid loaded, bool ready, Action confirm)
        {
            Check("zaladunek");
            if (delivery == Guid.Empty || string.IsNullOrWhiteSpace(manifest)) { Clear(); return; }
            A = manifest;
            B = delivery == loaded ? "Załadowano" : loaded != Guid.Empty ? "Inny ładunek" :
                ready ? "Gotowe do załadunku" : "Oczekiwanie na sprzęgnięcie";
            Primary = ready && loaded == Guid.Empty ? confirm : null;
            Changed?.Invoke();
        }

        public void Activities(params Step[] steps)
        {
            Check("czynnosci");
            Steps = steps ?? Array.Empty<Step>();
            Index = 0;
            UpdateStep();
        }

        public void Move(int delta)
        {
            if (Steps.Length < 2) return;
            Index = ((Index + delta) % Steps.Length + Steps.Length) % Steps.Length;
            UpdateStep();
        }

        void UpdateStep()
        {
            if (Steps.Length == 0) { Clear(); return; }
            var step = Steps[Index];
            A = $"{Index + 1} / {Steps.Length}   {step.Name}";
            Primary = string.IsNullOrEmpty(step.Reason) ? step.Select : null;
            B = Primary != null ? "Dostępne" : step.Reason ?? "Niedostępne";
            Changed?.Invoke();
        }

        public void Unload(HudWarningInput hud, YardGuidance yard, string gateReason, Action confirm)
        {
            Check("rozladunek");
            A = hud.ParkingBrake ? "Postojowy włączony" : "Włącz hamulec postojowy";
            bool atBay = yard.Code == YardCue.StopAtBay;
            B = (atBay ? "Stanowisko " : "Znajdź stanowisko ") + yard.BayId;
            if (!string.IsNullOrEmpty(gateReason)) B += " • " + gateReason;
            Primary = hud.ParkingBrake && atBay && string.IsNullOrEmpty(gateReason) ? confirm : null;
            Changed?.Invoke();
        }
    }
}
