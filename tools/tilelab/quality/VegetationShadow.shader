Shader "Lab/VegetationShadow" {
 Properties { _MainTex("Views", 2D) = "white" {} }
 SubShader {
 Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
 Cull Off
 Pass {
 Tags {"LightMode"="ShadowCaster"}
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_shadowcaster
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 struct input {
    float4 vertex:POSITION;
    float3 normal:NORMAL;
    float2 uv:TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
 };
 struct vary {
    V2F_SHADOW_CASTER;
    float2 uv:TEXCOORD1;
    UNITY_VERTEX_INPUT_INSTANCE_ID
 };
 vary vert(input v) {
    vary o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v,o);
    // Same bury as Lab/Vegetation, in object units of this instance.
    float scale=length(unity_ObjectToWorld._m00_m10_m20);
    float bury=.25; // WORKING_VALUE
    v.vertex.y=v.vertex.y*(scale+bury)/max(scale,.1)-bury/max(scale,.1);
    TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
    o.uv=float2(v.uv.x/6,v.uv.y);
    return o;
 }
 float4 frag(vary i):SV_Target {
    UNITY_SETUP_INSTANCE_ID(i);
    clip(tex2D(_MainTex,i.uv).a-.38);
    SHADOW_CASTER_FRAGMENT(i)
 }
 ENDCG
 }
 }
}
