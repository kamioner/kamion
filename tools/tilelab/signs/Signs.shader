Shader "Lab/Signs" {
 Properties { _MainTex("Face", 2D) = "white" {} }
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
 struct input { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct vary { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed3 light:TEXCOORD1; UNITY_FOG_COORDS(2) };
 vary vert(input v) {
    UNITY_SETUP_INSTANCE_ID(v);
    vary o;
    o.pos = UnityObjectToClipPos(v.vertex);
    o.uv = v.uv;
    float3 n = UnityObjectToWorldNormal(v.normal);
    o.light = ShadeSH9(float4(n,1)) + _LightColor0.rgb * saturate(dot(n, _WorldSpaceLightPos0.xyz));
    UNITY_TRANSFER_FOG(o, o.pos);
    return o;
 }
 fixed4 frag(vary i) : SV_Target {
    fixed4 face = tex2D(_MainTex, i.uv);
    clip(face.a - 0.38);
    face.rgb *= i.light;
    UNITY_APPLY_FOG(i.fogCoord, face);
    return face;
 }
 ENDCG
 }
 }
}
