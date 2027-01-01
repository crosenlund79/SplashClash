Shader "SplashClash/Stream"
{
    // Water in flight: ribbons that always face the camera but are lit as round jets. They bend what lies behind them.
    // colour = side tint (a = opacity), normal = across, uv = across -1..1, metres along, break-up 0..1, seed
    Properties { _Dummy ("", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+5" "IgnoreProjector"="True" }
        Pass { Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "SCCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Dummy;
            CBUFFER_END
            TEXTURE2D_X(_CameraOpaqueTexture); SAMPLER(sampler_linear_clamp);
            float _SCRefract;
            struct A { float4 pos : POSITION; float3 side : NORMAL; half4 c : COLOR; float4 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; half3 side : TEXCOORD1; half4 c : COLOR; float4 uv : TEXCOORD2; };
            V vert(A v) { V o; o.ws = v.pos.xyz; o.pos = TransformWorldToHClip(o.ws); o.side = v.side; o.c = v.c; o.uv = v.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                float u = i.uv.x, along = i.uv.y, tear = i.uv.z, seed = i.uv.w;
                half3 v = normalize(GetCameraPositionWS() - i.ws);
                // The jet swells and pinches, and frays more the further it has flown.
                float wave = SCNoise(float2(along * 5.0, seed)) - 0.5, fine = SCNoise(float2(along * 15.0, u * 1.8 + seed));
                float half_ = 1 - 0.28 * (wave + 0.5) - (0.18 + 0.4 * tear) * fine;
                float r = abs(u) / max(half_, 0.05); if (r > 1) discard;
                float holes = SCNoise(float2(along * 3.3, u * 1.4 + seed * 2.0)) * 0.65 + fine * 0.35;
                half a = smoothstep(tear * 0.72 - 0.2, tear * 0.72 + 0.02, holes) * (1 - smoothstep(0.86, 1.0, r));
                half x = u / max(half_, 0.05);
                half3 n = normalize(i.side * x + v * sqrt(saturate(1 - x * x)) + v * 0.08 + (fine - 0.5) * 0.7 * cross(i.side, v));
                half f = pow(1 - saturate(dot(n, v)), 3);
                Light l = GetMainLight();
                half spec = pow(saturate(dot(n, normalize(l.direction + v))), 70) * 1.8;
                half3 clearCol;
                if (_SCRefract > 0.5)
                {
                    float2 suv = GetNormalizedScreenSpaceUV(i.pos); half3 nv = TransformWorldToViewDir(n);
                    clearCol = SAMPLE_TEXTURE2D_X_LOD(_CameraOpaqueTexture, sampler_linear_clamp, suv - nv.xy * 0.035, 0).rgb * (0.72 + 0.45 * i.c.rgb);
                }
                else clearCol = i.c.rgb * 0.8;
                half3 body = lerp(clearCol, i.c.rgb * (0.5 + 0.55 * SCSky(float3(0, 1, 0))) + 0.08, _SCRefract > 0.5 ? 0.5 : 0.9);
                half foam = smoothstep(0.50, 0.74, SCNoise(float2(along * 2.1, u * 3.2 + seed)) * 0.6 + fine * 0.4) * 0.75 + smoothstep(0.62, 0.95, r) * 0.5;
                half3 col = lerp(body, SCSky(reflect(-v, n)), 0.10 + 0.5 * f);
                col = lerp(col, half3(0.95, 0.99, 1.0), saturate(foam * 0.8)) + spec;
                return half4(col, saturate(a * i.c.a));
            }
            ENDHLSL }
    }
}
