Shader "Polarity/Field Volume"
{
    Properties { _Color ("Field tint", Color) = (.13,.57,.85,.063) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Back ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            struct Vertex { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(Vertex v)
            {
                Varyings o;
                o.clip = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }
            fixed4 frag(Varyings i) : SV_Target
            {
                float border = min(min(i.uv.x, i.uv.y), min(1 - i.uv.x, 1 - i.uv.y));
                float edge = 1 - smoothstep(0, .09, border);
                return fixed4(_Color.rgb, _Color.a * (.60 + edge * .73));
            }
            ENDCG
        }
    }
}
