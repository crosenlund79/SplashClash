Shader "SplashClash/Particle"
{
    // One shader for all particles; _Shape: 0 disc, 1 ring, 2 glossy drop, 3 star, 4 soft puff, 5 rubber shred, 6 splash crown. uv.z = age 0..1, uv.w = random
    Properties { _Shape ("Shape", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "IgnoreProjector"="True" }
        Pass { Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "SCCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half _Shape;
            CBUFFER_END
            struct A { float4 pos : POSITION; half4 c : COLOR; float4 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; float2 life : TEXCOORD1; };
            V vert(A v) { V o; o.pos = TransformObjectToHClip(v.pos.xyz); o.c = v.c; o.uv = v.uv.xy * 2 - 1; o.life = v.uv.zw; return o; }
            half4 frag(V i) : SV_Target
            {
                half4 c = i.c; float r = length(i.uv); float w = fwidth(r) + 0.02;
                int s = (int)round(_Shape);
                if (s == 0) c.a *= 1 - smoothstep(0.9 - w, 0.9 + w, r);
                else if (s == 1) c.a *= smoothstep(0.62, 0.86, r) * (1 - smoothstep(0.92, 0.99, r));
                else if (s == 2)
                {
                    // Clear drop: bright belly, darker rim, hard glint.
                    c.a *= 1 - smoothstep(0.88 - w, 0.88 + w, r);
                    c.rgb *= lerp(1.12, 0.72, smoothstep(0.35, 0.85, r)) * lerp(0.9, 1.15, saturate(0.5 - i.uv.y * 0.6));
                    c.rgb = lerp(c.rgb, 1, 0.3); c.a *= lerp(0.6, 1, smoothstep(0.2, 0.8, r));
                    c.rgb = lerp(c.rgb, 1, (1 - smoothstep(0.14, 0.3, length(i.uv - float2(-0.28, 0.34)))) * 0.95);
                }
                else if (s == 6)
                {
                    // Splash crown: jagged tongues of water shoot out, tear open from the middle and break up.
                    float t = i.life.x, seed = i.life.y * 37.0, a = atan2(i.uv.y, i.uv.x);
                    float2 ring = float2(cos(a), sin(a));
                    float tongue = SCNoise(ring * 3.1 + seed) * 0.5 + SCNoise(ring * 8.5 + seed * 1.7) * 0.5;
                    float reach = lerp(0.3, 1.0, 1 - pow(1 - t, 3)) * lerp(0.42, 1.0, tongue * tongue * 1.6);
                    float inner = smoothstep(0.1, 0.9, t) * 0.85 * reach;
                    float tear = SCNoise(i.uv * 7 + seed) * 0.6 + SCNoise(float2(a * 5, r * 5 - t * 5) + seed) * 0.4;
                    float body = (1 - smoothstep(reach - 0.07, reach, r)) * smoothstep(inner - 0.12, inner + 0.05, r + 0.02) * smoothstep(t * 0.95 - 0.18, t * 0.95 + 0.06, tear + 0.12);
                    float rim = smoothstep(reach - 0.22, reach - 0.04, r) + smoothstep(0.62, 0.8, tear);
                    c.a *= saturate(body) * (1 - smoothstep(0.7, 1, t)) * lerp(0.35, 0.92, saturate(smoothstep(0.0, 0.7, r) + rim * 0.5)); c.rgb = lerp(c.rgb, 1, saturate(rim * 0.7));
                }
                else if (s == 3)
                {
                    float a = atan2(i.uv.y, i.uv.x); float k = cos(floor(0.5 + a / 1.2566) * 1.2566 - a) * r;
                    float d = lerp(k, r, 0.35);
                    c.a *= 1 - smoothstep(0.52, 0.58, d);
                }
                else if (s == 4) c.a *= saturate(1 - r) * saturate(1 - r) * 1.4;
                else c.a *= step(abs(i.uv.x) + 0.35 * sin(i.uv.y * 5) * 0.5, 0.6) * step(abs(i.uv.y), 0.85);
                clip(c.a - 0.004);
                return c;
            }
            ENDHLSL }
    }
}
