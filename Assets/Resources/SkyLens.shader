Shader "Hidden/Polarity/Lift/Lens"
{
    Properties { _MainTex ("Frame", 2D)="black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        #include "SkyGrain.cginc"
        sampler2D _MainTex,_Haze,_Light,_Wide;
        UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
        float4 _MainTex_TexelSize;
        float3 _Eye,_Right,_Up,_Look;
        float2 _Axis;
        float _Size,_Clock,_Day;
        float2 coords(float2 uv)
        {
            #if UNITY_UV_STARTS_AT_TOP
            if (_MainTex_TexelSize.y<0) uv.y=1-uv.y;
            #endif
            return uv;
        }
        float depth(float2 uv)
        {
            float d=SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv);
            #if defined(UNITY_REVERSED_Z)
            d=1-d;
            #endif
            return lerp(_ProjectionParams.y,_ProjectionParams.z,d);
        }
        // Reconstruct the actual orthographic ray, including the moving near plane.
        float3 origin(float2 uv){return _Eye+(uv.x*2-1)*_Right+(uv.y*2-1)*_Up;}
        float clouds(float2 uv)
        {
            return .55*noise2(uv)+.28*noise2(uv*2.13)+.12*noise2(uv*4.53)+.05*noise2(uv*10.7);
        }
        // The hatch opens over a cold morning inversion. Draw a distant sun, ridges
        // of slag and a lower layer of cloud behind the actual ascending cage.
        float3 dawn(float2 uv)
        {
            float2 p=uv;
            p.x=(p.x-.5)*length(_Right)/_Size;
            float2 sun=p-float2(-.485,.704);
            float r=length(sun);
            float3 sky=lerp(float3(1,.77,.54),float3(.23,.51,.67),smoothstep(.44,1.07,p.y));
            float2 wind=float2(_Clock*.013,0);
            float cirrus=clouds(p*float2(2.6,14)-wind);
            sky=lerp(sky,float3(1,.81,.64),smoothstep(.48,.79,cirrus)*.6);
            sky+=float3(.52,.233,.07)*exp(-r*5);
            sky=lerp(sky,float3(1.24,1.16,.94),1-smoothstep(.078,.081,r));
            [unroll]
            for(int k=0;k<4;k++)
            {
                float z=k/3.;
                float x=p.x*float(4+k)+k*91.6;
                float bank=.39-.44*z+.35*abs(p.x+.12)+.31*(clouds(float2(x,2+k))-.4);
                float mask=1-smoothstep(bank-.003,bank+.002,p.y);
                float3 rock=lerp(float3(.66,.6,.56),float3(.093,.22,.3),z);
                rock+=exp(-r*3.8)*float3(.5,.22,.12);
                sky=lerp(sky,rock,mask);
                float wisp=clouds(float2(4*p.x,18*p.y)+wind*(k+1)+19.4*k);
                float mist=smoothstep(.19,.86,wisp)*exp(-abs(p.y-.48+z*.38)*7);
                sky=lerp(sky,lerp(float3(1,.86,.64),float3(.57,.79,.86),z),mist*.85);
            }
            return sky+float3(.13,.07,.02)*exp(-r*4);
        }
        float4 haze(v2f_img i):SV_Target
        {
            float2 uv=coords(i.uv);
            float3 o=origin(uv);
            float d=depth(uv);
            float start=max(0,(-.6-o.y)/_Look.y);
            float end=min(d,(-62-o.y)/_Look.y);
            if(end<=start||_Day>.98)return 0;
            float3 sum=0;
            float tr=1;
            float ds=(end-start)/8;
            float jitter=hash2(floor(i.pos.xy))*.45+.28;
            [unroll]
            for(int n=0;n<8;n++)
            {
                float3 p=o+_Look*(start+(n+jitter)*ds);
                float2 q=p.xz*float2(.106,.134)*lerp(1,.28,smoothstep(19,120,_Size))+float2(.043,-.032)*_Clock+p.y*.014;
                float vapor=noise2(q+noise2(q*1.8+_Clock*.037)*.7);
                float mist=.45*noise2(q*3.3+vapor)+.55*vapor;
                float layer=exp(-abs(p.y+9+vapor*8)*.135);
                float plume=smoothstep(.4,.86,mist);
                float density=.006+.011*smoothstep(3,38,-p.y)+plume*layer*.142;
                float3 tint=lerp(float3(.04,.122,.19),float3(.27,.49,.54),plume*layer);
                tint+=float3(.24,.10,.017)*saturate(noise2(q*.27)*3.8-2.35)*layer;
                float a=1-exp(-ds*density);
                sum+=a*tr*tint;
                tr*=1-a;
            }
            return float4(sum,1-tr)*(1-_Day);
        }
        half4 isolate(v2f_img i):SV_Target
        {
            float3 c=tex2D(_MainTex,i.uv).rgb;
            float hi=max(c.r,max(c.g,c.b)), sat=hi-min(c.r,min(c.g,c.b));
            return half4(min(2,c)*smoothstep(.64,1.11,hi)*(.28+.72*smoothstep(.06,.45,sat)),1);
        }
        half4 soften(v2f_img i):SV_Target
        {
            float2 d=_Axis*_MainTex_TexelSize.xy;
            half4 col=tex2D(_MainTex,i.uv)*.227;
            col+=(tex2D(_MainTex,i.uv+d*1.385)+tex2D(_MainTex,i.uv-d*1.385))*.3162;
            col+=(tex2D(_MainTex,i.uv+d*3.231)+tex2D(_MainTex,i.uv-d*3.231))*.0703;
            return col;
        }
        float recess(float2 uv,float2 v,float d,float r)
        {
            float a=d-depth(uv+v), b=d-depth(uv-v);
            // Reject depth slopes and silhouettes which cannot cast contact shadows.
            float bend=saturate((a+b-.016)/r);
            float proximity=1-smoothstep(.3,2.5,max(abs(a),abs(b)));
            return bend*proximity;
        }
        half4 grade(v2f_img i):SV_Target
        {
            float2 uv=coords(i.uv);
            float d=depth(uv);
            float3 p=origin(uv)+d*_Look;
            float3 scene=tex2D(_MainTex,i.uv).rgb;
            if(_Day>.95 && d>_ProjectionParams.z-.2)
                return float4(dawn(uv),1);
            float2 unit=float2(1/length(_Right),1/_Size)*.5;
            float contact=0;
            if(_Size<36) {
                contact=recess(uv,unit*float2(.086,0),d,.16)+recess(uv,unit*float2(0,.084),d,.16)
                     +recess(uv,unit*float2(.16,.16),d,.32)+recess(uv,unit*float2(.16,-.16),d,.32)
                     +recess(uv,unit*float2(.46,0),d,.58)+recess(uv,unit*float2(0,.46),d,.58);
            }
            float4 fog=tex2D(_Haze,i.uv);
            float3 bloom=tex2D(_Light,i.uv).rgb*.58+tex2D(_Wide,i.uv).rgb*.56;
            float3 c=scene*(1-.084*contact*(1-smoothstep(15,35,_Size)));
            // Uneven pools of warm light through the broken roof.
            float g=noise2(float2(.16*p.x+.09*p.z+.08*p.y,.036*p.z));
            float beam=smoothstep(.42,.78,g);
            c*=lerp(float3(.83,.94,1.045),float3(1.1,1.02,.9),beam);
            c=c*(1-fog.a)+fog.rgb+bloom;
            float2 v=i.uv*2-1;
            c*=1-dot(v,v)*.123*(1-.76*_Day);
            c=max(0,(c-.26)*1.105+.245);
            c=lerp(c,c/(1+max(0,c-.78)*.94),smoothstep(.8,1.2,c));
            c+=float3(.011,.024,.036)*(1-saturate(c*2));
            return half4(c,1);
        }
        ENDCG
        Pass {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment haze
            ENDCG
        }
        Pass {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment isolate
            ENDCG
        }
        Pass {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment soften
            ENDCG
        }
        Pass {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment grade
            ENDCG
        }
    }
}
