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
                half glow = 0;
                if (_Wet > 0.01)
                {
                    // Soaked cloth: dark patches spread from splotches to everywhere. The hue stays, so the team always reads.
                    half soak = smoothstep(0.0, 0.35, _Wet * 1.45 - SCNoise(i.os.xz * 11 + i.os.y * 7) * 0.62 - 0.08);
                    half grey = dot(col, half3(0.3, 0.59, 0.11));
                    half3 dark = max(0, lerp(grey.xxx, col, 1.3)) * 0.5;
                    col = lerp(col, dark, soak * 0.85);
                    gloss = max(gloss, soak * 0.85);
                    // Beads that sit still and streaks that run down.
                    float2 q = float2((i.os.x + i.os.z) * 26, i.os.y * 26);
                    half bead = smoothstep(0.80, 0.9, SCNoise(q)) * smoothstep(0.12, 0.4, _Wet);
                    float lane = floor(q.x * 0.8); float run = frac(i.os.y * 2.6 + _Time.y * (0.45 + 0.5 * SCHash(lane.xx)) + SCHash(lane.xx + 3.1));
                    half streak = smoothstep(0.86, 0.98, run) * step(0.62, SCHash(lane.xx + 7.7)) * smoothstep(0.45, 0.8, _Wet) * (1 - abs(n.y));
                    glow = saturate(bead * 0.55 + streak * 0.5);
                    gloss = max(gloss, glow);
                }
                half3 lit = SCLight(col, i.ws, n, gloss, i.pos) + col * _Emission + half3(0.62, 0.82, 0.95) * glow * 0.42;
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
