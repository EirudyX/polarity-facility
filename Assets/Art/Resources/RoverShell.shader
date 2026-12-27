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
float3 local=normalize(mul((float3x3)unity_WorldToObject,normalize(i.n)));
float bands=abs(frac(local.y*7-_Time.y*1.4)-.5);
float current=(1-smoothstep(.01,.055,bands))*smoothstep(.02,.4,rim);
return float4(lerp(float3(.23,.8,1),float3(.73,.32,1),saturate(.5+local.x))*rim*1.25+current*float3(.12,.31,.38),1);
}
ENDCG
}
}
}
