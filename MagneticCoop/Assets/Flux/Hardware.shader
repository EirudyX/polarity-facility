Shader "Flux/Hardware" {
Properties {
    _BaseColor("Face",Color)=(.38,.43,.49,1)
    _Grain("Wear",2D)="gray"{}
    _Part("Part: louvre, finger, lamp",Float)=0
}
SubShader{
    Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
    Pass{
    Tags {"LightMode"="UniversalForwardOnly"}
    HLSLPROGRAM
    #pragma target 3.5
    #pragma vertex hardwareVert
    #pragma fragment frag
    #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
    #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
    #pragma multi_compile_fog
    #include "Chamber.hlsl"
    CBUFFER_START(UnityPerMaterial)
    float4 _BaseColor;
    float _Part;
    CBUFFER_END
    V hardwareVert(float4 p:POSITION,float2 uv:TEXCOORD0,float3 n:NORMAL){
        V o=vert(p,n);
        o.obj.xy=uv-.5;
        return o;
    }
    half4 frag(V i):SV_Target{
        float2 uv=i.obj.xy;
        float2 a=abs(uv);
        float4 grain=Grain(uv+float2(.5,.5));
        float aa=clamp(max(fwidth(uv.x),fwidth(uv.y)),.0006,.08);
        float3 face=_BaseColor.rgb;
        float3 n=normalize(i.n);
        float3 v=GetWorldSpaceNormalizeViewDir(i.w);
        float3 led=0;
        float2 r=a-float2(.458,.395);
        float screw=maskAA(length(float2(r.x*3.3,r.y))-.038,aa*2);
        float seal=maskAA(abs(max(a.x-.476,a.y*.38-.17))-.003,aa);
        if(_Part<.5){
            float opening=softBox(a,float2(.426,.342),aa);
            float fin=frac(uv.y*13);
            float slot=maskAA(fin-.56,aa*11);
            float post=maskAA(abs(frac(uv.x*6+.5)-.5)-.047,aa*6);
            float edge=maskAA(abs(fin-.54)-.044,aa*13);
            float3 dark=float3(.008,.013,.022)+float3(.065,.083,.11)*slot*fin+.079*edge;
            dark+=post*float3(.034,.04,.045);
            face=lerp(face,dark,opening);
            float dots=maskAA(abs(frac(uv.x*23)-.5)-.263,aa*19);
            led=float3(.95,.21,.022)*dots*softBox(uv-float2(.342,.4),float2(.077,.019),aa);
            led+=float3(.12,.41,.65)*exp2(-abs(uv.y+.31)*13)*opening*slot;
        }
        else if(_Part<1.5){
            float grip=softBox(a,float2(.31,.337),aa);
            float teeth=maskAA(abs(frac(uv.y*23)-.5)-.28,aa*23);
            float2 b=abs(a-float2(.398,.39));
            screw=maskAA(length(float2(b.x*.7,b.y))-.021,aa);
            face*=1-.17*grip*teeth;
            float guide=maskAA(abs(a.x-.374)-.009,aa)*maskAA(a.y-.32,aa);
            float amber=maskAA(abs(frac(uv.x*8+uv.y*3)-.5)-.29,aa*8)*softBox(uv+float2(0,.401),float2(.235,.025),aa);
            float caution=maskAA(abs(a.x*.57+uv.y-.078)-.036,aa)*maskAA(a.x-.257,aa);
            face=lerp(face,float3(.05,.077,.09),saturate(guide+caution));
            led+=amber*float3(1.35,.4,.017);
        }
        else{
            float aperture=softBox(uv,float2(.446,.36),aa);
            float diffuse=.38+.62*smoothstep(-.4,.4,uv.y);
            float picket=.5+.5*cos(uv.x*576);
            float slit=maskAA(uv.y-.264,aa);
            face=lerp(face,float3(.01,.024,.044)+float3(.085,.17,.29)*diffuse,aperture);
            led+=float3(.08,.19,.30)*aperture*exp2(-abs(uv.y-.29)*7.3)*(.86+.14*picket);
            led+=float3(.36,.65,.88)*aperture*(1-slit);
        }
        face*=max(.08,1-.91*screw-.76*seal+.3*(grain.r-.5));
        face+=.022*grain.b;
        Light l=GetMainLight(TransformWorldToShadowCoord(i.w));
        float ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.p)).indirectAmbientOcclusion;
        float3 lighting=float3(.29,.39,.51)+.74*saturate(dot(n,l.direction))*l.color*l.shadowAttenuation;
        float3 coat=fixture(reflect(-v,n),i.w,.075)*.058;
        return half4(MixFog((face*lighting+coat)*ao+led,i.fog),1);
    }
    ENDHLSL
    }
    UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    UsePass "Universal Render Pipeline/Lit/DepthOnly"
    UsePass "Universal Render Pipeline/Lit/DepthNormals"
}
}
