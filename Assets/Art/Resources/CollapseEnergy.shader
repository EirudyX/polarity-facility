Shader "Polarity/Collapse Energy"
{
    Properties { _Color("Color",Color)=(1,1,1,1) _Kind("Mode",Float)=0 }
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" }
        Blend One One
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Color;
            float _Kind;
            half4 frag(v2f_img i):SV_Target
            {
                float2 p=i.uv*2-1;
                float d=length(p);
                float glow=pow(saturate(1-d),2.7);
                float core=0;
                if(_Kind==1) {
                    float r=abs(d-.54);
                    core=1-smoothstep(.012,.056,r);
                    glow+=.38*exp(-13*r);
                }
                if(_Kind==2) {
                    float y=abs(p.y);
                    glow=exp(-6*y)*pow(i.uv.x,2)*smoothstep(0,.12,1-i.uv.x);
                    core=glow*exp(-18*y);
                }
                if(_Kind==3) {
                    float h=abs(p.y);
                    core=(1-smoothstep(.022,.12,h))*saturate((1-abs(p.x))*4);
                    glow=exp(-4*h)*saturate(1-p.x*p.x);
                }
                return half4((_Color.rgb*(glow+core*.8)+core*.43)*_Color.a,0);
            }
            ENDCG
        }
    }
}
