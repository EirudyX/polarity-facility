#include "UnityCG.cginc"
#include "Lighting.cginc"
#define TEXTURE2D(x) sampler2D x
#define SAMPLER(x)
#define SAMPLE_TEXTURE2D(x,y,z) tex2D(x,z)
#define TransformObjectToWorld(x) mul(unity_ObjectToWorld,float4(x,1)).xyz
#define TransformWorldToHClip(x) mul(UNITY_MATRIX_VP,float4(x,1))
#define TransformObjectToHClip(x) UnityObjectToClipPos(x)
#define TransformObjectToWorldNormal UnityObjectToWorldNormal
#define TransformObjectToWorldDir UnityObjectToWorldDir
#define TransformWorldToObjectDir UnityWorldToObjectDir
#define GetWorldSpaceNormalizeViewDir(x) normalize(_WorldSpaceCameraPos-(x))
#define SafeNormalize normalize
#define ComputeFogFactor(x) (x)
#define PI UNITY_PI
float3 MixFog(float3 rgb,float z){
    #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
    UNITY_CALC_FOG_FACTOR(z);
    return lerp(unity_FogColor.rgb,rgb,saturate(unityFogFactor));
    #else
    return rgb;
    #endif
}
struct FluxLight {float3 direction,color;float shadowAttenuation;};
FluxLight FluxSun(){
    FluxLight l;
    l.direction=_WorldSpaceLightPos0.xyz;
    l.color=_LightColor0.rgb;
    l.shadowAttenuation=1;
    return l;
}

#define GetCameraPositionWS() _WorldSpaceCameraPos
