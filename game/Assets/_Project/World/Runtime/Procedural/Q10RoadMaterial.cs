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
            Material template;
            if(streaming)
            {
                var request=Resources.LoadAsync<Material>(key);
                while(!request.isDone) yield return 0;
                template=request.asset as Material;
            }
            else
            {
                template=Resources.Load<Material>(key);
            }
            Require(template && template.shader && template.shader.name=="Universal Render Pipeline/Lit");
            var mat=Own(new Material(template) { name=label, enableInstancing=true });
            Require(mat.GetTexture("_BaseMap") && mat.GetTexture("_BumpMap"));
            Require(mat.IsKeywordEnabled("_NORMALMAP") &&
                    mat.IsKeywordEnabled("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A"));
            ready(mat);
            if(streaming) yield return 0;
        }
    }
}
