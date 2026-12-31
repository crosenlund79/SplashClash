#ifndef SC_PROPS_WATER
#define SC_PROPS_WATER
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
UNITY_INSTANCING_BUFFER_START(Props)
UNITY_DEFINE_INSTANCED_PROP(float4, _Color)
UNITY_INSTANCING_BUFFER_END(Props)
#endif
