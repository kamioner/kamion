Shader "Lab/FarForest" {
 Properties {
  _MainTex("Far Atlas", 2D) = "white" {}
  _NormalOcc("Far NormalOcc", 2D) = "bump" {}
  _Cutoff("Cutoff", Float) = 0.42
  _FogDensity("Fog Density", Float) = 0.0002
 }
 SubShader {
  Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
  Cull Off
  Pass {
   Tags { "LightMode"="ForwardBase" }
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #include "UnityCG.cginc"
   #include "Lighting.cginc"

   sampler2D _MainTex, _NormalOcc;
   float _Cutoff, _FogDensity;

   struct appdata {
    float4 vertex : POSITION;
    float3 normal : NORMAL;
    float2 uv0 : TEXCOORD0;
    float2 uv1 : TEXCOORD1;
   };

   struct v2f {
    float4 pos : SV_POSITION;
    float4 uvq : TEXCOORD0; // x=u, y=v, z=v*H, w=H
    float3 nWS : TEXCOORD1;
    float3 posWS : TEXCOORD2;
    float extraD : TEXCOORD3;
    UNITY_FOG_COORDS(4)
   };

   v2f vert(appdata v) {
    v2f o;
    o.pos = UnityObjectToClipPos(v.vertex);
    o.posWS = mul(unity_ObjectToWorld, v.vertex).xyz;
    o.nWS = UnityObjectToWorldNormal(v.normal);
    float h = v.uv1.y;
    o.uvq = h > 0.001 ? float4(v.uv0.x, v.uv0.y, v.uv0.y * h, h) : float4(v.uv0.x, v.uv0.y, v.uv0.y, 1.0);
    o.extraD = max(v.uv1.x, 0.0);
    UNITY_TRANSFER_FOG(o, o.pos);
    return o;
   }

   fixed4 frag(v2f i) : SV_Target {
    float2 uv = float2(i.uvq.x, i.uvq.z / max(i.uvq.w, 1e-4));
    fixed4 tex = tex2D(_MainTex, uv);
    clip(tex.a - _Cutoff);
    fixed4 nm = tex2D(_NormalOcc, uv);
    float3 n = normalize(lerp(normalize(i.nWS), float3(0,1,0), 0.45));
    float occ = lerp(1.0, max(nm.b, 0.45), 0.45);
    float nol = saturate(dot(n, _WorldSpaceLightPos0.xyz));
    float3 amb = ShadeSH9(float4(0,1,0,1)) * 0.85 + ShadeSH9(float4(n,1)) * 0.25;
    float3 col = tex.rgb * (amb * occ + _LightColor0.rgb * (nol * 0.85));
    // Extra Beer-Lambert haze over the foreshortened distance beyond the tile edge.
    float haze = 1.0 - exp(-i.extraD * _FogDensity * 1.15);
    col = lerp(col, unity_FogColor.rgb, saturate(haze));
    fixed4 outCol = fixed4(col, 1);
    UNITY_APPLY_FOG(i.fogCoord, outCol);
    return outCol;
   }
   ENDCG
  }
 }
}
