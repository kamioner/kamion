Shader "Lab/VegCard" {
 Properties {
  _MainTex("Albedo", 2D) = "white" {}
  _Tint("Tint (sRGB)", Color) = (1,1,1,1)
  _Cutoff("Cutoff", Float) = 0.45
  _Transmission("Transmission", Float) = 0.25
  _CrownShade("Crown Shade", Float) = 0.35
  _TreeVar("TreeVar (br, hue, clump, freq)", Vector) = (0.10, 0.04, 0.16, 1.4)
  _FadeIn("Fade In (start, end, on, 0)", Vector) = (0,0,0,0)
  _FadeOut("Fade Out (start, end, on, 0)", Vector) = (0,0,0,0)
  _IsVerge("Is Verge", Float) = 0
  _CullMode("Cull", Float) = 0
 }
 SubShader {
  Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
  Pass {
   Name "ForwardBase"
   Tags { "LightMode"="ForwardBase" }
   Cull [_CullMode]
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #pragma multi_compile_fwdbase
   #pragma multi_compile_fog
   #include "UnityCG.cginc"
   #include "Lighting.cginc"
   #include "AutoLight.cginc"

   sampler2D _MainTex;
   float4 _MainTex_TexelSize;
   float4 _Tint, _TreeVar, _FadeIn, _FadeOut;
   float _Cutoff, _Transmission, _CrownShade, _IsVerge;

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

   float IGN(float2 p) {
    return frac(52.9829189 * frac(dot(p, float2(0.06711056, 0.00583715))));
   }

   struct v2f {
    float4 pos : SV_POSITION;
    float2 uv : TEXCOORD0;
    float3 nWS : TEXCOORD1;
    float3 posWS : TEXCOORD2;
    float3 tvar : TEXCOORD3;
    float2 clumpVis : TEXCOORD4; // x = clump, y = visibility 0..1 (LOD cross-fade)
    float4 col : COLOR;
    SHADOW_COORDS(5)
    UNITY_FOG_COORDS(6)
   };

   v2f vert(appdata_full v) {
    UNITY_SETUP_INSTANCE_ID(v);
    v2f o;
    o.pos = UnityObjectToClipPos(v.vertex);
    o.uv = v.texcoord.xy;
    o.posWS = mul(unity_ObjectToWorld, v.vertex).xyz;
    o.nWS = UnityObjectToWorldNormal(v.normal);
    o.col = v.color;

    if (_IsVerge > 0.5) {
     o.tvar = float3(1, 1, 1);
     o.clumpVis = float2(0, 1);
    } else {
     float2 s = TreeSeed();
     o.tvar = TreeTint(s);
     float3 p = v.vertex.xyz * _TreeVar.w + float3(s.x, s.y, s.x + s.y) * 17.0;
     float clump = sin(p.x + 1.7 * sin(p.z * 0.83 + p.y * 0.6)) * sin(p.y * 1.31 + 1.3 * sin(p.x * 0.71 - p.z * 1.13)) * step(0.001, _TreeVar.z);
     o.tvar *= (1.0 + 0.5 * _TreeVar.z * clump);
     float vis = 1.0;
     if (_FadeIn.z > 0.5 || _FadeOut.z > 0.5) {
      float d = distance(_WorldSpaceCameraPos, unity_ObjectToWorld._m03_m13_m23);
      if (_FadeIn.z > 0.5) vis *= saturate((d - _FadeIn.x) / max(_FadeIn.y - _FadeIn.x, 0.001));
      if (_FadeOut.z > 0.5) vis *= (1.0 - saturate((d - _FadeOut.x) / max(_FadeOut.y - _FadeOut.x, 0.001)));
     }
     o.clumpVis = float2(clump, vis);
    }
    TRANSFER_SHADOW(o);
    UNITY_TRANSFER_FOG(o, o.pos);
    return o;
   }

   fixed4 frag(v2f i, fixed facing : VFACE) : SV_Target {
    fixed4 tex = tex2D(_MainTex, i.uv);
    float vis = i.clumpVis.y;
    if (_Cutoff > 0.01) {
     float cut = lerp(1.02, _Cutoff, vis);
     if (cut < 1.0) {
      float2 t = i.uv * _MainTex_TexelSize.zw;
      float m = 0.5 * log2(max(max(dot(ddx(t), ddx(t)), dot(ddy(t), ddy(t))), 1e-8));
      cut -= 0.18 * saturate(m - 1.0); // WORKING_VALUE mip fill
     }
     clip(tex.a - cut);
    } else if (vis < 0.999) {
     clip(vis - IGN(i.pos.xy));
    }

    float3 n = normalize(i.nWS);
    float3 nUnflip = n;
    n = facing > 0 ? n : -n;
    float3 albedo = tex.rgb * _Tint.rgb * i.tvar;
    if (_IsVerge > 0.5) {
     // Verge atlas rows: 0..0.25 short, 0.25..0.5 tall. Ground-foot darkening inside each row.
     float rowV = frac(i.uv.y * 4.0);
     albedo *= lerp(0.76, 1.05, saturate(rowV)) * i.col.rgb;
     n = normalize(lerp(n, float3(0,1,0), 0.55));
    }

    float atten = _IsVerge > 0.5 ? 1.0 : SHADOW_ATTENUATION(i);
    float nol = dot(n, _WorldSpaceLightPos0.xyz);
    float sun = saturate(nol) + _Transmission * saturate(-nol);
    float occA = _IsVerge > 0.5 ? 1.0 : lerp(1.0 - _CrownShade, 1.0, smoothstep(-0.6, 0.75, nUnflip.y + 0.35 * i.clumpVis.x));
    float3 amb = ShadeSH9(float4(n, 1)) * 0.85 + ShadeSH9(float4(0,1,0,1)) * 0.25;
    float3 lit = albedo * (amb * occA + _LightColor0.rgb * (sun * lerp(0.45, 1.0, atten)));
    fixed4 col = fixed4(lit, 1);
    UNITY_APPLY_FOG(i.fogCoord, col);
    return col;
   }
   ENDCG
  }
  Pass {
   Name "ShadowCaster"
   Tags { "LightMode"="ShadowCaster" }
   Cull [_CullMode]
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #pragma multi_compile_shadowcaster
   #include "UnityCG.cginc"

   sampler2D _MainTex;
   float _Cutoff;
   float4 _FadeIn, _FadeOut;

   struct v2f {
    V2F_SHADOW_CASTER;
    float2 uv : TEXCOORD1;
    float vis : TEXCOORD2;
   };

   v2f vert(appdata_base v) {
    UNITY_SETUP_INSTANCE_ID(v);
    v2f o;
    o.uv = v.texcoord.xy;
    float vis = 1.0;
    if (_FadeIn.z > 0.5 || _FadeOut.z > 0.5) {
     float d = distance(_WorldSpaceCameraPos, unity_ObjectToWorld._m03_m13_m23);
     if (_FadeIn.z > 0.5) vis *= saturate((d - _FadeIn.x) / max(_FadeIn.y - _FadeIn.x, 0.001));
     if (_FadeOut.z > 0.5) vis *= (1.0 - saturate((d - _FadeOut.x) / max(_FadeOut.y - _FadeOut.x, 0.001)));
    }
    o.vis = vis;
    TRANSFER_SHADOW_CASTER_NORMALOFFSET(o);
    return o;
   }

   float4 frag(v2f i) : SV_Target {
    if (_Cutoff > 0.01) {
     fixed a = tex2D(_MainTex, i.uv).a;
     clip(a - lerp(1.02, _Cutoff, i.vis));
    }
    SHADOW_CASTER_FRAGMENT(i);
   }
   ENDCG
  }
 }
}
