Shader "Polarity/Collapse Smoke"
{
    Properties { _Color ("Smoke", Color) = (.5,.6,.75,.25) }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;

            struct appdata { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata a)
            {
                v2f o;
                o.clip = UnityObjectToClipPos(a.position);
                o.uv = a.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = 2 * i.uv - 1;
                float folds = .11 * sin(uv.x * 13 + uv.y * 6) * cos(uv.y * 12 - uv.x * 4);
                float volume = saturate(1 - dot(uv, uv) + folds);
                return fixed4(_Color.rgb, _Color.a * volume * volume);
            }
            ENDCG
        }
    }
}
