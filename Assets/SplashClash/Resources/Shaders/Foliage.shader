Shader "SplashClash/Foliage"
{
    // Leaf cards. uv.x = kind (slice), uv.zw = card uv; colour = tone, a = phase. Kind 4 and up are not used.
    Properties { _Leaves ("Leaves", 2DArray) = "" {} }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" }
        Cull Off
        HLSLINCLUDE
        #include "SCCommon.hlsl"
        TEXTURE2D_ARRAY(_Leaves); SAMPLER(sampler_Leaves);
        CBUFFER_START(UnityPerMaterial)
        float4 _Leaves_TexelSize;
        CBUFFER_END
        struct A { float4 pos : POSITION; float3 n : NORMAL; half4 c : COLOR; float4 uv : TEXCOORD0; };
        float3 Sway(float3 ws, float phase, float free) { float t = _Time.y; return ws + float3(sin(t * 1.3 + ws.x * 0.5 + phase * 6) + 0.5 * sin(t * 3.1 + phase * 19), 0.35 * sin(t * 2.2 + phase * 11), cos(t * 1.1 + ws.z * 0.5 + phase * 7)) * 0.022 * free; }
        // Mip levels thin leaves out; widen them again so far crowns stay full.
        half Cover(float4 uv, out half shade, out half petal)
        {
            half4 s = SAMPLE_TEXTURE2D_ARRAY(_Leaves, sampler_Leaves, uv.zw, round(uv.x)); shade = s.r; petal = s.g;
            float2 d = max(abs(ddx(uv.zw)), abs(ddy(uv.zw))) * 256.0; float lod = max(0, log2(max(d.x, d.y)));
            return s.a * (1 + lod * 0.28);
        }
        ENDHLSL
        Pass { Name "Forward" Tags { "LightMode"="UniversalForward" } AlphaToMask On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            struct V { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; half4 c : COLOR; float4 uv : TEXCOORD2; };
            V vert(A v) { V o; o.ws = Sway(TransformObjectToWorld(v.pos.xyz), v.c.a, v.uv.w + 0.4); o.pos = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(v.n); o.c = v.c; o.uv = v.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                half shade, petal; half a = Cover(i.uv, shade, petal);
                a = saturate((a - 0.5) / max(fwidth(a), 0.001) + 0.5); clip(a - 0.3);
                half3 n = normalize(i.n), v = normalize(GetCameraPositionWS() - i.ws); Light l = SCSun(i.ws);
                half3 col = i.c.rgb * lerp(0.55, 1.25, shade);
                half nl = dot(n, l.direction), lit = saturate(nl * 0.7 + 0.3) * l.shadowAttenuation;
                // Sun from behind glows through the leaves.
                half back = pow(saturate(dot(-v, l.direction)), 3) * 0.7 * l.shadowAttenuation;
                half3 c = col * (l.color * lit + SampleSH(n)) + col * half3(1.25, 1.2, 0.5) * l.color * back;
                c += l.color * pow(saturate(dot(n, normalize(l.direction + v))), 24) * 0.05 * l.shadowAttenuation;
                return half4(c, a);
            }
            ENDHLSL }
        Pass { Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct V { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; };
            V vert(A v)
            {
                V o; float3 ws = Sway(TransformObjectToWorld(v.pos.xyz), v.c.a, v.uv.w + 0.4); float4 cs = TransformWorldToHClip(ApplyShadowBias(ws, TransformObjectToWorldNormal(v.n), _LightDirection));
                #if UNITY_REVERSED_Z
                cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.pos = cs; o.uv = v.uv; return o;
            }
            half4 frag(V i) : SV_Target { half s, p; clip(Cover(i.uv, s, p) - 0.5); return 0; }
            ENDHLSL }
        Pass { Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct V { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; };
            V vert(A v) { V o; o.pos = TransformWorldToHClip(Sway(TransformObjectToWorld(v.pos.xyz), v.c.a, v.uv.w + 0.4)); o.uv = v.uv; return o; }
            half4 frag(V i) : SV_Target { half s, p; clip(Cover(i.uv, s, p) - 0.5); return i.pos.z; }
            ENDHLSL }
        Pass { Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct V { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; half3 n : TEXCOORD1; };
            V vert(A v) { V o; o.pos = TransformWorldToHClip(Sway(TransformObjectToWorld(v.pos.xyz), v.c.a, v.uv.w + 0.4)); o.uv = v.uv; o.n = TransformObjectToWorldNormal(v.n); return o; }
            half4 frag(V i) : SV_Target { half s, p; clip(Cover(i.uv, s, p) - 0.5); return half4(normalize(i.n), 0); }
            ENDHLSL }
    }
}
