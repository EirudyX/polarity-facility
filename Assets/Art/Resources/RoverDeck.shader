Shader "Polarity/Rover Deck" {
Properties { _Car("Position",Vector)=(0,0,0,0) _Axis("Right",Vector)=(1,0,0,0) }
SubShader { Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
float4 _Car,_Axis;
struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1;};
V vert(appdata_base i){
 V o; o.pos=UnityObjectToClipPos(i.vertex);o.uv=i.texcoord;o.world=mul(unity_ObjectToWorld,i.vertex).xyz;return o;
}
float4 frag(V i):SV_Target {
 // UV is lateral offset and route distance.
 clip(max(i.uv.x-3,abs(i.uv.y-1218)-3.5));
 float2 d=i.world.xz-_Car.xz;
 float2 local=abs(float2(dot(d,_Axis.xz),dot(d,float2(-_Axis.z,_Axis.x))));
 float2 tile=abs(frac(i.uv/float2(3,3))-.5)*3;
 float edge=min(tile.x,tile.y);
 float2 a=fwidth(i.uv);
 float seam=1-smoothstep(.012,.026+min(.11,a.x*.4+a.y*.4),edge);
 float side=smoothstep(6.4,9,abs(i.uv.x));
 float shadow=1-smoothstep(-.2,.72,max(local.x-2.02,local.y-2.55));
 float grit=frac(sin(dot(floor(i.uv*64),float2(34.7,78.2)))*274.93);
 float wash=.5+.5*cos(i.uv.y*.524);
 float3 col=lerp(float3(.12,.19,.31),float3(.27,.39,.55),wash*.84);
 col+=grit*.023+.018*cos(i.uv.x*2.1);
 col*=1-.2*seam-.38*side;
 col+=float3(.16,.12,.07)*smoothstep(8,8.85,abs(i.uv.x));
 float headlight=(1-smoothstep(0,1.45,abs(local.x-1.37)))*(1-smoothstep(2.9,8,local.y));
 col+=float3(.06,.14,.16)*headlight*step(0,dot(d,float2(-_Axis.z,_Axis.x)));
 float ticks=step(.87,frac(i.uv.y/3))*smoothstep(7.4,7.8,abs(i.uv.x));
 float rail=abs(abs(i.uv.x)-8.2);
 col+=float3(.06,.57,.92)*(1-smoothstep(.038,.095+a.x,rail));
 col+=float3(.24,.64,.84)*ticks;
 col*=1-.64*shadow;
 return float4(lerp(col,float3(.055,.12,.235),smoothstep(36,109,length(d))),1);
}
ENDCG
} } }
