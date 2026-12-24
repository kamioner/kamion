// ZC-29 (grok-zc-29-s25): with additive tile streaming several WorldSkyVisibility instances are enabled at once.
// The shader has one GI rect, so only the tile under the camera (in the cab: the vehicle's tile) may push the
// globals; a tile loaded later must not overwrite the driven tile's map, and OnDisable of the active tile must
// hand the globals over to a remaining tile instead of zeroing them. These tests compile the real
// WorldSkyVisibility.cs and fail on the pre-fix code (last enabled instance pushed; OnDisable zeroed).
using System.Collections.Generic;
using Game.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using Xunit;

namespace SkyTileRunner.Tests
{
    public class WorldSkyVisibilityStreamingTests
    {
        static readonly int k_Map = Shader.PropertyToID("_KamionGIMap");
        static readonly int k_Rect = Shader.PropertyToID("_KamionGIRect");
        static readonly int k_Height = Shader.PropertyToID("_KamionGIHeight");
        static readonly int k_Sun = Shader.PropertyToID("_KamionGISun");

        static WorldSkyVisibility MakeTile(GameObject go, float rootX, float rootZ, int w, int h)
        {
            go.transform.position = new Vector3(rootX, 0f, rootZ);
            var v = go.AddComponent<WorldSkyVisibility>();
            v.map = new Texture2D(w, h);
            v.originLocal = Vector2.zero;
            v.texelM = 1f;
            v.heightBase = 0f;
            v.heightStep = 0.3f;
            return v;
        }

        static Camera CamAt(float x, float z)
        {
            var go = new GameObject("cam");
            go.transform.position = new Vector3(x, 5f, z);
            var c = go.AddComponent<Camera>();
            Camera.main = c;
            return c;
        }

        static void RaiseFrame(Camera cam) => RenderPipelineManager.RaiseBeginFrame(new List<Camera> { cam });

        [Fact]
        public void EmptyRenderList_UsesMainCameraToSelectTile()
        {
            var previous = Camera.main;
            var goA = new GameObject("tileA");
            var goB = new GameObject("tileB");
            var cam = CamAt(1050f, 50f);
            try
            {
                var b = MakeTile(goB, 1000f, 0f, 100, 100);
                MakeTile(goA, 0f, 0f, 100, 100);
                RenderPipelineManager.RaiseBeginFrame(new List<Camera>());
                Assert.Same(b, WorldSkyVisibility.Active);
            }
            finally
            {
                Camera.main = previous;
                Object.DestroyImmediate(cam.gameObject);
                Object.DestroyImmediate(goA);
                Object.DestroyImmediate(goB);
            }
        }

        [Fact]
        public void TileStreamedInLater_DoesNotOverwriteMapOfDrivenTile()
        {
            var goA = new GameObject("tileA"); var a = MakeTile(goA, 0f, 0f, 100, 100);       // world [0,100]x[0,100]
            var goB = new GameObject("tileB"); var b = MakeTile(goB, 1000f, 0f, 100, 100);    // world [1000,1100]x[0,100]
            try
            {
                RaiseFrame(CamAt(50f, 50f));   // camera (vehicle) inside tile A, tile B enabled after A
                Assert.Same(a, WorldSkyVisibility.Active);
                Assert.Same(a.map, Shader.GetGlobalTexture(k_Map));
                Assert.Equal(1f, Shader.GetGlobalVector(k_Height).w);
            }
            finally { Object.DestroyImmediate(goA); Object.DestroyImmediate(goB); }
        }

        [Fact]
        public void CameraCrossingTheSeam_SwitchesActiveTileAndRect()
        {
            var goA = new GameObject("tileA"); var a = MakeTile(goA, 0f, 0f, 100, 100);
            var goB = new GameObject("tileB"); var b = MakeTile(goB, 1000f, 0f, 100, 100);
            try
            {
                var cam = CamAt(50f, 50f);
                RaiseFrame(cam);
                Assert.Same(a, WorldSkyVisibility.Active);
                cam.transform.position = new Vector3(1050f, 5f, 50f);   // drove into tile B
                RaiseFrame(cam);
                Assert.Same(b, WorldSkyVisibility.Active);
                Assert.Same(b.map, Shader.GetGlobalTexture(k_Map));
                Assert.Equal(1000f, Shader.GetGlobalVector(k_Rect).x, 3);
            }
            finally { Object.DestroyImmediate(goA); Object.DestroyImmediate(goB); }
        }

        [Fact]
        public void DisablingActiveTile_HandsGlobalsToRemainingTile_InsteadOfZeroing()
        {
            var goA = new GameObject("tileA"); var a = MakeTile(goA, 0f, 0f, 100, 100);
            var goB = new GameObject("tileB"); var b = MakeTile(goB, 1000f, 0f, 100, 100);
            try
            {
                RaiseFrame(CamAt(50f, 50f));         // Active = A
                Object.DestroyImmediate(goA);        // tile A's scene unloads first
                Assert.Same(b, WorldSkyVisibility.Active);
                Assert.Same(b.map, Shader.GetGlobalTexture(k_Map));
                Assert.Equal(1f, Shader.GetGlobalVector(k_Height).w);   // strength stays on
                Assert.NotEqual(Vector4.zero, Shader.GetGlobalVector(k_Sun));
            }
            finally { Object.DestroyImmediate(goA); Object.DestroyImmediate(goB); }
        }

        [Fact]
        public void DisablingLastTile_ZeroesGlobals()
        {
            var goA = new GameObject("tileA"); MakeTile(goA, 0f, 0f, 100, 100);
            try
            {
                RaiseFrame(CamAt(50f, 50f));
                Object.DestroyImmediate(goA);
                Assert.Null(WorldSkyVisibility.Active);
                Assert.Equal(Vector4.zero, Shader.GetGlobalVector(k_Height));
                Assert.Equal(Vector4.zero, Shader.GetGlobalVector(k_Sun));
            }
            finally { Object.DestroyImmediate(goA); }
        }

        [Fact]
        public void CameraOutsideEveryTile_KeepsFirstEnabledMap()
        {
            var goA = new GameObject("tileA"); var a = MakeTile(goA, 0f, 0f, 100, 100);
            var goB = new GameObject("tileB"); MakeTile(goB, 1000f, 0f, 100, 100);
            try
            {
                RaiseFrame(CamAt(5000f, 5000f));   // menu / QA camera outside all tiles
                Assert.Same(a, WorldSkyVisibility.Active);
                Assert.Same(a.map, Shader.GetGlobalTexture(k_Map));
            }
            finally { Object.DestroyImmediate(goA); Object.DestroyImmediate(goB); }
        }

        [Fact]
        public void OneFrame_OnePush_RegardlessOfEnabledTileCount()
        {
            var goA = new GameObject("tileA"); MakeTile(goA, 0f, 0f, 100, 100);
            var goB = new GameObject("tileB"); MakeTile(goB, 1000f, 0f, 100, 100);
            var goC = new GameObject("tileC"); MakeTile(goC, 2000f, 0f, 100, 100);
            try
            {
                Shader.ResetCounters();
                RaiseFrame(CamAt(50f, 50f));
                Assert.Equal(1, Shader.SetGlobalTextureCalls);   // was: one per enabled tile
            }
            finally { Object.DestroyImmediate(goA); Object.DestroyImmediate(goB); Object.DestroyImmediate(goC); }
        }
    }
}
