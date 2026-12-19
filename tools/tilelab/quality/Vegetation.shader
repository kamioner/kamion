Shader "Lab/Vegetation" {
 Properties { _MainTex("Views", 2D) = "white" {} }
 SubShader {
 Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
 Cull Off
 Pass {
 Tags {"LightMode"="ForwardBase"}
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #pragma multi_compile_fog
 #include "UnityCG.cginc"
 #include "Lighting.cginc"
 sampler2D _MainTex;
 struct input { float4 vertex:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct vary {float4 pos:SV_POSITION;float2 uv:TEXCOORD0; UNITY_FOG_COORDS(1)};
 vary vert(input v) {
    UNITY_SETUP_INSTANCE_ID(v);
    float3 center = unity_ObjectToWorld._m03_m13_m23;
    float3 axis = unity_ObjectToWorld._m00_m10_m20;
    float3 toward = normalize(_WorldSpaceCameraPos-center);
    float3 side = normalize(float3(toward.z,0,-toward.x));
    float angle = atan2(dot(axis,toward),dot(axis,side));
    float view = floor(frac(angle/(2*UNITY_PI)+1.0/12.0)*6);
    vary o;
    // WORKING_VALUE: stretch the impostor 0.25 m into the KTL ground so the trunk cut is buried.
    float scale=length(axis);
    float bury=.25;
    float3 world=center+scale*side*v.vertex.x+float3(0,v.vertex.y*(scale+bury)-bury,0);
    o.pos=UnityWorldToClipPos(world);
    o.uv=float2((view+v.uv.x)/6,v.uv.y);
    UNITY_TRANSFER_FOG(o,o.pos);
    return o;
 }
 fixed4 frag(vary i):SV_Target {
    fixed4 leaf=tex2D(_MainTex,i.uv);
    clip(leaf.a-.38);
    leaf.rgb*=ShadeSH9(float4(0,1,0,1))+.45*_LightColor0.rgb;
    UNITY_APPLY_FOG(i.fogCoord,leaf);
    return leaf;
 }
 ENDCG
 }
 }
}
