using System.Collections;
using System.IO;
using NUnit.Framework;
using TileLab;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class KtlFieldPlayTests
    {
        static Color32[] Expected(byte[] bytes)
        {
            using var sha=System.Security.Cryptography.SHA256.Create();
            var hash=sha.ComputeHash(System.Text.Encoding.ASCII.GetBytes("ktl-library-1"));
            var tile=new KtlReader.Tile(bytes,2,1,hash);
            var road=0;
            while(tile[road].Type!=1) road++;
            var data=new byte[tile[road].RawBytes];
            tile.Read(road,data);
            var axes=Game.World.Import.MiniJson.Arr(Game.World.Import.MiniJson.Obj(
                Game.World.Import.MiniJson.Parse(System.Text.Encoding.UTF8.GetString(data,4,data.Length-4)))["edges"]);
            for(int i=0;i<tile.Info.SectionCount;i++)
            {
                if(tile[i].Type!=3) continue;
                var raw=new byte[tile[i].RawBytes];
                tile.Read(i,raw);
                using var input=new BinaryReader(new MemoryStream(raw));
                Assert.AreEqual(tile[i].Count,input.ReadInt32());
                return KtlProbeMethods.Call<Color32[]>("CoverPixels",input,tile[i].Count,tile.Info.EastCm,tile.Info.NorthCm,true,axes);
            }
            throw new InvalidDataException("Missing section 3");
        }

        [UnityTest]
        public IEnumerator TerrainPublishesSameMaskAfterReload()
        {
            string dir=System.Environment.GetEnvironmentVariable("KTL_INPUT") ?? @"F:\kamion-archiwum\ktl-podlasie";
            foreach(string suffix in new[]{"109-078","082-085","087-063","080-080"})
            {
                string id="podlaskie-"+suffix;
                var bytes=File.ReadAllBytes(Path.Combine(dir,id+".ktl"));
                var expected=Expected(bytes);
                for(int pass=0;pass<2;pass++)
                {
                    GameObject root=null;
                    try
                    {
                        if(pass==0) root=Game.World.Streaming.WorldStreamer.KtlRootFactory(id,bytes);
                        else
                        {
                            using var stages=Game.World.Streaming.WorldStreamer.KtlStages(id,bytes);
                            while(stages.MoveNext())
                            {
                                if(stages.Current) { root=stages.Current; break; }
                                yield return null;
                            }
                            Assert.IsNotNull(root,id);
                            Assert.IsFalse(root.activeSelf,id);
                            root.SetActive(true);
                        }
                        Texture2D map=null;
                        foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                        {
                            var m=renderer.sharedMaterial;
                            if(!m || m.name!="NMT") continue;
                            if(map) Assert.AreSame(map,m.mainTexture,id);
                            else map=m.mainTexture as Texture2D;
                        }
                        Assert.IsNotNull(map,id);
                        Assert.AreEqual("KTL cover",map.name);
                        var read=AsyncGPUReadback.Request(map,0);
                        while(!read.done) yield return null;
                        Assert.IsFalse(read.hasError,id);
                        var pixels=read.GetData<Color32>().ToArray();
                        Assert.AreEqual(1024*1024,pixels.Length);
                        for(int i=0;i<pixels.Length;i++)
                            if(!pixels[i].Equals(expected[i])) Assert.Fail($"{id} changed at {i}");

                    }
                    finally { Object.Destroy(root); }
                    yield return null;
                }
            }
        }
    }
}
