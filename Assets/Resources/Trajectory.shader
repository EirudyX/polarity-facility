Shader "Flux/Trajectory" {
    Properties { _BaseColor ("Path", Color) = (1,1,0,1) }
    SubShader {
        Tags { "RenderType"="Opaque" }
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _BaseColor;
            float4 vert(float4 p:POSITION):SV_POSITION { return UnityObjectToClipPos(p); }
            fixed4 frag():SV_Target { return _BaseColor; }
            ENDCG
        }
    }
}
