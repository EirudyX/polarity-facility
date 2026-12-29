#ifndef FLUX_CHAMBER
#define FLUX_CHAMBER
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
TEXTURE2D(_Grain);
SAMPLER(sampler_Grain);
float4 _FluxBody0, _FluxBody1, _FluxBody2;
float4 _FluxRGB0, _FluxRGB1, _FluxRGB2;

struct V {
    float4 p:SV_POSITION;
    float3 w:TEXCOORD0;
    float3 n:TEXCOORD1;
    float3 obj:TEXCOORD2;
    float fog:TEXCOORD3;
};
V vert(float4 p:POSITION,float3 n:NORMAL){
    V o; o.w=TransformObjectToWorld(p.xyz); o.p=TransformWorldToHClip(o.w);
    o.n=TransformObjectToWorldNormal(n);o.obj=p.xyz;
    o.fog=ComputeFogFactor(o.p.z);return o;
}
float4 Grain(float2 uv){return SAMPLE_TEXTURE2D(_Grain,sampler_Grain,uv);}
float softBox(float2 v,float2 radius,float softness){
    return 1-smoothstep(-softness,softness,max(abs(v.x)-radius.x,abs(v.y)-radius.y));
}
float maskAA(float d,float aa){return saturate(.5-d/max(.00001,aa));}
float3 bodyLight(float3 w,float3 n,float3 toEye,float4 ball,float4 tint,inout float shade){
    float3 delta=ball.xyz-w;
    float heights=dot(delta,n);
    float r2=dot(delta,delta);
    float rad2=max(0,r2-heights*heights);
    float horizontal=saturate(n.y*4);
    float contact=saturate(1.55-heights*1.8);
    shade *= 1-ball.w*horizontal*(.38*exp2(-rad2*2.4)+.53*contact*exp2(-rad2*13))*saturate((4-heights)*.45)*step(0,heights);
    float3 mir=delta-2*n*heights;
    float3 lineDir=normalize(toEye+n*.01);
    float projected=max(0,dot(-mir,lineDir));
    float3 err=mir+projected*lineDir;
    float glint=exp2(-dot(err,err)*8)*saturate(1.2-r2*.08);
    float spill=1/(1+3*r2);
    return ball.w*tint.xyz*(spill*spill*1.45+.28*glint)*saturate(heights*2);
}
float3 fixture(float3 refl,float3 origin,float blur){
    // Approximate the long ceiling slots and high lateral windows in the clearcoat.
    float2 hit=origin.xz+refl.xz*max(1,39-origin.y)/max(.08,refl.y);
    float2 grid=abs(frac((hit+float2(0,4))/float2(17,12)+.5)-.5);
    float width=blur+.6*max(fwidth(grid.y),fwidth(grid.x));
    float slot=softBox(grid,float2(.435,.052),width)*smoothstep(.03,.50,refl.y);
    slot*=lerp(1,.23,smoothstep(.08,.154,blur));
    float2 sideHit=origin.zy+refl.zy*max(1,27-abs(origin.x-53))/max(abs(refl.x),.06);
    float x=abs(frac((sideHit.x+4)/12+.5)-.5);
    float window=softBox(float2(x,(sideHit.y-8)*.065),float2(.23,.2),width)*smoothstep(.2,.6,abs(refl.x));
    return float3(.64,.84,1)*(.05+slot*.93+window*.77);
}
#endif
