using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.UI.Skins.M01
{
    public enum Page { Title, Regions, NewProfile, Profiles }

    // Display strings come from the career service. Only the stable id goes back.
    public readonly struct Career
    {
        public readonly string Id, Company, Balance, LastDrive;

        public Career(string id, string company, string balance, string lastDrive)
        {
            Id = id;
            Company = company;
            Balance = balance;
            LastDrive = lastDrive;
        }
    }

    public sealed class MenuModel
    {
        public readonly StartMenuOptions Options;
        public readonly IReadOnlyList<BootRegionChoice> Regions;
        public IReadOnlyList<Career> Careers { get; private set; }
        public Action Resume, Yard, Settings, Quit;
        public Action<string> SelectCareer;
        // Return a localized error on rejection, null on success.
        public Func<string, string, string> CreateCareer;
        public string Driver = "", Company = "";
        public int CareerIndex { get; private set; }
        public int RegionIndex { get; private set; }
        public string ActiveId { get; private set; }
        readonly List<string> groups = new();
        readonly Dictionary<string, int> last = new();
        public bool MultipleGroups => groups.Count > 1;
        public string ActiveCompany
        {
            get
            {
                foreach (var career in Careers)
                    if (career.Id == ActiveId) return career.Company;
                return "Brak aktywnego profilu";
            }
        }

        public MenuModel(StartMenuOptions options, IReadOnlyList<BootRegionChoice> regions = null,
                         IReadOnlyList<Career> careers = null, string activeId = null)
        {
            Options = options;
            Regions = regions ?? Array.Empty<BootRegionChoice>();
            SetCareers(careers, activeId);
            RegionIndex = BootMenu.InitialRegionIndex(Regions, PlayerPrefs.GetString(BootMenu.PrefRegion, ""));
            if (RegionIndex < 0 && Regions.Count > 0) RegionIndex = 0;
            for (int i = 0; i < Regions.Count; i++)
            {
                var r = Regions[i];
                if (!last.TryGetValue(r.Group, out int index)) groups.Add(r.Group);
                else if (Regions[index].Available || !r.Available) continue;
                last[r.Group] = i;
            }
        }

        // Host refreshes the snapshot here after a successful creation.
        public void SetCareers(IReadOnlyList<Career> careers, string activeId)
        {
            Careers = careers ?? Array.Empty<Career>();
            ActiveId = activeId;
            CareerIndex = Careers.Count == 0 ? -1 : 0;
            for (int i = 0; i < Careers.Count; i++)
                if (Careers[i].Id == activeId) CareerIndex = i;
        }

        public void NextGroup()
        {
            if (!MultipleGroups) return;
            string group = Regions[RegionIndex].Group;
            last[group] = RegionIndex;
            RegionIndex = last[groups[(groups.IndexOf(group) + 1) % groups.Count]];
        }

        public void NextRegion()
        {
            if (RegionIndex < 0) return;
            string group = Regions[RegionIndex].Group;
            do RegionIndex = (RegionIndex + 1) % Regions.Count;
            while (Regions[RegionIndex].Group != group);
        }

        public void Drive()
        {
            if (RegionIndex < 0) return;
            var region = Regions[RegionIndex];
            if (!region.Available || region.Start == null) return;
            PlayerPrefs.SetString(BootMenu.PrefRegion, region.Id);
            PlayerPrefs.Save();
            Debug.Log(Options.StartLine("region " + region.Id));
            region.Start();
        }

        public void NextCareer()
        {
            if (Careers.Count > 0) CareerIndex = (CareerIndex + 1) % Careers.Count;
        }

        public void Select()
        {
            if (CareerIndex < 0 || SelectCareer == null) return;
            ActiveId = Careers[CareerIndex].Id;
            SelectCareer(ActiveId);
        }
    }
}
