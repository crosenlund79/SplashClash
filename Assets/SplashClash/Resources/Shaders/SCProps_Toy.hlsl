#ifndef SC_PROPS_TOY
#define SC_PROPS_TOY
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
CBUFFER_START(UnityPerMaterial)
half4 _Tint; half4 _WetColor; half4 _Flash; half _Wet; half _Emission; half _Level;
CBUFFER_END
#endif
