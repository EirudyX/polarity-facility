Shader "Flux/Porcelain" {
Properties {
    _BaseColor("Finish",Color)=(.8,.84,.85,1)
    _Grain("Surface",2D)="gray"{}
    _Size("Pitch",Float)=3
    _Type("Floor 1, wall 2, ramp 3",Float)=0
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
    CBUFFER_START(UnityPerMaterial)
    float4 _BaseColor;
    float _Size, _Type;
    CBUFFER_END

    half4 frag(V i):SV_Target{
        float3 n=SafeNormalize(i.n), view=GetWorldSpaceNormalizeViewDir(i.w);
        bool top=abs(n.y)>.67;
        float3 axis=top || abs(n.x)<.7 ? float3(1,0,0) : float3(0,0,1);
        float3 side=top ? float3(0,0,1) : float3(0,1,0);
        float2 xy=float2(dot(axis,i.w),dot(side,i.w));
        float2 uv=xy/_Size+float2(.122,-.048);
        float2 a=frac(uv)-.5;
        float2 q=abs(a);
        float d=.5-max(q.x,q.y);
        float aa=max(.0006,max(fwidth(uv.x),fwidth(uv.y)));
        float tile=frac(dot(floor(uv),float2(.763,.415)));
        float4 wear=Grain(uv*.329);
        float4 grain=Grain(uv+tile*.03);
        float4 detail=Grain(xy*1.4);
        float scuff=grain.b+wear.b*.5;
        float seam=maskAA(d-.0035,aa);
        float bolt=maskAA(length(q-.469)-.0046,aa);
        float collar=maskAA(abs(length(q-.469)-.0062)-.0009,aa);
        float gasket=maskAA(abs(d-.013)-.00065,aa);
        float bevel=maskAA(d-.009,aa)-seam;
        float3 bend= q.x>q.y?axis*sign(a.x):side*sign(a.y);
        float3 baseN=n;
        n=normalize(n+bend*bevel*.48+(axis*(grain.g-.5)+side*(detail.g-.5))*.041);
        float finish=saturate(1-abs(_Type-1));
        float wall=saturate(1-abs(_Type-2));
        float3 c=_BaseColor.rgb*(.905+.115*tile+(.25*wear.r+.13*grain.r-.19)+.044*(detail.g-.5));
        float2 dotGrid=frac(uv*60)-.5;
        float pores=(1-smoothstep(.08,.18,length(dotGrid)))*saturate(1-aa*85);
        c*=1-pores*(.145+.19*wall);
        c*=1-.095*exp2(-d*37)*(.6+grain.r);
        float vent=softBox(a-float2(-.317,.447),float2(.089,.009),aa);
        float teeth=maskAA(abs(frac(uv.x*85)-.5)-.24,aa*85);
        c*=1-vent*(.1+.45*teeth)*step(.66,tile);
        c*=1-.46*gasket-.82*bolt+.28*collar;
        c=lerp(c,float3(.007,.011,.018),seam*.965);
        c+=scuff*(.007+.024*finish);
        float distanceToWall=min(abs(i.w.x-23.56),abs(i.w.x-81.8));
        float lane=min(abs(i.w.x-41.52),abs(i.w.x-71.24));
        if(finish>.5 && n.y>.8){
            float footprint=aa*_Size;
            float guide=maskAA(abs(lane-3.56)-.048,footprint);
            float tick=maskAA(abs(lane-3.76)-.113,footprint)*maskAA(abs(frac(i.w.z*.5)-.5)-.03,footprint*.5);
            float limit=maskAA(abs(distanceToWall-2.95)-.045,footprint);
            float hatch=maskAA(abs(distanceToWall-2.58)-.23,footprint)*maskAA(frac((i.w.z+i.w.x)*1.4)-.45,footprint);
            c=lerp(c,float3(.41,.5,.55),saturate(guide+tick)*(.6-.34*grain.r));
            c=lerp(c,float3(.96,.37,.032),saturate(limit+hatch)*(.76-.55*wear.r));
        }
        Light l=GetMainLight(TransformWorldToShadowCoord(i.w));
        float occ=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.p)).indirectAmbientOcclusion;
        float diffuse=saturate(dot(n,l.direction));
        float3 amb=lerp(float3(.108,.126,.15),float3(.34,.45,.57),saturate(.49+.46*n.y));
        float3 direct=l.color*diffuse*l.shadowAttenuation;
        float h=max(0,i.w.y-.1);
        float hWash=saturate(1-h/24);
        float slotDist=abs(frac((i.w.z+4)/12+.5)-.5);
        float pylon=exp2(-slotDist*slotDist*29);
        float wallLight=pylon*exp2(-abs(h-13)*.32);
        float foot=exp2(-h*1.75);
        float3 radiance=float3(.47,.79,1);
        amb+=wall*radiance*(wallLight*1.22+.16*foot);
        amb+=finish*radiance*(.48+.46*pylon)*exp2(-distanceToWall*.28);
        float ao=1-wall*(.29*foot+.20*saturate(1-h/2));
        float3 spill=bodyLight(i.w,baseN,view,_FluxBody0,_FluxRGB0,ao);
        spill+=bodyLight(i.w,baseN,view,_FluxBody1,_FluxRGB1,ao);
        spill+=bodyLight(i.w,baseN,view,_FluxBody2,_FluxRGB2,ao);
        float3 reflected=reflect(-view,n);
        float f=pow(1-saturate(dot(n,view)),4);
        float rough=wear.r*.6+grain.r*.22+scuff*.3+tile*.125;
        float3 coat=fixture(reflected,i.w,.105+rough*.16)*(.023+.145*f)*(.46+.54*finish)*(1.38-rough);
        float3 spec=pow(saturate(dot(SafeNormalize(view+l.direction),n)),68+120*(1-saturate(rough)))*l.color*.105*l.shadowAttenuation;
        float3 result=c*(amb+.67*direct)+(.95-.76*seam)*(coat+spec);
        result=(result+spill)*ao*occ;
        return half4(MixFog(result,i.fog),1);
    }
    ENDHLSL
    }
    UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    UsePass "Universal Render Pipeline/Lit/DepthOnly"
    UsePass "Universal Render Pipeline/Lit/DepthNormals"
}
}
