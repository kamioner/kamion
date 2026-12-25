Shader "Hidden/Kamion/Traffic Lamps"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass
        {
            Blend One One
            ColorMask RGB
            ZWrite Off
            ZTest LEqual
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _TrafficLamps; // head, tail, atlas, unused
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; half3 emission : TEXCOORD0; };

            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS);
                float2 light = _TrafficLamps.xy;
                if (_TrafficLamps.z > 0)
                {
                    // ADR 0153 vehicle_lod_atlas.py. Lamp triangles use constant UV at cells 2 and 3.
                    float2 cell = uv * float2(16, 8);
                    light *= (1 - step(0.02, abs(cell.y - 0.5))) *
                             (1 - step(0.02, abs(cell.x - float2(2.5, 3.5))));
                }
                // The detailed rear unit also has white reversing strips using the head material.
                o.emission = positionOS.z > 0
                    ? light.x * half3(1, 0.96, 0.87)
                    : light.y * half3(1, 0.009, 0.003);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target { return half4(i.emission, 0); }
            ENDHLSL
        }
    }
}
