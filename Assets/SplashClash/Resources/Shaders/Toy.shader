Shader "SplashClash/Toy"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _WetColor ("Wet Colour", Color) = (0.6,0.9,1,1)
        _Flash ("Flash (a = amount)", Color) = (1,1,1,0)
        _Wet ("Wetness", Range(0,1)) = 0
        _Emission ("Emission", Range(0,2)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass { Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "SCProps_Toy.hlsl"
            #include "SCCommon.hlsl"
            struct A { float4 pos : POSITION; float3 n : NORMAL; half4 c : COLOR; float4 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; half4 c : COLOR; float4 uv : TEXCOORD2; float3 os : TEXCOORD3; };
            V vert(A v) { V o; o.ws = TransformObjectToWorld(v.pos.xyz); o.pos = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(v.n); o.c = v.c; o.uv = v.uv; o.os = v.pos.xyz; return o; }
            half4 frag(V i) : SV_Target
            {
                half3 n = normalize(i.n);
                half3 col = SCPattern(i.c.rgb, i.uv.x, i.ws, n, i.uv.zw) * _Tint.rgb;
                half gloss = i.c.a;
                // Soaking runs down from the top in streaks.
                half drip = saturate(_Wet * 1.7 - SCNoise(i.os.xz * 14 + i.os.y * 1.5) * 0.7);
                col = lerp(col, _WetColor.rgb * (0.55 + 0.45 * dot(col, half3(0.3, 0.6, 0.1))), drip * 0.6);
                gloss = max(gloss, drip * 0.9);
                half3 lit = SCLight(col, i.ws, n, gloss, i.pos) + col * _Emission;
                lit = lerp(lit, _Flash.rgb, _Flash.a);
                return half4(lit, 1);
            }
            ENDHLSL }

        Pass { Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0 Cull Back
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #include "SCProps_Toy.hlsl"
            #include "SCShadowPasses.hlsl"
            ENDHLSL }
        Pass { Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            #include "SCProps_Toy.hlsl"
            #include "SCShadowPasses.hlsl"
            ENDHLSL }
        Pass { Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthNormalsFrag
            #pragma multi_compile_instancing
            #include "SCProps_Toy.hlsl"
            #include "SCShadowPasses.hlsl"
            ENDHLSL }
    }
}
