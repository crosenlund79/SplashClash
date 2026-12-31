Shader "SplashClash/Particle"
{
    // One shader for all particles; _Shape: 0 disc, 1 ring, 2 glossy drop, 3 star, 4 soft puff, 5 rubber shred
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
            struct A { float4 pos : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; };
            V vert(A v) { V o; o.pos = TransformObjectToHClip(v.pos.xyz); o.c = v.c; o.uv = v.uv * 2 - 1; return o; }
            half4 frag(V i) : SV_Target
            {
                half4 c = i.c; float r = length(i.uv); float w = fwidth(r) + 0.02;
                int s = (int)round(_Shape);
                if (s == 0) c.a *= 1 - smoothstep(0.9 - w, 0.9 + w, r);
                else if (s == 1) c.a *= smoothstep(0.62, 0.86, r) * (1 - smoothstep(0.92, 0.99, r));
                else if (s == 2)
                {
                    c.a *= 1 - smoothstep(0.88 - w, 0.88 + w, r);
                    c.rgb = lerp(c.rgb, 1, (1 - smoothstep(0.16, 0.3, length(i.uv - float2(-0.28, 0.32)))) * 0.85 + smoothstep(0.55, 0.88, r) * 0.25);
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
