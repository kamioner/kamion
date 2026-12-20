Shader "Lab/VegImpostor" {
 Properties {
  _MainTex("Views", 2D) = "white" {}
  _NormalOcc("Normal XY + SkyVis B", 2D) = "bump" {}
  _Tint("Tint (sRGB)", Color) = (1,1,1,1)
  _Views("View count", Float) = 6
  _Cutoff("Cutoff", Float) = 0.45
  _Transmission("Transmission", Float) = 0.25
  _VisAmb("Vis Ambient", Float) = 0.55
  _VisSun("Vis Sun", Float) = 0.30
  _TreeVar("TreeVar (br, hue, unused, unused)", Vector) = (0.10, 0.04, 0, 1.4)
  _FadeStart("Fade Start", Float) = 0
  _FadeEnd("Fade End", Float) = 0
 }
 SubShader {
  Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
  Cull Off
  Pass {
   Tags { "LightMode"="ForwardBase" }
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #pragma multi_compile_fog
   #include "UnityCG.cginc"
   #include "Lighting.cginc"

   sampler2D _MainTex, _NormalOcc;
   float4 _MainTex_TexelSize;
   float4 _Tint, _TreeVar;
   float _Views, _Cutoff, _Transmission, _VisAmb, _VisSun, _FadeStart, _FadeEnd;

   float2 TreeSeed() {
    float3 ax = unity_ObjectToWorld._m00_m10_m20;
    float3 az = unity_ObjectToWorld._m02_m12_m22;
    float2 k = float2(
     dot(float3(ax.x, ax.z, az.z), float3(127.1, 311.7, 74.7)),
     dot(float3(ax.z, az.x, ax.y + 1.0), float3(269.5, 183.3, 246.1)));
    return frac(sin(k) * 43758.5453);
   }

   float3 TreeTint(float2 s) {
    float h = _TreeVar.y * (s.y * 2.0 - 1.0);
    return float3(1.0 + h, 1.0, 1.0 - 1.4 * h) * (1.0 + _TreeVar.x * (s.x * 2.0 - 1.0));
   }

   struct appdata {
    float4 vertex : POSITION;
    float2 uv : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
   };

   struct v2f {
    float4 pos : SV_POSITION;
    float4 uv : TEXCOORD0;
    float3 rightWS : TEXCOORD1;
    float3 upWS : TEXCOORD2;
    float3 toCamWS : TEXCOORD3;
    float3 tvar : TEXCOORD4;
    float blendT : TEXCOORD5;
    float fadeCut : TEXCOORD6;
    UNITY_FOG_COORDS(7)
   };

   v2f vert(appdata v) {
    UNITY_SETUP_INSTANCE_ID(v);
    v2f o;
    float3 ax = unity_ObjectToWorld._m00_m10_m20;
    float3 ay = unity_ObjectToWorld._m01_m11_m21;
    float3 az = unity_ObjectToWorld._m02_m12_m22;
    float3 origin = unity_ObjectToWorld._m03_m13_m23;
    float3 d = _WorldSpaceCameraPos - origin;

    // Exact Kamion/Vegetation azimuth convention matching make_trees.py.
    float a = atan2(-dot(d, ax), dot(d, az));
    float sa, ca;
    sincos(a, sa, ca);
    float3 rightL = float3(-ca, 0.0, -sa);
    float3 posOS = rightL * ((v.uv.x * 2.0 - 1.0) * abs(v.vertex.x)) + float3(0.0, v.vertex.y, 0.0);
    float3 world = mul(unity_ObjectToWorld, float4(posOS, 1.0)).xyz;
    o.pos = UnityWorldToClipPos(world);

    float n = max(_Views, 1.0);
    float f = a * (n / (2.0 * UNITY_PI));
    f = f < 0.0 ? f + n : f;
    float i0 = floor(f);
    float i1 = (i0 + 1.0 >= n) ? 0.0 : i0 + 1.0;
    // Cross-fade only across the middle 24 deg of each 60 deg sector (no melting double image).
    o.blendT = smoothstep(0.3, 0.7, f - i0);
    o.uv = float4((i0 + v.uv.x) / n, v.uv.y, (i1 + v.uv.x) / n, v.uv.y);

    o.rightWS = normalize(mul((float3x3)unity_ObjectToWorld, rightL));
    o.upWS = normalize(ay);
    o.toCamWS = normalize(mul((float3x3)unity_ObjectToWorld, float3(-sa, 0.0, ca)));
    o.tvar = TreeTint(TreeSeed());

    float cut = _Cutoff;
    if (_FadeEnd > _FadeStart) {
     float dist = length(d);
     float ff = saturate((dist - _FadeStart) / max(_FadeEnd - _FadeStart, 0.001));
     cut = lerp(1.02, _Cutoff, ff);
    }
    o.fadeCut = cut;
    UNITY_TRANSFER_FOG(o, o.pos);
    return o;
   }

   fixed4 frag(v2f i) : SV_Target {
    fixed4 t0 = tex2D(_MainTex, i.uv.xy);
    fixed4 t1 = tex2D(_MainTex, i.uv.zw);
    fixed4 tex = lerp(t0, t1, i.blendT);
    float cut = i.fadeCut;
    if (cut < 1.0) {
     float2 tp = i.uv.xy * _MainTex_TexelSize.zw;
     float m = 0.5 * log2(max(max(dot(ddx(tp), ddx(tp)), dot(ddy(tp), ddy(tp))), 1e-8));
     cut -= 0.26 * saturate(m - 1.0); // WORKING_VALUE mip fill
    }
    clip(tex.a - cut);

    fixed4 no = lerp(tex2D(_NormalOcc, i.uv.xy), tex2D(_NormalOcc, i.uv.zw), i.blendT);
    float2 nxy = no.xy * 2.0 - 1.0;
    float nz = sqrt(saturate(1.0 - dot(nxy, nxy)));
    float3 nWS = normalize(nxy.x * i.rightWS + nxy.y * i.upWS + nz * i.toCamWS);
    float occA = lerp(1.0, max(no.b, 0.25), _VisAmb);
    float occS = lerp(1.0, max(no.b, 0.25), _VisSun);

    float3 albedo = tex.rgb * _Tint.rgb * i.tvar;
    float nol = dot(nWS, _WorldSpaceLightPos0.xyz);
    float sun = saturate(nol) + _Transmission * saturate(-nol);
    float3 amb = ShadeSH9(float4(nWS, 1)) * 0.85 + ShadeSH9(float4(0,1,0,1)) * 0.25;
    fixed4 col = fixed4(albedo * (amb * occA + _LightColor0.rgb * (sun * occS)), 1);
    UNITY_APPLY_FOG(i.fogCoord, col);
    return col;
   }
   ENDCG
  }
 }
}
