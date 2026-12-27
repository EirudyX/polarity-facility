Shader "Polarity/Assembly Finish"
{
    Properties { _Accent ("Powered trim", Color) = (1,1,1,1) _Gain ("Exposure",Float)=1 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Accent;
            float _Gain;
            struct Input { float4 vertex:POSITION; float3 normal:NORMAL; fixed4 color:COLOR; };
            struct Interp { float4 pos:SV_POSITION; float3 normal:TEXCOORD0; fixed4 color:COLOR; float3 worldPos:TEXCOORD1; };
            Interp vert(Input v){
                Interp o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.worldPos=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.color=v.color;
                return o;
            }
            half4 frag(Interp i):SV_Target {
                float3 n=normalize(i.normal);
                float3 v=normalize(_WorldSpaceCameraPos-i.worldPos);
                float3 l=normalize(float3(-.35,.81,-.54));
                float key=saturate(dot(n,l));
                float rim=pow(1-saturate(dot(n,v)),3);
                float shine=pow(saturate(dot(n,normalize(l+v))),30);
                float3 base=i.color.rgb*(float3(.26,.34,.46)+key*.79);
                base+=shine*float3(.64,.75,.86)+rim*float3(.08,.14,.22);
                return half4(lerp(base*_Gain,_Accent.rgb*1.32,i.color.a),1);
            }
            ENDCG
        }
    }
}

