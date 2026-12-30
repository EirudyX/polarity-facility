Shader "Polarity/Lift/Condensation"
{
    SubShader
    {
        Tags { "Queue"="Transparent+33" "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off Blend SrcAlpha One Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "SkyGrain.cginc"
            struct input { float4 vertex:POSITION;float4 uv:TEXCOORD0;float4 type:TEXCOORD1;float4 color:COLOR; };
            struct vary { float4 pos:SV_POSITION;float4 uv:TEXCOORD0;float4 color:COLOR; };
            vary vert(input v)
            {
                vary o;
                float2 r=v.uv.xy*v.uv.zw;
                float3 p=v.vertex.xyz;
                if(v.type.x==2) p.xz+=r;
                else p+=UNITY_MATRIX_V[0].xyz*r.x+UNITY_MATRIX_V[1].xyz*r.y;
                o.pos=mul(UNITY_MATRIX_VP,float4(p,1));
                o.uv=float4(v.uv.xy,v.type.xy);
                o.color=v.color;
                return o;
            }
            half4 frag(vary i):SV_Target
            {
                float2 uv=i.uv.xy;
                float d=dot(uv,uv);
                float intensity=0;
                if(i.uv.z<.5)intensity=pow(saturate(1-d),3)/(1+7*d);
                else if(i.uv.z<1.5){
                    float2 p=uv*2.4+i.uv.w;
                    float gas=.62*noise2(p)+.38*noise2(p*2.6+3);
                    intensity=smoothstep(.24,.86,gas)*pow(saturate(1-d),2);
                }
                else if(i.uv.z<2.5)intensity=(1-smoothstep(.007,.069,abs(sqrt(d)-.91)))+.18*(1-smoothstep(.75,.93,sqrt(d)));
                else intensity=saturate(1-d)*saturate(1.8-abs(uv.x*2));
                return half4(i.color.rgb,i.color.a*intensity);
            }
            ENDCG
        }
    }
}
