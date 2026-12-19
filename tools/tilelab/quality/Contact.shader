Shader "Lab/Contact" {
 Properties { _Alpha("Alpha", Float) = 0.42 }
 SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" }
 Pass {
 Tags {"LightMode"="ForwardBase"}
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off
 Cull Off
 Offset -1, -1
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 float _Alpha;
 struct input { float4 vertex:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct vary { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
 vary vert(input v) {
    UNITY_SETUP_INSTANCE_ID(v);
    vary o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.uv=v.uv;
    return o;
 }
 fixed4 frag(vary i):SV_Target {
    float2 p=i.uv*2-1;
    float r=dot(p,p);
    clip(1-r);
    float fall=saturate(1-r);
    fall*=fall;
    return fixed4(0.07,0.08,0.05, _Alpha*fall);
 }
 ENDCG
 }
 }
}
