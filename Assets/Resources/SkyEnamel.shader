Shader "Polarity/Lift/Rolled enamel"
{
    Properties
    {
        [HideInInspector] _MainTex ("Plate coordinates", 2D)="white" {}
        _Color ("Enamel", Color) = (1,1,1,1)
        _Finish ("Finish", Float) = 0
        _Shine ("Gloss", Float) = .42
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard addshadow
        #pragma target 3.0
        #include "SkyGrain.cginc"
        float4 _Color;
        float _Finish, _Shine;
        struct Input { float3 worldPos; float3 worldNormal; float2 uv_MainTex; };
        void surf(Input i, inout SurfaceOutputStandard o)
        {
            float3 p=i.worldPos;
            float2 uv=p.xz + float2(.52,1.17)*p.y;
            float2 footprint=fwidth(uv);
            float detail=1-smoothstep(.035,.22,max(footprint.x,footprint.y));
            float wash=noise2(uv*.43);
            float rough=noise2(uv*2.4);
            float pits=noise2(uv*19);
            float scuff=noise2(uv*float2(5,72)+p.y*2);
            float stain=wash*.44+.28*rough+.15*pits+.13*scuff;
            float3 col=_Color.rgb;
            float edge=0;
            float face=saturate(i.worldNormal.y);
            // Individual enamel plates have rolled rims. The large running track uses
            // polar coordinates, so seams stay radial round the entire circumference.
            if (_Finish==1) {
                float2 lip=abs(i.uv_MainTex-.5);
                float d=.5-max(lip.x,lip.y);
                edge=(1-smoothstep(.006,.052,d))*detail*face;
                col*=1-.16*edge;
                col+=.083*detail*face*(1-smoothstep(.002,.012,abs(d-.024)));
                col*=1-.29*detail*face*(1-smoothstep(.009,.023,length(lip-.43)));
            }
            if (_Finish==2) {
                float2 rel=p.xz-float2(0,134);
                float r=length(rel);
                float k=r>93?108:r>61?77:46;
                float band=r-k;
                float spoke=atan2(rel.x,rel.y)*.15915494*(k==108?144:k==77?108:64);
                float2 plate=float2(spoke,band*.25);
                float2 side=abs(frac(plate+.5)-.5);
                float d=min(side.x,side.y);
                float panel=hash2(floor(plate))-.5;
                float rail=abs(abs(band)-5.78);
                float inlay=abs(abs(band)-3.94);
                float paint=smoothstep(.31,.5,stain);
                col*=.93+.12*panel-.32*smoothstep(5.62,5.93,abs(band))-.09*smoothstep(3.8,4,abs(band));
                col*=1-.36*(1-smoothstep(.003,.011,d))*detail;
                col+=.082*(1-smoothstep(.002,.008,abs(d-.019)))*detail;
                col*=1-.37*detail*(1-smoothstep(.008,.015,length(side-.051)));
                col=lerp(col,float3(.74,.44,.18),paint*(1-smoothstep(.046,.096,rail)));
                col=lerp(col,float3(.56,.62,.6),paint*(1-smoothstep(.025,.07,inlay))*step(.5,frac(spoke*2)));
                edge=smoothstep(5.1,8.1,abs(band))+.5*(1-smoothstep(0,.12,d))*detail;
            }
            float rust=smoothstep(.631,.79,stain+.081*edge)*(.17+.83*detail);
            rust+=.14*edge*rough;
            float scratch=smoothstep(.84,.98,scuff)*detail;
            col=lerp(col,float3(.41,.228,.116)*(.5+.66*rough),rust*.85);
            col*=.7+.28*wash+.13*rough+.08*pits;
            col+=scratch*float3(.085,.074,.054);
            o.Albedo=col;
            o.Smoothness=saturate(_Shine+.26*(rough-.5)+.16*scratch-.31*rust);
            o.Metallic=(_Finish==1?.26:.54)*(1-.8*rust);
            o.Alpha=1;
        }
        ENDCG
    }
    Fallback "Standard"
}
