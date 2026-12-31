#ifndef SC_COMMON_INCLUDED
#define SC_COMMON_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float SCHash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float SCNoise(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(SCHash(i), SCHash(i + float2(1, 0)), f.x), lerp(SCHash(i + float2(0, 1)), SCHash(i + 1), f.x), f.y);
}

// Soft vinyl look: wrapped diffuse, tinted shade, tight highlight and a sky rim.
half3 SCLight(half3 albedo, float3 posWS, half3 n, half gloss, float4 posCS)
{
    float4 sc = TransformWorldToShadowCoord(posWS);
    #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
    sc = ComputeScreenPos(TransformWorldToHClip(posWS));
    #endif
    Light l = GetMainLight(sc);
    half ao = 1;
    #if defined(_SCREEN_SPACE_OCCLUSION)
    AmbientOcclusionFactor aof = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(posCS));
    ao = aof.indirectAmbientOcclusion;
    #endif
    half3 v = normalize(GetCameraPositionWS() - posWS);
    half nl = dot(n, l.direction);
    half wrap = saturate(nl * 0.75 + 0.25);
    half lit = wrap * lerp(0.0, 1.0, l.shadowAttenuation);
    half3 amb = SampleSH(n) * ao;
    half3 h = normalize(l.direction + v);
    half spec = pow(saturate(dot(n, h)), lerp(18, 220, gloss)) * gloss * 1.4 * l.shadowAttenuation * saturate(nl * 4);
    half rim = pow(1 - saturate(dot(n, v)), 3.5) * (0.18 + 0.35 * gloss) * saturate(n.y * 0.5 + 0.6);
    half3 col = albedo * (l.color * lit + amb);
    col += l.color * spec + half3(0.75, 0.9, 1.0) * rim * ao * 0.6;
    return col;
}

// Procedural surface patterns, chosen per vertex. 0 plain, 1 wood, 2 grass, 3 patio, 4 pool, 5 candy stripes, 6 foliage, 7 bricks
half3 SCPattern(half3 c, float pat, float3 p, half3 n, float2 uv)
{
    int k = (int)round(pat);
    if (k == 1)
    {
        float2 q = abs(n.y) > 0.5 ? p.xz : (abs(n.x) > abs(n.z) ? p.zy : p.xy);
        float g = SCNoise(q * float2(2.2, 16.0)) * 0.6 + SCNoise(q * float2(5.0, 48.0)) * 0.4;
        return c * lerp(0.86, 1.08, g);
    }
    if (k == 2)
    {
        float stripe = smoothstep(-0.12, 0.12, sin(length(p.xz) * 1.571));
        float n1 = SCNoise(p.xz * 0.35), n2 = SCNoise(p.xz * 7.0), n3 = SCNoise(p.xz * float2(38, 38));
        c *= lerp(0.93, 1.06, stripe) * lerp(0.94, 1.06, n1) * lerp(0.93, 1.05, n2) * lerp(0.9, 1.08, n3);
        return c;
    }
    if (k == 3)
    {
        float2 q = p.xz / 1.1; q.x += 0.5 * fmod(abs(floor(q.y)), 2.0);
        float2 f = abs(frac(q) - 0.5);
        float gap = smoothstep(0.455, 0.485, max(f.x, f.y));
        return lerp(c * lerp(0.93, 1.05, SCHash(floor(q))) * lerp(0.96, 1.03, SCNoise(p.xz * 14)), c * 0.72, gap);
    }
    if (k == 4)
    {
        float t = _Time.y * 0.5;
        float a = SCNoise(p.xz * 1.6 + t), b = SCNoise(p.xz * 1.6 - t + 7.3);
        float caustic = pow(saturate(1 - abs(a - b) * 3.2), 5);
        return c * 0.95 + caustic * 0.22;
    }
    if (k == 5) return lerp(c, half3(0.97, 0.95, 0.9), step(0.5, frac(uv.y)));
    if (k == 6) return c * lerp(0.74, 1.12, SCNoise(p.xy * 5 + p.z * 5)) * lerp(0.85, 1.1, SCNoise(p.zy * 13));
    if (k == 7)
    {
        float2 q = (abs(n.x) > abs(n.z) ? p.zy : p.xy) * float2(2.0, 4.2); q.x += 0.5 * fmod(abs(floor(q.y)), 2.0);
        float2 f = abs(frac(q) - 0.5);
        return lerp(c * lerp(0.9, 1.06, SCHash(floor(q))), c * 1.18, smoothstep(0.43, 0.47, max(f.x, f.y)));
    }
    if (k == 8)
    {
        // Trodden earth: broad blotches, fine grit and a few pebbles.
        float a = SCNoise(p.xz * 0.7), b = SCNoise(p.xz * 6.0), g = SCNoise(p.xz * 34.0);
        c *= lerp(0.88, 1.08, a) * lerp(0.94, 1.05, b) * lerp(0.92, 1.05, g);
        float2 q = p.xz * 2.3; float2 f = frac(q) - 0.5; float h = SCHash(floor(q));
        return lerp(c, c * 1.22, step(0.86, h) * (1 - smoothstep(0.10, 0.16, length(f + (h - 0.93) * 3))));
    }
    if (k == 9)
    {
        // Overlapping roof shingles, following the mesh coordinates down the slope.
        float2 q = float2((abs(n.x) > abs(n.z) ? p.z : p.x) * 1.7, p.y * 2.6); q.x += 0.5 * fmod(abs(floor(q.y)), 2.0);
        float2 f = frac(q);
        return c * lerp(0.86, 1.08, SCHash(floor(q))) * lerp(0.74, 1.0, smoothstep(0.0, 0.16, f.y)) * lerp(0.86, 1.0, smoothstep(0.0, 0.06, min(f.x, 1 - f.x)));
    }
    return c;
}
#endif
