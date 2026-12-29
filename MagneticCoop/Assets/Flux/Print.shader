Shader "Flux/Marking" {
Properties {
    _Pattern("Silkscreen",2D)="white"{}
    _BaseColor("Paint",Color)=(1,1,1,1)
    _Back("Backing",Color)=(.02,.04,.08,1)
    _Grain("Wear",2D)="gray"{}
    _Glow("Radiance",Float)=0
}
SubShader {
    Tags{"Queue"="Transparent-10" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent"}
    Pass {
    Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
    HLSLPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #pragma multi_compile_fog
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    TEXTURE2D(_Pattern);SAMPLER(sampler_Pattern);
    TEXTURE2D(_Grain);SAMPLER(sampler_Grain);
    CBUFFER_START(UnityPerMaterial)
    float4 _BaseColor,_Back;
    float _Glow;
    CBUFFER_END
    struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0;float fog:TEXCOORD1;};
    V vert(float3 p:POSITION,float2 uv:TEXCOORD0){
        V o;o.p=TransformObjectToHClip(p);o.uv=uv;o.fog=ComputeFogFactor(o.p.z);return o;
    }
    half4 frag(V i):SV_Target{
        float m=SAMPLE_TEXTURE2D(_Pattern,sampler_Pattern,i.uv).r;
        float3 g=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,i.uv*1.72).rgb;
        float4 c=lerp(_Back,_BaseColor,m*(1-.3*g.b));
        c.rgb*=.74+.22*g.r+_Glow*(.64+.36*i.uv.y);
        return half4(MixFog(c.rgb,i.fog),c.a);
    }
    ENDHLSL
    }
}
}
