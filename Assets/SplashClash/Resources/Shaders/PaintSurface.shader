Shader "SplashClash/PaintSurface"
{
    Properties { _PaintLayer ("Territory layer", Float) = 0 }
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
            #include "SCProps_Paint.hlsl"
            #include "SCCommon.hlsl"
            TEXTURE2D(_SCPaintTex0); TEXTURE2D(_SCPaintTex1); TEXTURE2D(_SCPaintTexB0); TEXTURE2D(_SCPaintTexB1); SAMPLER(sampler_linear_clamp);
            float4 _SCPaintRect;
            half4 _SCTeam0, _SCTeam1, _SCTeam2, _SCTeam3, _SCTeam4, _SCTeam5;
            float _SCManySides;
            struct A { float4 pos : POSITION; float3 n : NORMAL; half4 c : COLOR; float4 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; half4 c : COLOR; float4 uv : TEXCOORD2; };
            V vert(A v) { V o; o.ws = TransformObjectToWorld(v.pos.xyz); o.pos = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(v.n); o.c = v.c; o.uv = v.uv; return o; }
            half4 Raw(float2 uv)
            {
                return _PaintLayer < 0.5 ? SAMPLE_TEXTURE2D_LOD(_SCPaintTex0, sampler_linear_clamp, uv, 0) : SAMPLE_TEXTURE2D_LOD(_SCPaintTex1, sampler_linear_clamp, uv, 0);
            }
            half3 RawB(float2 uv)
            {
                if (_SCManySides < 0.5) return 0;
                return _PaintLayer < 0.5 ? SAMPLE_TEXTURE2D_LOD(_SCPaintTexB0, sampler_linear_clamp, uv, 0).rgb : SAMPLE_TEXTURE2D_LOD(_SCPaintTexB1, sampler_linear_clamp, uv, 0).rgb;
            }
            half Thick(float2 uv) { half4 t = Raw(uv); half3 b = RawB(uv); return max(max(t.r, max(t.g, t.b)), max(b.r, max(b.g, b.b))); }
            half4 frag(V i) : SV_Target
            {
                half3 n = normalize(i.n);
                half3 base = SCPattern(i.c.rgb, i.uv.x, i.ws, n, i.uv.zw);
                float2 xz = i.ws.xz;
                // Break up the cell grid so borders look like water, not tiles.
                float2 wob = float2(SCNoise(xz * 3.1), SCNoise(xz * 3.1 + 19.7)) - 0.5;
                wob += (float2(SCNoise(xz * 9.0 + 5), SCNoise(xz * 9.0 + 31)) - 0.5) * 0.4;
                float2 uv = (xz + wob * 0.24 - _SCPaintRect.xy) * _SCPaintRect.zw;
                half4 t = Raw(uv); half3 tb = RawB(uv);
                half mb = max(tb.r, max(tb.g, tb.b)), m = max(max(t.r, max(t.g, t.b)), mb);
                half up = smoothstep(0.45, 0.65, n.y);
                half cover = smoothstep(0.30, 0.42, m) * up;
                half3 team = t.r >= m ? _SCTeam0.rgb : (t.g >= m ? _SCTeam1.rgb : (t.b >= m ? _SCTeam2.rgb : (tb.r >= m ? _SCTeam3.rgb : (tb.g >= m ? _SCTeam4.rgb : _SCTeam5.rgb))));
                // Faint per-team texture as a second cue next to hue.
                float mark = 0;
                if (t.r >= m) mark = smoothstep(0.55, 0.8, sin(xz.y * 5.0 + sin(xz.x * 3.0) * 1.1));
                else if (t.g >= m) { float2 c = frac(xz * 0.9) - 0.5; mark = 1 - smoothstep(0.13, 0.19, length(c)); }
                else if (t.b >= m) { float2 c = abs(frac((xz.xy + xz.yx * float2(1, -1)) * 0.55) - 0.5); mark = smoothstep(0.42, 0.46, max(c.x, c.y)); }
                half shade = lerp(0.82, 1.1, dot(base, half3(0.33, 0.5, 0.17)) * 1.15);
                half3 wet = team * shade * (1 + mark * 0.10);
                wet = lerp(wet, half3(1, 1, 1), t.a * 0.38);
                float2 e = float2(0.16, 0) * _SCPaintRect.zz;
                half hx = Thick(uv + e.xy) - Thick(uv - e.xy), hz = Thick(uv + e.yx) - Thick(uv - e.yx);
                half rip = (SCNoise(xz * 6 + _Time.y * 0.35) - 0.5) * 0.10;
                half3 wn = normalize(n - half3(hx, 0, hz) * 0.55 + half3(rip, 0, -rip));
                half3 nn = normalize(lerp(n, wn, cover));
                half edge = saturate(1 - abs(m - 0.40) * 9) * up;
                half3 col = lerp(base, wet, cover * 0.93);
                col = lerp(col, team * 0.62, edge * 0.45 * step(0.05, m));
                half3 lit = SCLight(col, i.ws, nn, lerp(i.c.a, 0.82, cover), i.pos);
                // Cheap sky sheen on wet ground at low angles.
                half3 v = normalize(GetCameraPositionWS() - i.ws);
                half f = pow(1 - saturate(dot(nn, v)), 4) * cover;
                lit = lerp(lit, half3(0.75, 0.9, 1), f * 0.28);
                return half4(lit, 1);
            }
            ENDHLSL }

        Pass { Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0 Cull Back
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #include "SCProps_Paint.hlsl"
            #include "SCShadowPasses.hlsl"
            ENDHLSL }
        Pass { Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            #include "SCProps_Paint.hlsl"
            #include "SCShadowPasses.hlsl"
            ENDHLSL }
        Pass { Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthNormalsFrag
            #pragma multi_compile_instancing
            #include "SCProps_Paint.hlsl"
            #include "SCShadowPasses.hlsl"
            ENDHLSL }
    }
}
