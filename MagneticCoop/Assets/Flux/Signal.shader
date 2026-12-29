Shader "Flux/Signal" {
Properties {
    _Tint("Flux colour",Color)=(.03,1,.66,.82)
    _Mode("Surface 0, link 1, discharge 2, motes 3",Float)=0
    _Axis("Flow",Vector)=(0,0,1,0)
    _Scale("Dimensions",Vector)=(20,10,20,0)
    _Sign("Travel",Float)=1
    _Phase("Phase",Float)=0
}
SubShader {
    Tags {"Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent"}
    Pass {
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        HLSLPROGRAM
        #pragma target 3.5
        #pragma vertex vert
        #pragma fragment frag
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        struct V {
            float4 p:SV_POSITION;
            float3 local:TEXCOORD0;
            float3 w:TEXCOORD1;
            float2 uv:TEXCOORD2;
            float4 col:COLOR;
            float3 n:TEXCOORD3;
        };
        CBUFFER_START(UnityPerMaterial)
        float4 _Tint,_Axis,_Scale;
        float _Mode,_Sign,_Phase;
        CBUFFER_END
        float4 _FluxBody0,_FluxBody1,_FluxBody2;

        V vert(float4 p:POSITION,float2 uv:TEXCOORD0,float4 col:COLOR,float3 n:NORMAL){
            V o;
            o.local=p.xyz;
            o.w=TransformObjectToWorld(p.xyz);
            o.col=col;
            if(_Mode>3.5){
                float3 radial=float3(cos(col.x*6.283),sin(col.x*6.283),.38+col.y);
                float t=saturate(_Phase+(uv.y-1)*.095);
                float3 particlePos=radial*t*(.85+col.z*1.2);
                particlePos.z=max(.01,particlePos.z-1.6*t*t);
                float3 head=TransformObjectToWorld(particlePos);
                float3 across=cross(GetWorldSpaceNormalizeViewDir(head),TransformObjectToWorldDir(radial));
                o.w=head+across*(uv.x-.5)*.034*(1-.61*_Phase);
                o.col.a=1-smoothstep(.24+col.y*.24,.78+col.z*.21,_Phase);
            }
            else if(_Mode>2.5){
                // One deterministic particlePos cloud per volume. Wrap at the downstream face.
                float3 dir=TransformWorldToObjectDir(_Axis.xyz);
                float speed=.85+col.x*1.07;
                float3 shift=dir*_Time.y*_Sign*speed/max(.01,_Scale.xyz);
                float3 pos=frac(p.xyz+.5+shift)-.5;
                o.w=TransformObjectToWorld(pos);
                float3 eye=GetWorldSpaceNormalizeViewDir(o.w);
                float3 right=cross(eye,_Axis.xyz);
                float3 up=normalize(_Axis.xyz+.001);
                float2 size=float2(.024,.064+col.z*.23);
                float3 offset=(uv.x-.5)*size.x*right+(uv.y-.5)*size.y*up;
                o.w+=offset;
                float3 margins=(.5-abs(pos))*_Scale.xyz;
                o.col.a=saturate(min(margins.x,min(margins.y,margins.z))*2)*(.66+.34*sin(col.y*31+_Time.y*1.9));
            }
            o.p=TransformWorldToHClip(o.w);
            o.uv=uv;o.n=TransformObjectToWorldNormal(n);
            return o;
        }

        float nearOrb(float3 p,float4 ball){
            float d=distance(p,ball.xyz);
            float wave=pow(saturate(.5+.5*cos(d*17-_Time.y*6)),5);
            return ball.w*exp2(-d*d*.55)*(.34+wave);
        }
        // Compress bright transients without washing the polarity colour to white.
        half3 limitSignal(float3 value) {
            float peak=max(value.x,max(value.y,value.z));
            return value/(1+.78*max(0,peak-.82));
        }
        half4 frag(V i):SV_Target{
            if(_Mode>3.5){
                float core=saturate(1-abs(i.uv.x-.5)*2);
                return half4(limitSignal(_Tint.rgb*1.45+core*i.uv.y*.35),_Tint.a*i.col.a*core*i.uv.y);
            }
            if(_Mode>2.5){
                float2 q=abs(i.uv*2-1);
                return half4(limitSignal(_Tint.rgb*1.62),_Tint.a*i.col.a*(1-q.x*q.x)*(1-q.y*q.y)*abs(_Sign));
            }
            if(_Mode>1.5){
                float2 q=i.uv*2-1;
                float r=length(q),a=atan2(q.y,q.x+1e-5);
                float aa=max(.003,fwidth(r));
                float edge=abs(r-.79);
                float wave=1-smoothstep(.006,.012+aa,edge);
                float ring=exp2(-edge*30);
                float segments=smoothstep(.24,.41,frac(a*2.546+_Phase*.17));
                float dashes=(1-smoothstep(.009,.019+aa,abs(r-.675)))*segments;
                float spokes=pow(saturate(.5+.5*cos(a*64)),9)*saturate(1-abs(r-.84)*13);
                float rays=pow(saturate(.5+.5*cos(a*11)),15)*saturate(1-abs(r-.7)*4);
                return half4(limitSignal(_Tint.rgb*(1+1.2*wave+dashes)),_Tint.a*saturate(wave+.31*ring+dashes*.6+spokes+.28*rays));
            }
            if(_Mode>.5){
                float t=abs(i.uv.x-.5)*2;
                float y=abs(i.uv.y*2-1);
                float speed=_Sign*_Time.y;
                float w=frac(t*2.8-speed*1.35+_Phase);
                float pulse=pow(saturate(.5+.5*cos(6.283*w)),12);
                float core=exp2(-y*y*67);
                float tail=exp2(-y*y*6);
                float bead=exp2(-y*y*17)*pulse;
                float3 hue=i.col.rgb;
                float3 light=hue*(.74+1.14*core+1.7*pulse)+bead*.89;
                return half4(limitSignal(light),i.col.a*saturate(.53*core+.27*tail+.13*(1-y)+bead*.88));
            }
            // Use world metres so that wire widths are constant across differently sized fields.
            float3 q=max(0,.5-abs(i.local))*_Scale.xyz;
            float edge=max(min(q.x,q.y),max(min(q.y,q.z),min(q.x,q.z)));
            float corner=max(q.x,max(q.y,q.z));
            float aa=clamp(fwidth(edge),.003,.24);
            float frame=1-smoothstep(.016,.021+aa,edge);
            float halo=exp2(-edge*10);
            float tab=(1-smoothstep(.11,.145+aa,edge))*(1-smoothstep(.71,.77+aa,corner));
            float3 normal=normalize(i.n);
            float3 across=cross(normal,_Axis.xyz);
            float aligned=saturate(length(across));
            float z=dot(i.w,_Axis.xyz);
            float x=dot(i.w,across);
            float travel=_Time.y*_Sign;
            float front=frac(z/4.6-travel*.425);
            float scan=pow(1-abs(front*2-1),11)*aligned;
            float2 cell=abs(frac(float2(x,z)*.82+.5)-.5);
            float wire=1-smoothstep(.003,.004+aa*.53,min(cell.x,cell.y));
            float marks=1-smoothstep(.014,.016+aa,length(cell));
            float side=abs(frac(x/4.8+.5)-.5)*4.8;
            float shape=abs(frac((z-travel*1.955+side*_Sign*.92)/4.6)-.5)*4.6;
            float chevrons=(1-smoothstep(.051,.057+aa,shape))*(1-smoothstep(.245,.30,side))*aligned*abs(_Sign);
            float proximity=nearOrb(i.w,_FluxBody0)+nearOrb(i.w,_FluxBody1)+nearOrb(i.w,_FluxBody2);
            float3 hue=_Tint.rgb;
            float alpha=.027+halo*.145+frame*.68+tab*.4+proximity*.24;
            alpha+=aligned*(.036*wire+.125*marks)+.073*scan+.57*chevrons;
            alpha*=smoothstep(.48,2.6,distance(i.w,GetCameraPositionWS()));
            float3 outputRGB=hue*(.79+frame*1.78+tab+chevrons+.63*proximity+.58*scan);
            return half4(limitSignal(outputRGB),min(.72,_Tint.a*alpha));
        }
        ENDHLSL
    }
}
}
