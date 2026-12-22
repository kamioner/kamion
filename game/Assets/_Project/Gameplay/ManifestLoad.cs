using System;
using Game.Vehicle.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Gameplay
{
    [DefaultExecutionOrder(110)] // TrailerPickup observes the physical coupling at 100.
    public sealed class ManifestLoad : MonoBehaviour
    {
        TrailerPickup pickup;
        NavStreamFollower navigation;
        VehicleBody truck;
        TrailerBody loaded;
        CargoPreset loadedPreset;
        Guid released;

        public Guid LoadedId { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= Install;
            SceneManager.sceneLoaded += Install;
        }

        static void Install(Scene scene, LoadSceneMode mode)
        {
            foreach (var lab in FindObjectsByType<DrivingLabBootstrap>(FindObjectsSortMode.None))
            {
                if (lab.gameObject.scene != scene || !lab.TryGetComponent(out TrailerPickup gate) ||
                    !lab.TryGetComponent(out NavStreamFollower follower)) continue;
                if (!lab.TryGetComponent(out ManifestLoad adapter))
                    adapter = lab.gameObject.AddComponent<ManifestLoad>();
                adapter.Initialize(lab.vehicle, gate, follower);
            }
        }

        public void Initialize(VehicleBody vehicle, TrailerPickup gate, NavStreamFollower follower)
        {
            truck = vehicle;
            pickup = gate;
            navigation = follower;
            pickup.Bind(this);
        }

        // Keep ownership across detach and tile changes. Never reload to repair a mismatch.
        internal bool Matches(OfferAcceptance offers, TrailerBody trailer) =>
            navigation != null && navigation.Offers == offers && offers?.Active != null &&
            offers.Active.DeliveryId == LoadedId && loaded != null && loaded == trailer &&
            loaded.Preset == loadedPreset && TryPreset(offers.CargoPreset, out var expected) &&
            expected == loadedPreset;

        internal bool TryGetLoadedPreset(out CargoPreset preset)
        {
            if (LoadedId != Guid.Empty && loaded != null)
            {
                preset = loadedPreset;
                return true;
            }
            preset = default;
            return false;
        }

        internal void ClearAbandoned(Guid id)
        {
            if (id == Guid.Empty) return;
            released = id;
            if (LoadedId != id) return;
            if (loaded != null && truck != null && truck.Model != null)
                loaded.SetCargo(CargoPreset.Empty, truck.Model.MassProps.Mass, truck.Combination);
            LoadedId = Guid.Empty;
            loaded = null;
        }

        static bool TryPreset(string name, out CargoPreset preset)
        {
            switch (name)
            {
                case nameof(CargoPreset.Cargo24t): preset = CargoPreset.Cargo24t; return true;
                case nameof(CargoPreset.Gross40t): preset = CargoPreset.Gross40t; return true;
                default: preset = default; return false;
            }
        }

        void FixedUpdate()
        {
            if (LoadedId == Guid.Empty && navigation != null) TryLoad(navigation.Offers);
        }

        // WORKING_VALUE: allow residual suspension motion at rest (m/s and rad/s).
        static bool Still(Rigidbody body) =>
            body.linearVelocity.sqrMagnitude <= 0.01f * 0.01f &&
            body.angularVelocity.sqrMagnitude <= 0.01f * 0.01f;

        bool Parked(TrailerBody trailer) =>
            truck != null && trailer != null && truck.Trailer == trailer && truck.Coupled &&
            truck.Combination.Trailer == trailer.Model && Still(truck.Body) && Still(trailer.Body);

        public bool TryLoad(OfferAcceptance offers)
        {
            if (LoadedId != Guid.Empty || pickup == null || offers?.Active == null || !pickup.ReadyFor(offers.Active) ||
                navigation == null || navigation.Offers != offers || truck == null) return false;
            var id = offers.Active.DeliveryId;
            var trailer = truck.Trailer;
            if (id == Guid.Empty || id == released || !Parked(trailer) ||
                offers.TrailerId != trailer.GetEntityId().ToString()) return false;

            if (!TryPreset(offers.CargoPreset, out var preset)) return false;

            // The lab may already have spawned this preset.
            if (trailer.Preset != preset)
                trailer.SetCargo(preset, truck.Model.MassProps.Mass, truck.Combination);
            loaded = trailer;
            loadedPreset = preset;
            LoadedId = id;
            return true;
        }

        public bool TryUnload(Guid id)
        {
            if (id == Guid.Empty || LoadedId != id || !Parked(loaded) || navigation == null ||
                !Matches(navigation.Offers, loaded) || !pickup.ReadyFor(navigation.Offers.Active)) return false;
            loaded.SetCargo(CargoPreset.Empty, truck.Model.MassProps.Mass, truck.Combination);
            released = id;
            LoadedId = Guid.Empty;
            loaded = null;
            return true;
        }
    }
}
