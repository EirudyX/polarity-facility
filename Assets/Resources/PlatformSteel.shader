Shader "Polarity/PlatformSteel" {
 Properties { _Color ("Color",Color)=(1,1,1,1) _Glow ("Signal",Float)=0 }
 SubShader { Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct Out {float4 pos:SV_POSITION;float3 n:TEXCOORD0;float3 p:TEXCOORD1;float3 local:TEXCOORD2;};
 float4 _Color;
 float _Glow;
 Out vert(appdata_base v){
 Out o;o.pos=UnityObjectToClipPos(v.vertex);o.p=mul(unity_ObjectToWorld,v.vertex).xyz;o.n=UnityObjectToWorldNormal(v.normal);o.local=v.vertex.xyz;return o;
 }
 float4 frag(Out i):SV_Target{
 float3 n=normalize(i.n),eye=normalize(_WorldSpaceCameraPos-i.p);
 float rim=pow(1-saturate(dot(n,eye)),3);
 float3 col=_Color.rgb;
 if(i.p.y < -4.8 && n.y>.99){
 float2 p=i.p.xz;
 float wave=sin(p.y*4+sin(p.x*.68+_Time.y)+_Time.y*.8)*.6+sin(p.y*10+p.x*.45-_Time.y)*.22;
 float rad=length(p)+wave;
 float caustic=exp(-abs(rad-80)*.45)+.7*exp(-abs(rad-61)*.35)+.5*exp(-abs(rad-43)*.3);
 float pulse=pow(saturate(.53+.62*wave),3);
 float windows=pow(saturate(cos(p.x*.3+wave*.5)*cos(p.y*.25)),8);
 return float4(float3(.013,.044,.085)+float3(.045,.24,.33)*(caustic*(.2+pulse)+.15*pulse)+float3(.32,.17,.05)*windows*pulse,1);
 }
 float2 grid=abs(frac(i.p.xz*.5+.5)-.5)/max(fwidth(i.p.xz*.5),.001);
 float seam=1-smoothstep(.3,1,min(grid.x,grid.y));
 float light=.48+.56*saturate(dot(n,normalize(float3(-.45,.8,.35))));
 float3 steel=col*(light-.24*seam*saturate(n.y))+.09*rim*float3(.3,.74,1);
 float nearBall=pow(saturate(dot(n,normalize(float3(-.32,.9,-.22)))),18);
 float3 lit=lerp(steel,col*(.85+.28*light)+.35*rim+nearBall*.32,_Glow);
 return float4(lerp(lit,float3(.018,.053,.105),saturate((-i.p.y-1)*.045)),1);
 }
 ENDCG
 } }
}
