Shader "TileLab/Q10Field"
{
    Properties
    {
        [MainTexture] _BaseMap("Q9 cover", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _Smoothness("Smoothness", Range(0,1)) = 0.12
        _Metallic("Metallic", Range(0,1)) = 0
        _Q10Grass("Grass", 2D) = "gray" {}
        _Q10Macro("Macro", 2D) = "gray" {}
        _Q10Phase("Texture phases", Vector) = (0,0,0,0)
        _Q10Rows("Row phase", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DBuffer.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/DebugMipmapStreamingMacros.hlsl"

        // Single shared UnityPerMaterial layout across all passes (SRP Batcher compatible).
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST;
        float4 _BaseMap_TexelSize;
        float4 _Q10Phase;
        float4 _Q10Rows;
        half4 _BaseColor;
        half _Smoothness;
        half _Metallic;
        half _Surface;
        UNITY_TEXTURE_STREAMING_DEBUG_VARS;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex LitPassVertex
            #pragma fragment LitPassFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Assets/_Project/Environment/Shaders/KamionFieldMosaic.hlsl"

            TEXTURE2D(_Q10Grass); SAMPLER(sampler_Q10Grass);
            TEXTURE2D(_Q10Macro); SAMPLER(sampler_Q10Macro);

            // Integer projections repeat across the 2048 m phase reduction.
            // WORKING_VALUE: furrows, stubble windrows and wider mowing passes.
            float Relief(int tag, float2 p, float fp, float grain, float patchNoise)
            {
                if (tag < 1 || tag > 25) return 0;
                if (tag == 25) return grain * .85 + patchNoise * .18;
                int bearing = (tag - 1) % 8;
                if (bearing >= 4) p = p.yx;
                float slope = (bearing % 4) * .5 - .75;
                float x = p.x + slope * p.y;
                int crop = (tag - 1) / 8;
                float period = crop == 0 ? .5 : (crop == 1 ? 2 : 8);
                float band = KFBand(x, period, period * .5, fp) - .5 * saturate(period / (3 * fp) - .5);
                if (crop == 0) return .38 * band + .26 * grain + .18 * patchNoise;
                if (crop == 1) return .19 * band + .48 * grain + .24 * patchNoise;
                return .08 * band + .75 * grain + .14 * patchNoise;
            }

            int Parcel(int2 pos)
            {
                return (int)round(LOAD_TEXTURE2D(_BaseMap, clamp(pos, 0, 1023)).a * 255);
            }

            void FieldSurface(float2 uv, out SurfaceData surface)
            {
                surface = (SurfaceData)0;
                surface.albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb * _BaseColor.rgb;
                surface.metallic = _Metallic;
                surface.smoothness = _Smoothness;
                surface.normalTS = half3(0, 0, 1);
                surface.occlusion = 1;
                surface.alpha = 1;
                float2 local = (uv - .5) * 2048;
                float fp = max(.001, length(fwidth(local)));
                float grain = SAMPLE_TEXTURE2D(_Q10Grass, sampler_Q10Grass, (local + _Q10Phase.xy) / 7).r - .5;
                float macro = SAMPLE_TEXTURE2D(_Q10Macro, sampler_Q10Macro, (local + _Q10Phase.zw) / 53).r - .5;
                if (fp >= 2) return;
                // Filter contributions, never interpolate IDs or read their mip averages.
                float2 cell = uv * 1024 - .5;
                int2 i = (int2)floor(cell);
                float2 t = frac(cell);
                float2 p = local + _Q10Rows.xy;
                float a = Relief(Parcel(i), p, fp, grain, macro);
                float b = Relief(Parcel(i + int2(1,0)), p, fp, grain, macro);
                float c = Relief(Parcel(i + int2(0,1)), p, fp, grain, macro);
                float d = Relief(Parcel(i + 1), p, fp, grain, macro);
                surface.albedo *= 1 + lerp(lerp(a,b,t.x), lerp(c,d,t.x), t.y) * (1 - smoothstep(.5,2,fp));
            }

            #define InitializeStandardLitSurfaceData FieldSurface
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            Cull Back
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            ENDHLSL
        }
    }
}
