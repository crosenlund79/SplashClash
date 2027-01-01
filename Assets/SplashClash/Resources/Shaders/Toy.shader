Shader "SplashClash/Toy"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _WetColor ("Wet Colour", Color) = (0.6,0.9,1,1)
        _Flash ("Flash (a = amount)", Color) = (1,1,1,0)
        _Wet ("Wetness", Range(0,1)) = 0
        _Emission ("Emission", Range(0,2)) = 0
        _Level ("Water level of tanks", Range(0,1)) = 0.8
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
                half3 n = normalize(i.n), geo = n; half height, bump;
                half gloss = i.c.a, glow = 0;
                half3 col = SCPattern(i.c.rgb, i.uv, i.ws, i.os, n, height, bump) * _Tint.rgb;
                if (bump > 0) n = SCBump(n, i.ws, height, bump);
                if (round(i.uv.x) == 14)
                {
                    // Clear plastic tank: pale shell, blue water up to the level, a bright surface line and bubbles.
                    half3 v = normalize(GetCameraPositionWS() - i.ws); half edge = pow(1 - saturate(dot(n, v)), 1.6);
                    half level = _Level * 0.92 + 0.02 * sin(_Time.y * 4 + i.ws.x * 23 + i.ws.z * 19);
                    half under = smoothstep(0.012, -0.012, i.uv.y - level), lid = (1 - smoothstep(0.0, 0.03, abs(i.uv.y - level))) * step(0.03, _Level);
                    half bubble = smoothstep(0.84, 0.92, SCNoise(float2((i.os.x + i.os.z) * 48, i.os.y * 48 - _Time.y * 2.4)));
                    half3 water = lerp(half3(0.10, 0.52, 0.86), i.c.rgb, 0.3) * lerp(0.75, 1.35, saturate(i.uv.y + 0.25)) + bubble * 0.3;
                    half3 shell = lerp(half3(0.62, 0.78, 0.84), i.c.rgb, 0.25);
                    col = lerp(shell, water, under) + lid * 0.35 + edge * half3(0.25, 0.32, 0.36); gloss = 0.96;
                }
                if (_Wet > 0.01)
                {
                    // Soaked cloth: dark patches spread from splotches to everywhere. The hue stays, so the team always reads.
                    half soak = smoothstep(0.0, 0.3, _Wet * 1.45 - SCNoise(i.os.xz * 11 + i.os.y * 7) * 0.62 - 0.05);
                    half grey = dot(col, half3(0.3, 0.59, 0.11));
                    half3 dark = max(0, lerp(grey.xxx, col, 1.35)) * 0.44;
                    col = lerp(col, dark, soak * 0.9);
                    gloss = max(gloss, soak * 0.82);
                    // Beads that sit still and streaks that run down.
                    float2 q = float2((i.os.x + i.os.z) * 30, i.os.y * 30);
                    half bead = smoothstep(0.78, 0.9, SCNoise(q)) * smoothstep(0.1, 0.35, _Wet);
                    float lane = floor(q.x * 0.8); float run = frac(i.os.y * 2.6 + _Time.y * (0.45 + 0.5 * SCHash(lane.xx)) + SCHash(lane.xx + 3.1));
                    half streak = smoothstep(0.84, 0.98, run) * step(0.55, SCHash(lane.xx + 7.7)) * smoothstep(0.4, 0.8, _Wet) * (1 - abs(geo.y));
                    glow = saturate(bead * 0.6 + streak * 0.6);
                    gloss = max(gloss, glow);
                }
                half3 lit = SCLight(col, i.ws, n, gloss, i.pos) + col * _Emission + half3(0.62, 0.82, 0.95) * glow * 0.4;
                // A hit lights up the outline of the victim for a moment.
                half rim = pow(1 - saturate(dot(geo, normalize(GetCameraPositionWS() - i.ws))), 1.5);
                lit = lerp(lit, _Flash.rgb, _Flash.a * (0.12 + 0.88 * rim));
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
