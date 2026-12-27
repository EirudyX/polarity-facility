Shader "Polarity/Collapse Shaft Light"
{
    Properties { _Color ("Light", Color) = (.45,.8,1,.17) }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;

            fixed4 frag(v2f_img i) : SV_Target
            {
                float down = 1 - i.uv.y;
                float radius = lerp(.10, .56, down);
                float across = abs(i.uv.x - .5);
                float band = 1 - smoothstep(radius * .39, radius, across);
                float ends = smoothstep(0, .12, down) * (1 - smoothstep(.4, 1, down));
                float drift = .88 + .12 * sin(i.uv.x * 27 + down * 9 - _Time.y * .8);
                return fixed4(_Color.rgb, _Color.a * band * ends * drift);
            }
            ENDCG
        }
    }
}
