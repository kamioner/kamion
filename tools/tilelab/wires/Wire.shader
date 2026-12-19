Shader "Lab/Wire" {
 Properties {
  _Color("Albedo", Color) = (0.11, 0.11, 0.105, 1)
  _MinPixels("Minimum core width (px)", Float) = 1.2
  _AAPixels("Anti-aliasing fringe per side (px)", Float) = 1.0
  _MaxAlpha("Maximum opacity", Range(0,1)) = 0.95
  _AlphaGamma("Coverage-to-alpha exponent", Range(0.25,1)) = 0.5
 }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" }
  Pass {
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #include "UnityCG.cginc"
   float4 _Color;
   float _MinPixels, _AAPixels, _MaxAlpha, _AlphaGamma;
   struct app {
    float4 vertex:POSITION;
    float4 color:COLOR;
    float2 uv:TEXCOORD0;
   };
   struct vary {
    float4 pos:SV_POSITION;
    float2 wline:TEXCOORD0;
    float alpha:TEXCOORD1;
    UNITY_FOG_COORDS(2)
   };
   vary vert(app v) {
    vary o;
    float side = v.uv.x >= 0.0 ? 1.0 : -1.0;
    float hw = max(v.uv.y, 1e-4);
    float3 pw = mul(unity_ObjectToWorld, v.vertex).xyz;
    pw.y -= side * hw;
    float3 t = normalize(mul((float3x3)unity_ObjectToWorld, v.color.rgb * 2.0 - 1.0));
    float3 toCam = _WorldSpaceCameraPos - pw;
    float dist = length(toCam);
    float3 s = cross(t, toCam / max(dist, 1e-4));
    float sl = length(s);
    s = sl > 1e-3 ? s / sl : float3(0, 1, 0);
    float px = 2.0 * dist / (abs(UNITY_MATRIX_P._m11) * max(_ScreenParams.y, 1.0));
    float hwPx = hw / px;
    float corePx = max(hwPx, 0.5 * _MinPixels);
    float outPx = corePx + _AAPixels;
    pw += s * side * (outPx * px);
    o.pos = UnityWorldToClipPos(pw);
    o.wline = float2(side * outPx, corePx);
    o.alpha = pow(saturate(hwPx / corePx), _AlphaGamma) * _MaxAlpha;
    UNITY_TRANSFER_FOG(o, o.pos);
    return o;
   }
   fixed4 frag(vary i):SV_Target {
    float d = abs(i.wline.x);
    float c = i.wline.y;
    float cov = saturate(min(d + 0.5, c) - max(d - 0.5, -c));
    fixed4 col = fixed4(_Color.rgb, i.alpha * cov);
    UNITY_APPLY_FOG(i.fogCoord, col);
    return col;
   }
   ENDCG
  }
 }
}
