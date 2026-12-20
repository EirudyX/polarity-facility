Shader "Polarity/RoverShell" {
Properties { _MainTex("Image",2D)="white"{} }
SubShader {
Tags { "Queue"="Transparent" } Blend One One ZWrite Off
Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
float4 _Center;
sampler2D _MainTex;
struct vout {float4 pos:SV_POSITION;float2 uv:TEXCOORD0; float3 n:TEXCOORD1;float3 v:TEXCOORD2;};
vout vert(appdata_base a){vout o;o.pos=UnityObjectToClipPos(a.vertex);o.uv=a.texcoord.xy;o.n=UnityObjectToWorldNormal(a.normal);o.v=WorldSpaceViewDir(a.vertex);return o;}
float4 frag(vout i):SV_Target {
float rim=pow(1-saturate(dot(normalize(i.n),normalize(i.v))),2.1);
return float4(float3(.52,.29,1)*rim*1.15,1);
}
ENDCG
}
}
}
