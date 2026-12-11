using System;
using System.Reflection;
using Game.Core.Navigation;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    public class FullMapEtaTests
    {
        const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        GameObject m_Host;
        Component m_AddedEvents;
        Component m_Nav, m_Map, m_Sub;
        RoutePath m_Path;

        [SetUp]
        public void SetUp()
        {
            // Game.UI is not a direct dependency of the EditMode assembly.
            Type navType = Type.GetType("Game.UI.Navigation.NavigationService, Game.UI", true);
            Type mapType = Type.GetType("Game.UI.Navigation.FullMapView, Game.UI", true);
            Type tripType = Type.GetType("Game.UI.Navigation.NavTrip, Game.UI", true);
            Type dataType = Type.GetType("Game.UI.Navigation.NavTripData, Game.UI", true);
            Type eventType = Type.GetType("UnityEngine.EventSystems.EventSystem, Unity.ugui", true);
            var existingEvents = Object.FindAnyObjectByType(eventType);
            m_Host = new GameObject("FullMapEtaTest");
            m_Nav = m_Host.AddComponent(navType);
            object data = Activator.CreateInstance(dataType);
            SetField(data, "id", "eta-test");
            Func<string, (bool, double, double)> anchor = _ => (true, 0d, 0d);
            SetField(m_Nav, "m_Trip", Activator.CreateInstance(tripType, data, anchor, false));

            m_Path = new RoutePath(2, 1);
            m_Path.Add(Vector2.zero, 0, 40);
            m_Path.Add(new Vector2(0, 2000), 0, 40);
            SetField(m_Nav, "m_Path", m_Path);
            SetPin("HasPin", true);
            SetPin("Pin", m_Path.Points[1]);
            SetPin("PinOnRoad", m_Path.Points[1]);
            m_Map = (Component)mapType.GetMethod("Create").Invoke(null, new object[] { m_Nav, null });
            if (existingEvents == null) m_AddedEvents = (Component)Object.FindAnyObjectByType(eventType);
            m_Sub = (Component)mapType.GetField("m_Sub", Instance).GetValue(m_Map);
            SetField(m_Map, "m_Visible", true);
        }

        [TearDown]
        public void TearDown()
        {
            if (m_Map != null) Object.DestroyImmediate(m_Map.gameObject);
            if (m_Host != null) Object.DestroyImmediate(m_Host);
            if (m_AddedEvents != null)
                Object.DestroyImmediate(m_AddedEvents.gameObject);
        }

        [Test]
        public void OpenMapShowsProgressWithSamePathAndPin()
        {
            Sample(740f);
            string first = Subtitle;
            Sample(1080f);
            string second = Subtitle;

            TestContext.WriteLine($"740 m -> {first} | 1080 m -> {second}; pin=(0, 2000), path version={m_Path.Version}");
            Assert.That(first, Is.EqualTo("pozostało 1,3 km · ok. 2 min"));
            Assert.That(second, Is.EqualTo("pozostało 920 m · ok. 1 min"));
        }

        void Sample(float metresFromStart)
        {
            Invoke(m_Nav, "StepForTest", new Vector2(0, metresFromStart), 0f, 0f, 1f);
            Invoke(m_Map, "LateUpdate");
        }

        string Subtitle => (string)m_Sub.GetType().GetProperty("text").GetValue(m_Sub);

        void SetPin(string name, object value) => m_Nav.GetType().GetProperty(name).SetValue(m_Nav, value);

        static void SetField(object target, string name, object value) =>
            target.GetType().GetField(name, Instance).SetValue(target, value);

        static void Invoke(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, Instance).Invoke(target, args);
    }
}
