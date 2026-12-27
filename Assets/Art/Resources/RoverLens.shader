Shader "Polarity/RoverLens" {
Properties { _MainTex("Image",2D)="white"{} }
SubShader {
Cull Off ZWrite Off ZTest Always
Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
float4 _Center,_Edge;
float wall(float2 uv){
 float2 d=_Edge.zw-_Edge.xy;
 float boundary=_Edge.x+(uv.y-_Edge.y)*d.x/max(.001,d.y);
 return 1-smoothstep(boundary-.012,boundary,uv.x);
}
sampler2D _MainTex;
struct vout {float4 pos:SV_POSITION;float2 uv:TEXCOORD0; float3 n:TEXCOORD1;float3 v:TEXCOORD2;};
vout vert(appdata_base a){vout o;o.pos=UnityObjectToClipPos(a.vertex);o.uv=a.texcoord.xy;o.n=UnityObjectToWorldNormal(a.normal);o.v=WorldSpaceViewDir(a.vertex);return o;}
float4 frag(vout i):SV_Target {
float2 aspect=float2(_Center.w,1);
float2 p=(i.uv-_Center.xy)*aspect;
float r=length(p);
float f=1-smoothstep(.025,.285,r);
f*=smoothstep(.35,.58,i.uv.y)*(1-smoothstep(.45,.68,i.uv.x));
float2 offset=(p*.95+float2(p.y,-p.x)*.55)*f*f*_Center.z;
float2 source=clamp(i.uv+offset/aspect,.002,.998);
return tex2D(_MainTex,lerp(i.uv,source,wall(i.uv)*wall(source)));
}
ENDCG
}
}
}
