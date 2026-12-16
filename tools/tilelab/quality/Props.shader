Shader "Lab/Props" {
 SubShader {
 Pass {
 Tags {"LightMode"="ForwardBase"}
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #pragma multi_compile_fog
 #include "UnityCG.cginc"
 #include "Lighting.cginc"
 struct vary {float4 pos:SV_POSITION; fixed4 color:COLOR; UNITY_FOG_COORDS(0)};
 vary vert(appdata_full v) {
    UNITY_SETUP_INSTANCE_ID(v);
    vary o;
    o.pos=UnityObjectToClipPos(v.vertex);
    float3 n=UnityObjectToWorldNormal(v.normal);
    o.color=fixed4(v.color.rgb*(ShadeSH9(float4(n,1))+_LightColor0.rgb*saturate(dot(n,_WorldSpaceLightPos0.xyz))),1);
    UNITY_TRANSFER_FOG(o,o.pos);
    return o;
 }
 fixed4 frag(vary i):SV_Target {
    UNITY_APPLY_FOG(i.fogCoord,i.color);
    return i.color;
 }
 ENDCG
 }
 }
}
