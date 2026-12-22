using UnityEngine;

namespace TileLab
{
    public sealed partial class KtlRoot
    {
        Material Q10RoadMaterial(string label)
        {
            var mat=Surface(label,Color.white);
            var map=Resources.Load<Texture2D>("Q10Road"+label+"Base");
            var normal=Resources.Load<Texture2D>("Q10Road"+label+"Normal");
            Require(map && normal);
            mat.SetTexture("_BaseMap",map);
            mat.SetTexture("_BumpMap",normal);
            mat.SetFloat("_BumpScale",.8f); // WORKING_VALUE
            mat.EnableKeyword("_NORMALMAP");
            mat.SetFloat("_Smoothness",1);
            mat.SetFloat("_SmoothnessTextureChannel",1);
            mat.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            return mat;
        }
    }
}
