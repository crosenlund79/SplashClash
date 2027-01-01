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
            float _SCManySides, _SCTeamTint;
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
                half3 n = normalize(i.n); half height, bump;
                half3 base = SCPattern(i.c.rgb, i.uv, i.ws, i.ws, n, height, bump);
                half3 bn = bump > 0 ? SCBump(n, i.ws, height, bump) : n;
                float2 xz = i.ws.xz;
                // Break up the cell grid so borders look like water, not tiles.
                float2 wob = float2(SCNoise(xz * 2.3), SCNoise(xz * 2.3 + 19.7)) - 0.5;
                wob += (float2(SCNoise(xz * 7.0 + 5), SCNoise(xz * 7.0 + 31)) - 0.5) * 0.5;
                float2 uv = (xz + wob * 0.34 - _SCPaintRect.xy) * _SCPaintRect.zw;
                half4 t = Raw(uv); half3 tb = RawB(uv);
                half mb = max(tb.r, max(tb.g, tb.b)), m = max(max(t.r, max(t.g, t.b)), mb);
                half up = smoothstep(0.45, 0.65, n.y);
                half cover = smoothstep(0.26, 0.44, m) * up;
                half3 lit;
                if (cover > 0.002)
                {
                    half3 team = t.r >= m ? _SCTeam0.rgb : (t.g >= m ? _SCTeam1.rgb : (t.b >= m ? _SCTeam2.rgb : (tb.r >= m ? _SCTeam3.rgb : (tb.g >= m ? _SCTeam4.rgb : _SCTeam5.rgb))));
                    half3 v = normalize(GetCameraPositionWS() - i.ws);
                    half deep = smoothstep(0.42, 0.62, m);
                    // Water gathers in hollows: most of the ground is soaked, some of it stands under a clear puddle.
                    half hollow = SCFbm(xz * 0.62 + 4.2), flat = smoothstep(0.93, 0.985, n.y);
                    half pool = smoothstep(0.525, 0.565, hollow + t.a * 0.10) * deep * flat;
                    half shore = smoothstep(0.475, 0.525, hollow + t.a * 0.10) * (1 - pool) * deep * flat;
                    half grey = dot(base, half3(0.3, 0.55, 0.15));
                    // Soaked ground keeps its texture and turns darker and richer; the side's dye sits on top like a glaze.
                    half3 soaked = base * lerp(lerp(0.58, 0.42, shore), 0.36, pool);
                    half3 dyed = team * (0.08 + 1.75 * grey) * lerp(1, 0.72, shore);
                    half3 col = lerp(soaked, dyed, _SCTeamTint * lerp(0.76, 0.72, pool));
                    // Ripples: slow wind on the pools, quick rings where water has just landed.
                    float2 rp = xz * 5.5; float s1 = _Time.y * 0.55, amp = 0.05 + t.a * 0.30;
                    half2 rip = half2(SCNoise(rp + s1) - SCNoise(rp + float2(0.35, 0) + s1), SCNoise(rp - s1) - SCNoise(rp + float2(0, 0.35) - s1)) * amp * 2.2;
                    half3 wn = normalize(lerp(bn, half3(rip.x, 1, rip.y), pool));
                    half gloss = lerp(0.5 + 0.28 * SCNoise(xz * 3.3), 0.97, pool);
                    half3 w = SCLight(col, i.ws, wn, gloss, i.pos);
                    half f = pow(1 - saturate(dot(wn, v)), 4);
                    half3 r = reflect(-v, wn); r.y = abs(r.y);
                    half sun = GetMainLight().shadowAttenuation;
                    half cloud = smoothstep(0.5, 0.68, SCFbm(r.xz / (r.y + 0.3) * 1.4 + _Time.y * 0.01));
                    half3 sky = lerp(SCSky(r), half3(1, 1, 1), cloud * 0.45);
                    w = lerp(w, lerp(sky, sky * (team * 0.95 + 0.3), _SCTeamTint * 0.72), pool * (0.24 + 0.62 * f));
                    w = lerp(w, w * 0.72 + sky * 0.16, (1 - pool) * f * 0.8);
                    // Freshly landed water is white with foam for an instant.
                    half foam = t.a * smoothstep(0.4, 0.72, SCNoise(xz * 23 + _Time.y * 2) * 0.55 + SCNoise(xz * 9 - _Time.y) * 0.45) * 0.6;
                    w = lerp(w, half3(0.93, 0.98, 1), foam);
                    // A thin bright waterline keeps borders between sides legible from any angle.
                    half line1 = saturate(1 - abs(m - 0.42) * 11) * up;
                    w = lerp(w, lerp(half3(0.9, 0.97, 1), team, 0.55) * (0.55 + 0.5 * sun), line1 * (0.2 + 0.42 * _SCTeamTint));
                    lit = lerp(SCLight(base, i.ws, bn, i.c.a, i.pos), w, cover);
                }
                else lit = SCLight(base, i.ws, bn, i.c.a, i.pos);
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
