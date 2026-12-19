Shader "Lab/Props" {
 Properties {
  _MainTex("Albedo", 2D) = "white" {}
  _BumpMap("Normal", 2D) = "bump" {}
  _RoughMap("Roughness", 2D) = "white" {}
  _Cutoff("Cutoff", Float) = 0
  _Metallic("Metallic", Float) = 0
 }
 SubShader {
 Pass {
 Tags {"LightMode"="ForwardBase"}
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #pragma multi_compile_fog
 #include "UnityCG.cginc"
 #include "Lighting.cginc"
 sampler2D _MainTex, _BumpMap, _RoughMap;
 float _Cutoff, _Metallic;
 struct vary {
    float4 pos:SV_POSITION;
    float2 uv:TEXCOORD0;
    float3 n:TEXCOORD1;
    float3 t:TEXCOORD2;
    float3 b:TEXCOORD3;
    UNITY_FOG_COORDS(4)
 };
 vary vert(appdata_tan v) {
    UNITY_SETUP_INSTANCE_ID(v);
    vary o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.uv=v.texcoord.xy;
    o.n=UnityObjectToWorldNormal(v.normal);
    o.t=UnityObjectToWorldDir(v.tangent.xyz);
    o.b=cross(o.n,o.t)*v.tangent.w;
    UNITY_TRANSFER_FOG(o,o.pos);
    return o;
 }
 fixed4 frag(vary i):SV_Target {
    fixed4 albedo=tex2D(_MainTex,i.uv);
    clip(albedo.a-_Cutoff);
    float3 nmap=tex2D(_BumpMap,i.uv).xyz*2-1;
    float3 n=normalize(i.t*nmap.x+i.b*nmap.y+i.n*nmap.z);
    float rough=tex2D(_RoughMap,i.uv).r;
    float ndotl=saturate(dot(n,_WorldSpaceLightPos0.xyz));
    float3 view=normalize(_WorldSpaceCameraPos-mul(unity_ObjectToWorld,float4(0,0,0,1)).xyz);
    float3 halfv=normalize(view+_WorldSpaceLightPos0.xyz);
    float spec=pow(saturate(dot(n,halfv)),lerp(8,64,1-rough))*(1-rough)*(0.04+0.6*_Metallic);
    float3 lit=albedo.rgb*(ShadeSH9(float4(n,1))+_LightColor0.rgb*ndotl)+_LightColor0.rgb*spec*ndotl;
    fixed4 col=fixed4(lit,1);
    UNITY_APPLY_FOG(i.fogCoord,col);
    return col;
 }
 ENDCG
 }
 }
}
