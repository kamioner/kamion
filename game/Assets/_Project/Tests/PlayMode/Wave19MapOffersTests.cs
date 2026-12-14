using Game.Core.Navigation;
using Game.Gameplay;
using Game.UI.Navigation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Tests
{
    public class Wave19MapOffersTests
    {
        [TestCase(1920)]
        [TestCase(3840)]
        public void CompareWithoutLeavingMap(int width)
        {
            // WORKING_VALUE: synthetic road, prices, distances, consumption and screen dimensions.
            var margins = new[]
            {
                OfferMargin.Calculate(300m, 80, 20, 20, 6m),
                OfferMargin.Calculate(100m, 80, 20, 20, 6m),
                OfferMargin.Calculate(125.50m, 80, 20, null, 6m)
            };
            var events = EventSystem.current;
            var original = events?.currentSelectedGameObject;
            var host = new GameObject("OfferComparison");
            FullMapView map = null;
            RenderTexture target = null;
            try
            {
                var nav = NavigationService.Install(host, host.transform, null, host.transform, "bialystok-kleeberga");
                nav.SetGraphForTest(Road());
                nav.SetPoseForTest(Vector2.right * 25, 90, 0);
                var camera = host.AddComponent<Camera>();
                camera.enabled = false;
                camera.clearFlags = CameraClearFlags.SolidColor;
                target = RenderTexture.GetTemporary(width, 1080, 24);
                camera.targetTexture = target;
                map = FullMapView.Create(nav, camera);
                map.Open();
                Assert.IsTrue(FullMapView.IsOpen, "Navigation map did not open");
                var back = map.transform.Find("SafeArea/Back").gameObject;
                var es = EventSystem.current;
                es.SetSelectedGameObject(back);
                string dir = System.Environment.GetEnvironmentVariable("KAMION_B438_SHOTS");
                void Shot(string state)
                {
                    if (!string.IsNullOrEmpty(dir)) Capture(map, camera, $"{dir}/{width}-{state}.png");
                }
                Shot("0-before");
                var panel = MapOffers.Show(map, margins);
                string Read(string id) => panel.transform.Find(id).GetComponent<Text>().text;
                void Move(MoveDirection direction)
                {
                    ExecuteEvents.Execute(es.currentSelectedGameObject,
                        new AxisEventData(es) { moveDir = direction }, ExecuteEvents.moveHandler);
                    Assert.AreSame(panel.gameObject, es.currentSelectedGameObject);
                    Assert.IsTrue(FullMapView.IsOpen);
                }
                Assert.AreSame(panel.gameObject, es.currentSelectedGameObject);
                StringAssert.EndsWith("300,00 PLN", Read("Payment"));
                StringAssert.EndsWith("+180,00 PLN", Read("Result"));
                Shot("1-profit");
                Move(MoveDirection.Right);
                StringAssert.EndsWith("-20,00 PLN", Read("Result"));
                Shot("2-loss");
                Move(MoveDirection.Right);
                StringAssert.EndsWith("125,50 PLN", Read("Payment"));
                Assert.AreEqual("Przewidywany wynik   brak danych", Read("Result"));
                Shot("3-unknown");
                Move(MoveDirection.Right);
                StringAssert.EndsWith("+180,00 PLN", Read("Result"));
                Move(MoveDirection.Left);
                StringAssert.DoesNotContain("PLN", Read("Result"));
                ExecuteEvents.Execute(panel.gameObject, new BaseEventData(es), ExecuteEvents.cancelHandler);
                Assert.AreSame(back, es.currentSelectedGameObject);
                Assert.IsTrue(FullMapView.IsOpen);
                Assert.IsTrue(back.transform.Find("FocusFrame").gameObject.activeSelf);
                Shot("4-return");
                Assert.AreSame(panel, MapOffers.Show(map, margins));
                Assert.IsNull(MapOffers.Show(map, System.Array.Empty<OfferMargin>()));
                Assert.AreSame(back, es.currentSelectedGameObject);
                Assert.IsFalse(panel.gameObject.activeSelf);
            }
            finally
            {
                if (events != null) events.SetSelectedGameObject(original);
                if (map != null) { map.Close(); Object.DestroyImmediate(map.gameObject); }
                Object.DestroyImmediate(host);
                if (target != null) RenderTexture.ReleaseTemporary(target);
                if (events == null && EventSystem.current != null)
                    Object.DestroyImmediate(EventSystem.current.gameObject);
            }
        }

        // WORKING_VALUE: synthetic straight road and pickup, independent of the job catalog.
        static RouteGraph Road()
        {
            var nodes = new[] { Vector2.zero, Vector2.right * 1000, Vector2.right * 2000 };
            var graph = new RouteGraph
            {
                NodePos = nodes, NodeFlags = new byte[3],
                EdgeFrom = new[] { 0, 1 }, EdgeTo = new[] { 1, 2 },
                EdgeLength = new[] { 1000f, 1000f }, EdgeClass = new byte[2],
                EdgeFlags = new byte[2], EdgeName = new ushort[2],
                EdgeMaxSpeed = new byte[] { 40, 40 }, EdgeMaxSpeedOsm = new[] { true, true },
                EdgeStart = new[] { 0, 2, 4 }, Names = new[] { "" },
                Points = new[] { nodes[0], nodes[1], nodes[1], nodes[2] }
            };
            graph.BuildAdjacency();
            return graph;
        }

        static void Capture(FullMapView map, Camera camera, string file)
        {
            if (camera == null) return;
            map.DrawNow();
            Canvas.ForceUpdateCanvases();
            var old = RenderTexture.active;
            var target = camera.targetTexture;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                System.IO.File.WriteAllBytes(file, image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = old;
                Object.DestroyImmediate(image);
            }
        }
    }
}
