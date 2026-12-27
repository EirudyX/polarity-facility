Shader "Polarity/Collapse Workshop Finish"
{
    Properties
    {
        _Color ("Base color", Color) = (.32,.39,.46,1)
        _Metallic ("Metallic", Range(0,1)) = .15
        _Glossiness ("Smoothness", Range(0,1)) = .36
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0

        fixed4 _Color;
        half _Metallic, _Glossiness;
        struct Input { float3 worldPos; };

        void surf(Input i, inout SurfaceOutputStandard o)
        {
            half brushed = sin(i.worldPos.y * 28 + i.worldPos.z * 13) * .018;
            o.Albedo = _Color.rgb * (1 + brushed * _Metallic);
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Standard"
}
