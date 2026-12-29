Shader "Flux/Laminate" {
Properties { _Tint("Glass",Color)=(.55,.23,.86,.45) }
SubShader {
    Tags {"Queue"="Transparent-25" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent"}
    Pass {
        Cull Back ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        HLSLPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        struct V{float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float3 local:TEXCOORD2;};
        float4 _Tint;
        V vert(float4 p:POSITION,float3 n:NORMAL){
            V o;o.local=p.xyz;o.w=TransformObjectToWorld(p.xyz);
            o.p=TransformWorldToHClip(o.w);o.n=TransformObjectToWorldNormal(n);return o;
        }
        half4 frag(V i):SV_Target{
            float3 v=GetWorldSpaceNormalizeViewDir(i.w);
            float3 q=.5-abs(i.local);
            float e=max(min(q.x,q.y),max(min(q.y,q.z),min(q.x,q.z)));
            float border=1-smoothstep(.001,.006,e);
            float sheen=pow(1-saturate(dot(v,i.n)),3);
            float2 st=float2(i.w.x+i.w.z,i.w.y);
            float stripe=1-smoothstep(.003,.008,abs(frac((st.y+.4)*.5)-.5));
            float ticks=step(.6,frac(st.x*2+st.y));
            float fade=saturate(distance(i.w,GetCameraPositionWS())*.5);
            return half4(_Tint.rgb*(1+border+sheen),fade*_Tint.a*(.19+border*.62+.19*stripe*ticks+.39*sheen));
        }
        ENDHLSL
    }
}
}
