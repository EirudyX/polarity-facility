Shader "Polarity/Collapse Distant Shaft"
{
    Properties
    {
        _MainTex ("Shaft matte", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent-30" "RenderType" = "Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 _Color;

            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 edge = min(i.uv, 1 - i.uv);
                float fade = smoothstep(0, .09, edge.x) * smoothstep(0, .1, edge.y);
                return fixed4(tex2Dbias(_MainTex, float4(i.uv, 0, .65)).rgb * _Color.rgb, fade * _Color.a);
            }
            ENDCG
        }
    }
}
