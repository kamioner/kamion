using System;
using Footprint = Game.Gameplay.DockEnvelope.Footprint;
using System.IO;
using Game.Gameplay;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class Wave16RampSettlementTests
    {
        SimulationMode previous;
        GameObject yard;
        VehicleBody truck;
        TrailerBody trailer;
        TrailerPickup gate;
        ManifestLoad adapter;
        OfferAcceptance offers;
        string path;
        double Mass => truck.Model.MassProps.Mass + trailer.Model.MassProps.Mass;

        T Spawn<T>() where T : Component
        {
            var obj = new GameObject(typeof(T).Name);
            obj.transform.SetParent(yard.transform);
            return obj.AddComponent<T>();
        }

        [SetUp]
        public void Setup()
        {
            // WORKING_VALUE synthetic level yard, offer, timing and motion probes.
            previous = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            yard = new GameObject("B319");
            var slab = Spawn<BoxCollider>();
            var origin = Vector3.down * 500;
            slab.transform.position = origin + Vector3.down * 0.5f;
            slab.size = new Vector3(100, 1, 100);
            slab.gameObject.AddComponent<GroundSurface>().kind = SurfaceKind.DryAsphalt;
            truck = Spawn<VehicleBody>();
            truck.Initialize(VehicleDataAsset.LoadDefault());
            trailer = Spawn<TrailerBody>();
            trailer.Initialize(truck.Data, CargoPreset.Empty, truck.Model.MassProps.Mass);
            truck.ConnectTrailer(trailer, true);
            CombinationPlacement.Tractor(truck.Model, origin, Quaternion.identity, out var p, out var q);
            truck.SetPose(p, q);
            CombinationPlacement.Coupled(truck.Model, p, q, trailer.Model, 0, out var tp, out var tq);
            trailer.SetPose(tp, tq);
            Physics.SyncTransforms();
            truck.Model.InitParking(true);
            truck.Input = new DriverInput { ParkingBrake = true };
            path = Path.Combine(Application.temporaryCachePath, Guid.NewGuid() + ".bin");

