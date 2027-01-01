Shader "SplashClash/Sky"
{
    Properties { _Top ("Top", Color) = (0.27,0.6,0.93,1) _Horizon ("Horizon", Color) = (0.82,0.94,1,1) _Ground ("Ground", Color) = (0.62,0.78,0.55,1) }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "SCCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Top, _Horizon, _Ground;
            CBUFFER_END
            struct V { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float4 p : POSITION) { V o; o.pos = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d);
                half3 c = lerp(_Horizon.rgb, _Top.rgb, pow(saturate(d.y), 0.55));
                // Light fair-weather clouds on a dome projection.
                if (d.y > 0.02)
                {
                    float2 p = d.xz / (d.y + 0.25) * 1.05 + _Time.y * 0.005;
                    p += 0.35 * float2(SCNoise(p * 1.7), SCNoise(p * 1.7 + 8.1));
                    float n = SCFbm(p * 1.05) * 0.72 + SCFbm(p * 5.3 + 2.0) * 0.28;
                    half cloud = smoothstep(0.50, 0.70, n) * smoothstep(0.02, 0.22, d.y);
                    half3 cc = lerp(half3(0.80, 0.86, 0.93), half3(1, 1, 1), smoothstep(0.52, 0.72, n));
                    c = lerp(c, cc, cloud * 0.85);
                }
                c = lerp(c, _Ground.rgb, smoothstep(0.0, -0.06, d.y));
                float s = dot(d, normalize(_MainLightPosition.xyz));
                c += half3(1, 0.93, 0.75) * (smoothstep(0.9975, 0.9985, s) * 0.8 + pow(saturate(s), 60) * 0.25);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
