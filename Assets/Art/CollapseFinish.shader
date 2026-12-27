Shader "Polarity/Collapse Camera Finish"
{
    Properties { _MainTex ("Camera", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        sampler2D _Glow;
        float4 _MainTex_TexelSize;
        float _InspectLuminance;

        fixed4 highlights(v2f_img i) : SV_Target
        {
            float3 rgb = tex2D(_MainTex, i.uv).rgb;
            float peak = max(rgb.r, max(rgb.g, rgb.b));
            float chroma = peak - min(rgb.r, min(rgb.g, rgb.b));
            return float4(rgb * smoothstep(.48, 1.04, peak) * (.14 + .86 * smoothstep(.08, .48, chroma)), 1);
        }

        fixed4 composite(v2f_img i) : SV_Target
        {
            float2 d = _MainTex_TexelSize.xy * 3.6;
            float3 glow = tex2D(_Glow, i.uv).rgb * .26;
            glow += (tex2D(_Glow, i.uv + float2(d.x, 0)).rgb +
                     tex2D(_Glow, i.uv - float2(d.x, 0)).rgb +
                     tex2D(_Glow, i.uv + float2(0, d.y)).rgb +
                     tex2D(_Glow, i.uv - float2(0, d.y)).rgb) * .12;
            glow += (tex2D(_Glow, i.uv + d).rgb + tex2D(_Glow, i.uv - d).rgb +
                     tex2D(_Glow, i.uv + float2(d.x, -d.y)).rgb +
                     tex2D(_Glow, i.uv + float2(-d.x, d.y)).rgb) * .065;
            float2 uv = i.uv * 2 - 1;
            float edge = 1 - smoothstep(.22, 1.9, dot(uv, uv)) * .14;
            float3 base = tex2D(_MainTex, i.uv).rgb;
            float neutral = 1 - saturate((max(base.r,max(base.g,base.b)) - min(base.r,min(base.g,base.b))) * 3);
            float3 steel = base * lerp(1.0, float3(.84,.94,1.08), neutral);
            float3 rgb = steel + glow * (.56 * (1 - _InspectLuminance));
            float peak = max(rgb.r, max(rgb.g, rgb.b));
            float softened = .76 + .24 * (1 - exp(-max(peak - .76, 0) / .24));
            rgb *= min(1, softened / max(peak, .001)) * edge;
            rgb = lerp(rgb, dot(rgb, float3(.2126, .7152, .0722)).xxx, _InspectLuminance);
            return float4(rgb, 1);
        }
        ENDCG
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment highlights
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment composite
            ENDCG
        }
    }
}
