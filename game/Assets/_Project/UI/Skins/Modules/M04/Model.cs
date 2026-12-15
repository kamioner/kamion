using System;
using System.Collections.Generic;
using Game.Controls;
using Game.Core.About;


namespace Game.UI.Skins.M04
{
    // Game.Gameplay owns PaidClients. Project its rows at the host boundary.
    public readonly struct Client
    {
        public readonly string Id, Name;
        public readonly int Paid;

        public Client(string id, string name, int paid)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException(nameof(id));
            if (paid < 0) throw new ArgumentOutOfRangeException(nameof(paid));
            Id = id;
            Name = string.IsNullOrWhiteSpace(name) ? id : name;
            Paid = paid;
        }

        public const int Threshold = 3;
        public int Remaining => Math.Max(0, Threshold - Paid);
    }

    public sealed class Model
    {
        public HudPrefsData Draft = HudPreferences.Current;
        public bool Windows = ControlSettings.Load().mirrorInsets;
        public bool Reverse;
        public Action<HudPrefsData, bool> Apply = Save;
        public IReadOnlyList<Client> Clients = Array.Empty<Client>();
        public Action<string> Offers;
        public string SelectedId;

        public void SetClients<T>(IReadOnlyList<T> rows, Func<T, string> id, Func<T, int> paid, Func<string, string> name)
        {
            var clients = new Client[rows.Count];
            for (int i = 0; i < rows.Count; i++)
            {
                string key = id(rows[i]);
                clients[i] = new Client(key, name(key), paid(rows[i]));
            }
            Clients = clients;
        }
        public Action<string> ChooseLanguage;
        public Action Back;
        public Func<string, string> Load = AboutPanel.LoadText;
        public AttributionDocument Credits => AttributionDocument.Parse(Load(AttributionDocument.ResourcePath));

        public float Yaw
        {
            get => Reverse ? Draft.ReverseYawOut : Draft.MirrorYawOut;
            set { if (Reverse) Draft.ReverseYawOut = value; else Draft.MirrorYawOut = value; }
        }

        public float Pitch
        {
            get => Reverse ? Draft.ReversePitchDown : Draft.MirrorPitchDown;
            set { if (Reverse) Draft.ReversePitchDown = value; else Draft.MirrorPitchDown = value; }
        }

        public void Reset()
        {
            Windows = ControlSettings.Defaults().mirrorInsets;
            var defaults = HudPrefsData.Defaults;
            defaults.Detail = Draft.Detail;
            defaults.Cab = Draft.Cab;
            Draft = defaults;
        }

        static void Save(HudPrefsData draft, bool windows)
        {
            var current = HudPreferences.Current;
            draft.Detail = current.Detail;
            draft.Cab = current.Cab;
            draft.Sanitize();
            HudPreferences.Set(draft);
            var controls = ControlSettings.Load();
            if (controls.mirrorInsets == windows) return;
            controls.mirrorInsets = windows;
            controls.Save();
        }
    }
}
