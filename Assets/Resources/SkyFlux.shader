Shader "Polarity/SkyFlux" {
 Properties {
    _Color ("Tint", Color)=(0.1,0.8,1,0.7)
    _Flow ("Current", Float)=1
 }
 SubShader {
    Tags { "Queue"="Transparent+5" "RenderType"="Transparent" }
    Blend SrcAlpha One
    Cull Off ZWrite Off
    Pass {
      CGPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #include "UnityCG.cginc"
      struct Out {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
      float4 _Color;
      float _Flow;
      Out vert(appdata_base v) {
        Out o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;return o;
      }
      float4 frag(Out i):SV_Target {
        float x=abs(i.uv.x*2-1);
        float y=_Flow<0 ? 1-i.uv.y : i.uv.y;
        float tip=frac(_Time.y*.65+0.2)*1.45-.22;
        float delta=abs((y-tip)+.11*x);
        float chevron=(1-smoothstep(.013,.045,delta))*(1-smoothstep(.51,.84,x))*abs(_Flow);
        float halo=pow(1-saturate(x),2)*.34;
        float core=(1-smoothstep(.035,.16,x))*.7;
        float fade=smoothstep(0,.09,y)*(1-smoothstep(.9,1,y));
        return float4(_Color.rgb+chevron*.34,_Color.a*fade*(halo+core+chevron));
      }
      ENDCG
    }
 }
}
