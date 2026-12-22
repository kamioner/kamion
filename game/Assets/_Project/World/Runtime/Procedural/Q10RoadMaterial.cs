using System;
using System.Collections.Generic;
using UnityEngine;

namespace TileLab
{
    public sealed partial class KtlRoot
    {
        IEnumerable<int> Q10RoadMaterial(string label,Action<Material> ready)
        {
            string key="Q10Road"+label;
            Texture2D map,normal;
            if(streaming)
            {
                var albedo=Resources.LoadAsync<Texture2D>(key+"Base");
                var bump=Resources.LoadAsync<Texture2D>(key+"Normal");
                while(!albedo.isDone || !bump.isDone) yield return 0;
                map=albedo.asset as Texture2D;
                normal=bump.asset as Texture2D;
            }
            else
            {
                map=Resources.Load<Texture2D>(key+"Base");
                normal=Resources.Load<Texture2D>(key+"Normal");
            }
            var mat=Surface(label,Color.white);
            Require(map && normal);
            mat.SetTexture("_BaseMap",map);
            mat.SetTexture("_BumpMap",normal);
            mat.SetFloat("_BumpScale",.8f); // WORKING_VALUE
            mat.EnableKeyword("_NORMALMAP");
            mat.SetFloat("_Smoothness",1);
            mat.SetFloat("_SmoothnessTextureChannel",1);
            mat.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            ready(mat);
            if(streaming) yield return 0;
        }
    }
}
