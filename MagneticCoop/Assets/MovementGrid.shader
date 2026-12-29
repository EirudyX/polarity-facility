Shader "Custom/MovementGrid" {
Properties { _ColorA("Tile A",Color)=(0.42,0.5,0.55,1) _ColorB("Tile B",Color)=(0.65,0.71,0.73,1) _TileSize("Tile size",Float)=1 }
SubShader { Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" } Pass {
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct A {float4 positionOS:POSITION; float3 normalOS:NORMAL;};
struct V {float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;};
CBUFFER_START(UnityPerMaterial)
float4 _ColorA,_ColorB;float _TileSize;
CBUFFER_END
V vert(A i){V o;o.world=TransformObjectToWorld(i.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(i.normalOS);return o;}
half4 frag(V i):SV_Target {float3 n=abs(normalize(i.normal));float2 uv=n.y>=n.x&&n.y>=n.z?i.world.xz:(n.x>=n.z?i.world.zy:i.world.xy);uv/=max(_TileSize,0.01);float checker=fmod(abs(floor(uv.x)+floor(uv.y)),2);float2 edge=min(frac(uv),1-frac(uv));float2 aa=max(fwidth(uv),0.0001);float line=min(smoothstep(0.018,0.018+aa.x,edge.x),smoothstep(0.018,0.018+aa.y,edge.y));float3 color=lerp(_ColorA.rgb,_ColorB.rgb,checker);color=lerp(color*0.35,color,line);float light=0.65+0.35*saturate(dot(normalize(i.normal),normalize(float3(0.4,1,0.3))));return half4(color*light,1);}
ENDHLSL
} } }
