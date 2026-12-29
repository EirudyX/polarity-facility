Shader "Flux/Socket" {
Properties{
    _BaseColor("Accent",Color)=(1,.1,.3,1)
    _Grain("Wear",2D)="gray"{}
    _Progress("Feedback",Range(0,1))=0
    _Clamp("Clamp",Float)=0
}
SubShader{
    Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
    Pass{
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
    float _Progress,_Clamp;
    CBUFFER_END
    half4 frag(V i):SV_Target{
        float2 uv=i.obj.xz*2;
        float2 a=abs(uv);
        float r=length(uv);
        float aa=max(.0015,fwidth(r));
        float t=atan2(uv.y,uv.x+1e-5)*.15915494;
        float arc=abs(frac(t*32)-.5);
        float4 g=Grain(uv*.67);
        float edge=max(a.x,a.y);
        float disk=maskAA(r-.748,aa);
        float rim=maskAA(abs(r-.825)-.042,aa);
        float strip=maskAA(abs(edge-.947)-.007,aa);
        float screw=maskAA(length(a-.835)-.038,aa);
        float crossBar=maskAA(min(a.x,a.y)-.048,aa)*maskAA(max(a.x,a.y)-.256,aa);
        float circle=maskAA(abs(r-.356)-.02,aa);
        float light=maskAA(arc-.375,fwidth(arc)+.015)*rim;
        float4 color=lerp(_BaseColor,float4(.016,.85,.51,1),_Progress);
        float3 body=lerp(float3(.033,.045,.065),color.rgb*.46,disk);
        body=lerp(body,float3(.003,.009,.017),screw+.62*maskAA(abs(r-.68)-.013,aa));
        float icon=lerp(circle+crossBar,maskAA(abs(max(a.x,a.y)-.295)-.036,aa),_Clamp);
        float3 led=light*color.rgb*(.74+.25*sin(t*12.566-_Time.y*2)+_Progress*.36)+color.rgb*.73*strip;
        led+=icon*float3(.6,.69,.76);
        body*=.86+g.r*.21+.13*g.b;
        Light l=GetMainLight(TransformWorldToShadowCoord(i.w));
        float3 n=normalize(i.n);
        float3 view=GetWorldSpaceNormalizeViewDir(i.w);
        body*=.44+.54*l.color*saturate(dot(n,l.direction))*l.shadowAttenuation;
        body+=fixture(reflect(-view,n),i.w,.09)*.055;
        return half4(MixFog(body+led,i.fog),1);
    }
    ENDHLSL
    }
    UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    UsePass "Universal Render Pipeline/Lit/DepthOnly"
    UsePass "Universal Render Pipeline/Lit/DepthNormals"
}
}
