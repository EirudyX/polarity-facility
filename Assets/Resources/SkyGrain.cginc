#ifndef RELAY_GRAIN
#define RELAY_GRAIN
float hash2(float2 p) {
    float3 h=frac(p.xyx*float3(.1031,.1030,.0973));
    h+=dot(h,h.yzx+33.33);
    return frac((h.x+h.y)*h.z);
}
float noise2(float2 p) {
    float2 c=floor(p), f=frac(p);
    f*=f*(3-2*f);
    return lerp(lerp(hash2(c),hash2(c+float2(1,0)),f.x),
                lerp(hash2(c+float2(0,1)),hash2(c+1),f.x),f.y);
}
#endif
