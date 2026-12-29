Shader "Flux/Orbital" {
Properties {
    _BaseColor("Coat",Color)=(.8,.81,.79,1)
    [HDR]_EmissionColor("Light",Color)=(1,.14,.012,1)
    _Grain("Surface",2D)="gray"{}
    _ID("Print",2D)="black"{}
    _Serial("Unit",Float)=0
    _Layer("Shield 0, rotor 1, core 2, conductor 3",Float)=0
}
SubShader {
    Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
    Pass {
    Tags {"LightMode"="UniversalForwardOnly"}
    HLSLPROGRAM
    #pragma target 3.5
    #pragma vertex vert
    #pragma fragment frag
    #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
    #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
    #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
    #pragma multi_compile_fog
    #include "Chamber.hlsl"
    TEXTURE2D(_ID); SAMPLER(sampler_ID);
    CBUFFER_START(UnityPerMaterial)
    float4 _BaseColor,_EmissionColor;
    float _Serial,_Layer;
    CBUFFER_END
    half4 frag(V i):SV_Target{
        float3 v=GetWorldSpaceNormalizeViewDir(i.w);
        float3 n=normalize(i.n);
        float3 local=normalize(i.obj);
        float theta=atan2(local.z,local.y+1e-6);
        float x=abs(local.x);
        float circle=theta*.15915494;
        float sector=frac(circle*6)-.5;
        float2 uv=float2(x,sector);
        float4 grain=Grain(float2(x*1.2,circle*4));
        float4 noise=Grain(local.xy*3.2+local.zy*1.7);
        float3 albedo=_BaseColor.rgb;
        float3 emit=0;
        float metal=_Layer<.5?.14:.89;
        float aa=max(.001,fwidth(x));
        float a=max(aa,fwidth(sector));
        float groove=0;
        if(_Layer<.5){
            // Printed unit ID on two opposite petals, always aligned to the rotor.
            float2 stamp=float2((x-.568)*sign(local.x)*-sign(local.z)/.521,sector*sign(local.z)/.207)+.5;
            float2 labelUV=float2(stamp.x,1-(stamp.y*304+_Serial*320)/1024);
            float ink=SAMPLE_TEXTURE2D(_ID,sampler_ID,saturate(labelUV)).r;
            ink*=softBox(stamp-.5,.5,.014)*step(.6,abs(local.z));
            float2 fastener=float2((x-.33)*1.22,abs(sector)-.388);
            float r=length(fastener);
            float screw=maskAA(r-.024,a);
            float rim=maskAA(abs(r-.027)-.003,a);
            float cut=maskAA(abs(fastener.x+fastener.y*.36)-.003,a)*screw;
            float vents=softBox(float2(x-.736,sector),float2(.049,.14),a)*step(abs(local.z),.42);
            float fin=maskAA(abs(frac(sector*29)-.5)-.265,a*29);
            float rail=maskAA(abs(x-.263)-.004,aa);
            float tick=softBox(float2(x-.29,sector+.293),float2(.013,.08),a);
            float warning=softBox(float2(x-.29,sector-.27),float2(.015,.118),a);
            warning*=maskAA(abs(frac((sector+x*.52)*19)-.5)-.268,a*19);
            float spline=maskAA(abs(x-.824)-.003,aa);
            groove=max(spline,rail)+.55*rim;
            float inkAmount=saturate(ink+.76*groove+tick+.66*screw+.32*cut+vents*(.13+.62*fin));
            albedo=lerp(albedo,float3(.013,.023,.032),inkAmount);
            albedo=lerp(albedo,float3(.91,.21,.015),warning);
            float edge=min(.482-abs(sector),min(x-.224,.891-x));
            float lip=1-smoothstep(.001,.018,edge);
            albedo*=1-.29*lip+.12*(grain.r-.5);
            n=normalize(n-.042*lip*(TransformObjectToWorldDir(float3(0,-local.z,local.y))*sign(sector)));
            albedo+=grain.b*.05;
        }
        else if(_Layer<1.5){
            float tread=frac(circle*24)-.5;
            float center=maskAA(x-.168,aa);
            float rib=softBox(float2(x,tread),float2(.104,.302),a);
            float knurl=.5+.5*cos(x*580);
            albedo*=.58+knurl*.28+.45*rib;
            emit=_EmissionColor.rgb*center*softBox(float2(x-.112,tread),float2(.015,.209),a)*.5;
            emit+=_EmissionColor.rgb*(1-center)*maskAA(abs(x-.961)-.002,aa)*.4;
            groove=maskAA(abs(tread)-.024,a)*.36;
        }
        else if(_Layer<2.5){
            albedo*=.32+.1*grain.g;
        }
        else{
            float radius=length(local.yz);
            float ring=maskAA(abs(radius-.112)-.008,aa);
            float ticks=maskAA(abs(frac(circle*36)-.5)-.405,a*5);
            float shaft=maskAA(radius-.18,aa);
            float fade=saturate(1-radius*5.7);
            emit=_EmissionColor.rgb*lerp(.89*(.68+.32*ticks),.16+ring*.7+fade*fade*1.35,shaft);
            albedo=float3(.006,.014,.018);
        }
        float3 fine=TransformObjectToWorldDir(float3(.85,.26,-.45));
        n=normalize(n+fine*((noise.g-.5)*.024+.012*grain.b));
        float3 r=reflect(-v,n);
        Light l=GetMainLight(TransformWorldToShadowCoord(i.w));
        float ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.p)).indirectAmbientOcclusion;
        float diffuse=saturate(dot(l.direction,n));
        float3 amb=lerp(float3(.095,.109,.13),float3(.39,.50,.65),smoothstep(-.9,.84,n.y));
        float3 h=SafeNormalize(l.direction+v);
        float spec=pow(saturate(dot(n,h)),lerp(125,310,grain.r))*.44;
        float3 key=l.color*l.shadowAttenuation;
        float fres=pow(1-saturate(dot(n,v)),3);
        float3 env=fixture(r,i.w,.029+grain.r*.046);
        float3 strip=float3(.66,.89,1)*softBox(float2(r.y-.29,r.z),float2(.035,.81),.035);
        float rim=pow(saturate(dot(n,normalize(float3(-.7,.45,-.6)))),8);
        float3 glossy=(.06+metal*.32+.39*fres)*(env+.72*strip)+.21*fres*float3(.58,.82,1);
        float3 paint=albedo*(amb+.65*diffuse*key)+glossy+spec*key+rim*float3(.044,.064,.081);
        paint*=ao*(1-.44*saturate(groove));
        return half4(MixFog(paint+emit/(1+.45*max(0,emit-.84)),i.fog),1);
    }
    ENDHLSL
    }
    UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    UsePass "Universal Render Pipeline/Lit/DepthOnly"
    UsePass "Universal Render Pipeline/Lit/DepthNormals"
}
}
