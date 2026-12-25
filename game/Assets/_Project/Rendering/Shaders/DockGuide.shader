// Lines of the docking help (Game.Gameplay.DockPaint): the place painted on the ground and the predicted trailer path in the
// reversing camera. Vertex colour x _Color, alpha blended. _Lit 1 = lit like paint on horizontal ground (sun + sky, no shadow
// map) with a small floor so it can be found at night; 0 = drawn as is (the camera overlay). _ZTest 4 = hidden behind
// objects, 8 = always on top.
Shader "Kamion/Dock Guide"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 1, 1, 1)
        _Lit ("Lit like the ground", Range(0, 1)) = 1
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth test", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "DockGuide"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest [_ZTest]
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Lit;
                float _ZTest;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; half fog : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                // 5 cm towards the camera along the view ray: the rendered yard can lie a little above its collider.
                float3 toCam = _WorldSpaceCameraPos - p;
                p += toCam * min(0.05 * rsqrt(max(dot(toCam, toCam), 1e-4)), 0.5);
                o.positionCS = TransformWorldToHClip(p);
                o.color = v.color * _Color;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                Light sun = GetMainLight();
                half3 light = sun.color * saturate(sun.direction.y) + SampleSH(half3(0, 1, 0)) + 0.06;   // WORKING_VALUE floor
                half3 c = i.color.rgb * lerp(half3(1, 1, 1), light, _Lit);
                c = lerp(c, MixFog(c, i.fog), _Lit);
                return half4(c, i.color.a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
