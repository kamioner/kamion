using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.UI;
using Game.UI.Navigation;
using Game.UI.Skins;
using Game.UI.Skins.MainMenu;
using UnityEngine;
using Gate = Game.Core.SaveVersionGate.Result;

namespace Game.Gameplay
{
    /// <summary>
    /// Fills the main menu from the saved companies and turns its commands into scene starts. The first course is the one
    /// of <see cref="FirstCourseCoach"/>: the menu only starts its region, the dispatch board there shows the card.
    /// </summary>
    public sealed class MainMenuSession
    {
        const string ReadError = "Nie można odczytać zapisu firmy. Pliki zostają na dysku.";
        const string NoPlace = "Zapisany kurs czeka w miejscu, którego nie ma w tej wersji gry.";

        readonly IReadOnlyList<BootRegionChoice> regions;
        readonly StartMenuOptions options;
        readonly Action<string> loadRegion;
        readonly Action loadYard;
        string continueRegion;

        /// <param name="loadRegion">Loads the scene of a region id.</param>
        /// <param name="loadYard">Fallback of a build without any region.</param>
        public MainMenuSession(IReadOnlyList<BootRegionChoice> regions, StartMenuOptions options, Action<string> loadRegion, Action loadYard)
        {
            this.regions = regions;
            this.options = options;
            this.loadRegion = loadRegion;
            this.loadYard = loadYard;
        }

        bool Startable(string id) => regions.Any(r => r.Id == id && r.Available);
        bool InBuild(string id) => regions.Any(r => r.Id == id && (r.Available || r.NoStart));

        /// <summary>Reads the saves. A damaged one gives a message, never an exception.</summary>
        public MainMenuModel Build(Action settings, Action about, Action quit, Action changed)
        {
            SavedGame save = null;
            string error = null;
            bool skipped = false;
            var companies = new List<CompanyChoice>();
            continueRegion = null;
            try
            {
                var store = new CompanyProfile.Store();
                if (store.Active == null && CompanyFiles.NeedsMigration(GameDataPath.Root)) store.ResolveForDispatch();
                void Unavailable(Exception ex)
                {
                    skipped = true;
                    Debug.LogWarning("[MENU] inactive company: " + ex.Message);
                }
                foreach (var profile in store.Profiles(Unavailable))
                {
                    try
                    {
                        if (profile.Id == store.Active?.Id || Started(profile))
                            companies.Add(new CompanyChoice(profile.Id.ToString("N"), profile.DisplayName, profile.Balance));
                    }
                    catch (Exception ex) when (profile.Id != store.Active?.Id &&
                        (ex is System.IO.IOException || ex is System.IO.InvalidDataException ||
                         ex is UnauthorizedAccessException || ex is NotSupportedException || ex is OverflowException))
                    {
                        Unavailable(ex);
                    }
                }
                if (store.Active != null)
                {
                    // Resolve a dispatch interrupted before its first checkpoint before choosing
                    // between Continue and First Course. Inspect rechecks under the dispatch lock.
                    var active = store.Active;
                    var checkpoint = System.IO.Path.Combine(active.DirectoryPath, DeliveryRecovery.FileName);
                    if (!DeliveryFiles.Exists(checkpoint) && !DeliveryFiles.Exists(checkpoint + ".bak") &&
                        DeliveryFiles.Exists(System.IO.Path.Combine(active.DirectoryPath, "dispatch.active")))
                    {
                        var gate = active.Recovery.Inspect(active.Id, out _, out _, out _);
                        if (gate != Gate.Allowed && gate != Gate.Missing)
                            throw new System.IO.InvalidDataException("Stan kursu: " + gate);
                    }
                    if (Started(active)) save = Read(active);
                    else companies.RemoveAll(c => c.Id == store.Active.Id.ToString("N"));   // a new player, see FirstCourse
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[MENU] saves not read: " + e);
                error = ReadError;
            }

            var course = FirstCourseCoach.StartCourse;
            bool hasCourse = course != null && Startable(course.tiles[0]);
            var seen = new HashSet<string>();
            var places = new List<PlaceChoice>();
            foreach (var region in regions)
            {
                string name = PlaceCatalog.Current.Place(region.Id);
                if (region.Available && seen.Add(name)) places.Add(new PlaceChoice(region.Id, name));
            }
            var model = new MainMenuModel(save, companies, error)
            {
                Places = places,
                FirstCourse = hasCourse ? Describe(course.label) : "",
                RetryRead = changed,
                Continue = () => Start(continueRegion),
                Drive = Start,
                StartNew = StartNew,
                SelectCompany = id =>
                {
                    try { CompanyFiles.Select(GameDataPath.Root, Guid.ParseExact(id, "N")); }
                    catch (Exception e)
                    {
                        Debug.LogWarning("[MENU] company not selected: " + e.Message);
                        return "Nie można otworzyć tej firmy.";
                    }
                    changed();
                    return null;
                },
                Settings = settings, About = about, Quit = quit
            };
            if (skipped && error == null && save?.Problem == null)
                model.ShowNotice("Nie udało się odczytać wszystkich firm.");
            return model;
        }

        static string Describe(string label)
        {
            CourseCard.Split(label, out var cargo, out _, out var to);
            return cargo + "\nDokąd: " + to;
        }

        // A company without a delivery belongs to a player who has not begun yet: the first course is still the next step.
        static bool Started(CompanyProfile profile)
        {
            foreach (var delivery in profile.ReadDeliveries().Deliveries)
                if (!delivery.IsAbandoned) return true;
            return false;
        }

        /// <summary>Restore the menu fields and the route used to resume a delivery, including regular offers.</summary>
        public static NavTripData DescribeDelivery(SavedGame save, string definitionId)
        {
            var job = CareerCatalog.LoadTrips()?.Find(definitionId);
            CourseCard.Split(job?.label, out var cargo, out _, out var to);
            save.Cargo = cargo;
            save.Destination = to ?? CourseCard.Unnamed;
            return job;
        }

        SavedGame Read(CompanyProfile company)
        {
            var save = new SavedGame { Company = company.DisplayName, Balance = company.Balance };
            string saved = null;
            var result = company.Recovery.Restore(out var point, out var flow, out _, out var terms);
            if (result != Gate.Allowed && (result != Gate.Missing ||
                DeliveryFiles.Exists(System.IO.Path.Combine(company.DirectoryPath, DeliveryRecovery.FileName))))
                throw new System.IO.InvalidDataException("Stan kursu: " + result);
            if (result == Gate.Allowed)
            {
                saved = point.regionId;
                save.Place = PlaceCatalog.Current.Place(saved);
                if (flow.Current != DeliveryFlow.Stage.Unloaded && flow.Current != DeliveryFlow.Stage.Abandoned)
                {
                    var job = DescribeDelivery(save, flow.DefinitionId);
                    continueRegion = StartPlace.Resume(saved, job?.tiles, InBuild, Startable);
                    // On a detour the installed transit tile need not occur on the cargo route.
                    // Load a start scene from the route. PrepareResume still uses the saved poses.
                    if (continueRegion == null && terms?.offRoute == true && InBuild(saved) && job?.tiles != null)
                        continueRegion = StartPlace.First(job.tiles, Startable);
                    if (continueRegion == null) save.Problem = NoPlace;
                    return save;
                }
            }
            continueRegion = StartPlace.First(new[] { saved, PlayerPrefs.GetString(BootMenu.PrefRegion, "") }
                .Concat(regions.Select(r => r.Id)), Startable);
            return save;
        }

        string StartNew(string name)
        {
            try
            {
                // An unused company is taken over, so opening and closing the game does not pile them up.
                var active = Unused();
                if (active == null) CompanyFiles.Create(GameDataPath.Root, name);
                FirstCourseCoach.Restart();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[MENU] company not created: " + e);
                return "Nie udało się zapisać nowej firmy. Sprawdź wolne miejsce na dysku.";
            }
            string region = FirstCourseCoach.StartCourse?.tiles[0];
            if (region != null && Startable(region))
            {
                Log(region);
                StartRequest.SetFirstCourse(region, options.LightingId);
                loadRegion(region);
            }
            else Start(StartPlace.First(regions.Select(r => r.Id), Startable));
            return null;
        }

        static CompanyProfile Unused()
        {
            try
            {
                var active = new CompanyProfile.Store().Active;
                return active != null && !Started(active) ? active : null;
            }
            catch (Exception) { return null; }   // a damaged selection is replaced by the new company
        }

        void Start(string region)
        {
            if (region == null) { loadYard(); return; }
            Log(region);
            PlayerPrefs.SetString(BootMenu.PrefRegion, region);
            PlayerPrefs.Save();
            // No route distance: the start then uses the pickup yard of the region when it has one, where the jobs are.
            StartRequest.SetRegion("region " + region, region, -1f, options.LightingId);
            loadRegion(region);
        }

        void Log(string region) => Debug.Log(options.StartLine("region " + region));
    }
}
