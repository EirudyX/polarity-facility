Shader "Polarity/Lift/Undercroft"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "SkyGrain.cginc"
            struct v2f { float4 pos:SV_POSITION; float4 color:COLOR; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; };
            float4 _Relay;
            float _Cycle;
            v2f vert(appdata_full v)
            {
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);o.color=v.color;
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);return o;
            }
            half4 frag(v2f i):SV_Target
            {
                float3 n=normalize(i.normal);
                float3 c=i.color.rgb;
                float3 p=i.world;
                float2 rel=p.xz-float2(0,134);
                float r=length(rel);
                float2 grain=p.xz+float2(.24,.85)*p.y;
                float wear=noise2(grain*.46)*.55+noise2(grain*3.41)*.45;
                float key=saturate(dot(n,normalize(float3(-.52,.73,-.39))));
                float rim=saturate(dot(n,normalize(float3(.68,.26,.75))));
                float3 lit=c*(.38+.7*wear)*(float3(.33,.47,.58)+key*float3(.88,.71,.5)+rim*.19);
                lit+=float3(.11,.12,.12)*pow(saturate(dot(n,normalize(float3(-.12,.91,-.36)))),16);
                float power=r>94?_Relay.x:r>63?_Relay.y:_Relay.z;
                if(i.color.a>.85) {
                    lit=c*(1.18+.4*power);
                } else if(i.color.a>.32) {
                    float arc=atan2(rel.x,rel.y)/6.2831853;
                    float runner=pow(saturate(cos((arc*8-_Cycle*.39)*6.2831853)),8);
                    lit=c*(.34+.22*runner+power*(.98+.87*runner));
                }
                float distance=smoothstep(119,201,r);
                lit=lerp(lit,float3(.022,.062,.102),distance*.67);
                return half4(lit,1);
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
