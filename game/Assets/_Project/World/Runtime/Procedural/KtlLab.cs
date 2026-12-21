using System;
using System.IO;
using Game.World;
using Game.World.Streaming;
using UnityEngine;

namespace TileLab
{
    public sealed class KtlLab : MonoBehaviour
    {
        public Material solid, foliage; // keep both shader variants in the lab build

        void Start()
        {
            var args=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,"-ktlTile");
            if (i<0 || i+1>=args.Length || !WorldStreamer.KtlTileAvailable(args[i+1]))
                throw new InvalidDataException("Expected -ktl 1 -ktlDir <folder> -ktlTile <manifest id>");
            string id=args[i+1];
            var bytes=WorldStreamer.Catalog.Read(id,WorldStreamer.KtlExpectedLibrarySha256,default);
            var root=WorldStreamer.KtlRootFactory(id,bytes);
            root.transform.position=Vector3.down*(float)root.GetComponent<WorldRegionRoot>().anchorZ;
            var bounds=root.GetComponent<KtlRoot>().TerrainBounds;
            bounds.center=root.transform.TransformPoint(bounds.center);
            var cam=Camera.main;
            cam.farClipPlane=5000;
            cam.transform.position=bounds.center+new Vector3(0,1200,-900);
            cam.transform.LookAt(bounds.center);
            Debug.Log($"[KTL] lab ready {id}");
        }
    }
}
