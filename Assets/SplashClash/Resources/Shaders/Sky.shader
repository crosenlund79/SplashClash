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
                // Flat-bottomed cartoon clouds on a dome projection.
                if (d.y > 0.02)
                {
                    float2 p = d.xz / (d.y + 0.22) * 1.15 + _Time.y * 0.006;
                    float n = SCNoise(p * 1.1) * 0.55 + SCNoise(p * 2.7 + 3.1) * 0.3 + SCNoise(p * 6.1) * 0.15;
                    half cloud = smoothstep(0.56, 0.62, n) * smoothstep(0.02, 0.16, d.y);
                    half3 cc = lerp(half3(0.86, 0.92, 0.98), half3(1, 1, 1), smoothstep(0.6, 0.74, n));
                    c = lerp(c, cc, cloud * 0.92);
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
