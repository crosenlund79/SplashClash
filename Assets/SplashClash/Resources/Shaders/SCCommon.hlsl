#ifndef SC_COMMON_INCLUDED
#define SC_COMMON_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// The same sky colours feed the skybox and every reflection.
half4 _SCSkyTop, _SCSkyHorizon, _SCSkyGround;

float SCHash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float SCNoise(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(SCHash(i), SCHash(i + float2(1, 0)), f.x), lerp(SCHash(i + float2(0, 1)), SCHash(i + 1), f.x), f.y);
}
float SCFbm(float2 p) { return SCNoise(p) * 0.55 + SCNoise(p * 2.13 + 3.7) * 0.29 + SCNoise(p * 4.51 + 9.1) * 0.16; }

half3 SCSky(float3 d)
{
    half3 c = lerp(_SCSkyHorizon.rgb, _SCSkyTop.rgb, pow(saturate(d.y), 0.55));
    return lerp(c, _SCSkyGround.rgb, smoothstep(0.02, -0.12, d.y));
}

Light SCSun(float3 posWS)
{
    float4 sc = TransformWorldToShadowCoord(posWS);
    #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
    sc = ComputeScreenPos(TransformWorldToHClip(posWS));
    #endif
    return GetMainLight(sc);
}

// Lets a painted pattern catch the light: turns its brightness into a small slope. Fades out before it can shimmer.
half3 SCBump(half3 n, float3 ws, half height, half amount)
{
    half fade = saturate(1.15 - distance(ws, GetCameraPositionWS()) / 16.0);
    if (fade <= 0) return n;
    float3 dx = ddx(ws), dy = ddy(ws), r1 = cross(dy, n), r2 = cross(n, dx); float det = dot(dx, r1);
    float3 g = sign(det) * (ddx(height) * r1 + ddy(height) * r2);
    return normalize(abs(det) * n - amount * fade * g);
}

// Sunlit day: clear light and shade, soft bounce, and reflections only on what is really shiny.
half3 SCLight(half3 albedo, float3 posWS, half3 n, half gloss, float4 posCS)
{
    Light l = SCSun(posWS);
    half ao = 1;
    #if defined(_SCREEN_SPACE_OCCLUSION)
    AmbientOcclusionFactor aof = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(posCS));
    ao = aof.indirectAmbientOcclusion;
    #endif
    half3 v = normalize(GetCameraPositionWS() - posWS);
    half nl = dot(n, l.direction);
    half lit = saturate(nl * 0.86 + 0.14) * l.shadowAttenuation;
    half3 col = albedo * (l.color * lit + SampleSH(n) * ao);
    half3 h = normalize(l.direction + v);
    half shine = smoothstep(0.3, 0.95, gloss);
    half spec = pow(saturate(dot(n, h)), lerp(14, 260, gloss)) * gloss * gloss * 1.7 * l.shadowAttenuation * saturate(nl * 4);
    half f = pow(1 - saturate(dot(n, v)), 5);
    col = lerp(col, SCSky(reflect(-v, n)) * lerp(0.6, 1, ao), (0.045 + 0.62 * f) * shine);
    return col + l.color * spec + albedo * f * 0.25 * ao;
}

// Surface patterns, chosen per vertex. Sets the brightness height used for bump. ws world, os object space.
half3 SCPattern(half3 c, float4 uv4, float3 p, float3 os, half3 n, inout half height, inout half bump)
{
    int k = (int)round(uv4.x); float2 uv = uv4.zw; height = 0; bump = 0;
    if (k == 1 || k == 17)
    {
        // Sawn timber: streaky grain along the board, knots, weathered ends. Broad parts are split into planks.
        float2 q = float2(uv4.y, uv4.z); float gap = 1, board = 0;
        if (k == 17) { float b = uv4.z / 0.19; board = floor(b); float f = abs(frac(b) - 0.5); gap = 1 - smoothstep(0.44, 0.49, f); q.x += board * 3.7; }
        float2 g = float2(q.x * 0.9, (q.y + uv4.w) * 15.0) + SCNoise(float2(q.x * 1.3, q.y * 5)) * 1.6;
        float a = SCNoise(g), b2 = SCNoise(float2(q.x * 2.4, (q.y + uv4.w) * 62.0));
        float2 kn = float2(q.x * 0.9, (q.y + uv4.w) * 6.0); float kc = SCHash(floor(kn) + board); float2 kf = (frac(kn) - 0.5) * float2(1.0, 0.8);
        float knot = step(0.86, kc) * (1 - smoothstep(0.05, 0.17, length(kf)));
        height = a * 0.5 + b2 * 0.5; bump = 0.006;
        c *= lerp(0.74, 1.12, a * 0.6 + b2 * 0.4) * (k == 17 ? lerp(0.86, 1.08, SCHash(board.xx + 2.3)) : 1);
        c = lerp(c, dot(c, half3(0.3, 0.5, 0.2)) * half3(1.02, 1.0, 0.95), 0.22 * SCNoise(q * 1.7));
        c *= 1 - 0.5 * knot; return c * lerp(0.28, 1, gap);
    }
    if (k == 2)
    {
        // Lawn: deep and dry patches, clover, fine blades.
        float a = SCFbm(p.xz * 0.16), b = SCFbm(p.xz * 0.9 + 11), d = SCNoise(p.xz * 9), e = SCNoise(p.xz * float2(46, 46) + d * 3);
        c = lerp(c, c * half3(1.24, 1.06, 0.72), smoothstep(0.5, 0.75, a) * 0.75);
        c = lerp(c, c * half3(0.66, 0.82, 0.7), smoothstep(0.52, 0.72, b) * 0.7);
        height = e; bump = 0.01;
        return c * lerp(0.84, 1.1, d) * lerp(0.72, 1.18, e);
    }
    if (k == 3)
    {
        // Cut stone with sunken, slightly mossy joints.
        float2 q = p.xz / float2(0.92, 0.66); q.x += 0.5 * fmod(abs(floor(q.y)), 2.0) + 0.13 * SCHash(floor(q.yy));
        float2 f = abs(frac(q) - 0.5), id = floor(q); float w = SCNoise(p.xz * 7) * 0.03, gap = smoothstep(0.43 - w, 0.475, max(f.x, f.y));
        float s = SCFbm(p.xz * 5 + id * 3.1), g = SCNoise(p.xz * 42);
        height = s * 0.6 + g * 0.25 - gap * 1.2; bump = 0.016;
        c *= lerp(0.8, 1.1, SCHash(id)) * lerp(0.84, 1.08, s) * lerp(0.92, 1.05, g);
        return lerp(c, c * half3(0.5, 0.56, 0.36), gap * 0.9);
    }
    if (k == 4)
    {
        float t = _Time.y * 0.5; float2 w = p.xz + 0.25 * float2(SCNoise(p.xz * 1.1 + t), SCNoise(p.xz * 1.1 + 5 - t));
        float a = SCNoise(w * 2.1 + t), b = SCNoise(w * 2.1 - t + 7.3);
        float caustic = pow(saturate(1 - abs(a - b) * 3.4), 6);
        height = a + b; bump = 0.03;
        return c * lerp(0.8, 1.0, SCNoise(p.xz * 0.5 - t * 0.3)) + caustic * half3(0.2, 0.26, 0.26);
    }
    if (k == 5) { half3 w = half3(0.9, 0.89, 0.85); return lerp(c, w, smoothstep(0.49, 0.51, frac(uv.y)) * (1 - smoothstep(0.985, 1, frac(uv.y)))); }
    if (k == 6) { float a = SCNoise(p.xy * 5 + p.z * 5), b = SCNoise(p.zy * 15 + p.x * 9); height = a + b; bump = 0.05; return c * lerp(0.5, 1.05, a) * lerp(0.7, 1.15, b); }
    if (k == 7)
    {
        float2 q = (abs(n.x) > abs(n.z) ? p.zy : p.xy) * float2(3.6, 9.5); q.x += 0.5 * fmod(abs(floor(q.y)), 2.0);
        float2 f = abs(frac(q) - 0.5); float gap = smoothstep(0.4, 0.46, max(f.x + 0.03, f.y)), s = SCNoise(q * 6);
        height = s * 0.3 - gap; bump = 0.008;
        return lerp(c * lerp(0.74, 1.12, SCHash(floor(q))) * lerp(0.88, 1.06, s), half3(0.62, 0.6, 0.55) * 0.8, gap * 0.85);
    }
    if (k == 8)
    {
        // Trodden earth: broad blotches, fine grit and a few pebbles.
        float a = SCFbm(p.xz * 0.5), b = SCNoise(p.xz * 6.0), g = SCNoise(p.xz * 34.0);
        c *= lerp(0.8, 1.1, a) * lerp(0.9, 1.06, b) * lerp(0.84, 1.08, g);
        float2 q = p.xz * 3.1, f = frac(q) - 0.5; float h = SCHash(floor(q)), peb = step(0.84, h) * (1 - smoothstep(0.08, 0.15, length(f + (h - 0.92) * 3)));
        height = g * 0.4 + b * 0.5 + peb; bump = 0.012;
        return lerp(c, c * lerp(0.75, 1.3, frac(h * 91)), peb);
    }
    if (k == 9)
    {
        // Overlapping roof shingles, running down the slope.
        float2 q = float2((abs(n.x) > abs(n.z) ? p.z : p.x) * 3.2, p.y * 4.6); q.x += 0.5 * fmod(abs(floor(q.y)), 2.0) + 0.2 * SCHash(floor(q.yy));
        float2 f = frac(q); float s = SCNoise(p.xz * 26 + p.y * 19);
        height = f.y * 0.5 + s * 0.2; bump = 0.012;
        return c * lerp(0.66, 1.1, SCHash(floor(q))) * lerp(0.5, 1.0, smoothstep(0.0, 0.2, f.y)) * lerp(0.7, 1.0, smoothstep(0.0, 0.05, min(f.x, 1 - f.x))) * lerp(0.84, 1.08, s);
    }
    if (k == 10)
    {
        // Summer camouflage: soft blotches in four tones of the base colour.
        float2 q = os.xy * 10 + os.z * float2(8, -7); float a = SCNoise(q + SCNoise(q * 2.3) * 1.1), b = SCNoise(q * 1.25 + 17.3 + SCNoise(q * 2.1 + 4) * 1.1), d = SCNoise(q * 1.5 + 41.0);
        half3 r = c; r = lerp(r, c * half3(1.5, 1.42, 1.2), smoothstep(0.55, 0.6, a)); r = lerp(r, c * half3(0.62, 0.52, 0.44), smoothstep(0.58, 0.63, b)); r = lerp(r, c * half3(0.4, 0.45, 0.4), smoothstep(0.68, 0.73, d));
        return r * lerp(0.92, 1.05, SCNoise(os.xy * 60 + os.z * 47));
    }
    if (k == 11) { float a = SCNoise(float2(os.x * 9 + os.z * 7, os.y * 5)); height = a; bump = 0.008; return c * lerp(0.86, 1.07, a) * lerp(0.94, 1.03, SCNoise(os.xy * 90 + os.z * 77)); }
    if (k == 12) { float a = SCNoise(float2(os.x * 70 + os.z * 52, os.y * 9)), b = SCNoise(float2(os.x * 20 - os.z * 17, os.y * 7)); height = a * 0.6 + b; bump = 0.006; return c * lerp(0.62, 1.3, a * 0.5 + b * 0.5); }
    if (k == 13) return c * half3(1.1, 1.0, 0.93) * lerp(half3(0.97, 0.93, 0.91), 1.04, SCNoise(os.xy * 7 + os.z * 9));
    if (k == 15)
    {
        // Lapped wooden cladding.
        float y = p.y / 0.19, f = frac(y); float s = SCNoise(float2((p.x + p.z) * 1.2, p.y * 42));
        height = f; bump = 0.02;
        return c * lerp(0.94, 1.04, SCHash(floor(y).xx)) * lerp(0.93, 1.03, s) * lerp(0.55, 1, smoothstep(0.0, 0.14, f)) * lerp(1.05, 0.97, f);
    }
    if (k == 16)
    {
        float a = SCNoise(float2(uv4.y * 1.6, uv4.z * 15) + SCNoise(float2(uv4.y * 3, uv4.w * 6))), b = SCNoise(float2(uv4.y * 5, uv4.w * 26 + uv4.z * 19));
        height = a + b * 0.5; bump = 0.03; return c * lerp(0.5, 1.15, a) * lerp(0.8, 1.1, b);
    }
    if (k == 18)
    {
        // Thin rubber over water: light collects in the belly.
        half3 v = normalize(GetCameraPositionWS() - p); half f = 1 - saturate(dot(n, v)), g = saturate(dot(-n, _MainLightPosition.xyz) * 0.5 + 0.5);
        return c * lerp(1.15, 0.62, f * f) + c * g * g * 0.5;
    }
    return c;
}
#endif
