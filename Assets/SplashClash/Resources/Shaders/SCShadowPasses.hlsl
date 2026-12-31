#ifndef SC_SHADOW_PASSES
#define SC_SHADOW_PASSES
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
float3 _LightDirection;
struct SAttr { float4 pos : POSITION; float3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct SVar { float4 pos : SV_POSITION; float3 n : TEXCOORD0; };
SVar ShadowVert(SAttr v)
{
    UNITY_SETUP_INSTANCE_ID(v);
    SVar o; float3 ws = TransformObjectToWorld(v.pos.xyz); o.n = TransformObjectToWorldNormal(v.normal);
    float4 cs = TransformWorldToHClip(ApplyShadowBias(ws, o.n, _LightDirection));
    #if UNITY_REVERSED_Z
    cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
    #else
    cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
    #endif
    o.pos = cs; return o;
}
half4 ShadowFrag(SVar i) : SV_Target { return 0; }
SVar DepthVert(SAttr v) { UNITY_SETUP_INSTANCE_ID(v); SVar o; o.pos = TransformObjectToHClip(v.pos.xyz); o.n = TransformObjectToWorldNormal(v.normal); return o; }
half4 DepthFrag(SVar i) : SV_Target { return i.pos.z; }
half4 DepthNormalsFrag(SVar i) : SV_Target { return half4(normalize(i.n), 0); }
#endif
