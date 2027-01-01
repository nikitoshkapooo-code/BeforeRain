#ifndef RAIN_LIGHT
#define RAIN_LIGHT
float4 _Solar;
float3 sunRay(){return normalize(_Solar.xyz+float3(0,.0001,0));}
// Existing painted palettes and thresholds use perceptual values.
float4 rainPalette(float4 c){
 #ifndef UNITY_COLORSPACE_GAMMA
 c.rgb=LinearToGammaSpace(max(c.rgb,0));
 #endif
 return c;
}
float4 rainOutput(float4 c){
 #ifndef UNITY_COLORSPACE_GAMMA
 c.rgb=max(c.rgb,0);
 c.rgb=lerp(GammaToLinearSpace(saturate(c.rgb)),c.rgb*c.rgb,step(1,c.rgb));
 #endif
 return c;
}
float cloudCover(float2 w){
 float2 p=w*.024+_Time.y*float2(.072,.029);
 return smoothstep(-.59,1.34,sin(p.x+sin(p.y))+.69*sin(2.1*p.y-.71*p.x)+.33*cos(3*p.x+p.y));
}
#endif
