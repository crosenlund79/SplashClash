Shader "SplashClash/Grass"
{
    // Short lawn blades on top of the ground material. They read the same territory data, so wet grass shows the same side.
    // uv = foot x, height above foot, foot y, foot z; colour.r = tone
    Properties { _Color ("Lawn colour", Color) = (0.4,0.55,0.2,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+1" }
        Cull Off
        Pass { Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "SCCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            CBUFFER_END
            TEXTURE2D(_SCPaintTex0); TEXTURE2D(_SCPaintTexB0); SAMPLER(sampler_linear_clamp);
            float4 _SCPaintRect; half4 _SCTeam0, _SCTeam1, _SCTeam2, _SCTeam3, _SCTeam4, _SCTeam5; float _SCTeamTint, _SCGrassRange;
            struct A { float4 pos : POSITION; half4 c : COLOR; float4 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; half3 c : COLOR; half wet : TEXCOORD0; float3 ws : TEXCOORD1; };
            V vert(A v)
            {
                V o; float3 foot = float3(v.uv.x, v.uv.z, v.uv.w), ws = v.pos.xyz; float h = v.uv.y;
                float2 uv = (foot.xz - _SCPaintRect.xy) * _SCPaintRect.zw;
                half4 t = SAMPLE_TEXTURE2D_LOD(_SCPaintTex0, sampler_linear_clamp, uv, 0); half3 b = SAMPLE_TEXTURE2D_LOD(_SCPaintTexB0, sampler_linear_clamp, uv, 0).rgb;
                half mb = max(b.r, max(b.g, b.b)), m = max(max(t.r, max(t.g, t.b)), mb), wet = smoothstep(0.3, 0.45, m);
                half3 team = t.r >= m ? _SCTeam0.rgb : (t.g >= m ? _SCTeam1.rgb : (t.b >= m ? _SCTeam2.rgb : (b.r >= m ? _SCTeam3.rgb : (b.g >= m ? _SCTeam4.rgb : _SCTeam5.rgb))));
                // Puddles drown the blades, soaked lawn lies flatter.
                half drown = smoothstep(0.50, 0.56, SCFbm(foot.xz * 0.62 + 4.2)) * wet;
                float far = saturate(1.25 - distance(foot, GetCameraPositionWS()) / max(1, _SCGrassRange) * 1.25);
                float keep = far * lerp(1, 0.66, wet) * (1 - drown * 0.94);
                ws = lerp(foot, ws, keep);
                float wind = sin(_Time.y * 1.7 + foot.x * 0.7 + foot.z * 0.4) + 0.6 * sin(_Time.y * 3.7 + foot.x * 2.1);
                ws.xz += float2(0.7, 0.5) * wind * h * 0.13 * keep;
                half n1 = SCFbm(foot.xz * 0.16), n2 = SCFbm(foot.xz * 0.9 + 11);
                half3 c = _Color.rgb; c = lerp(c, c * half3(1.24, 1.06, 0.72), smoothstep(0.5, 0.75, n1) * 0.75); c = lerp(c, c * half3(0.66, 0.82, 0.7), smoothstep(0.52, 0.72, n2) * 0.7);
                c *= v.c.r * (h > 0.001 ? 1.28 : 0.72);
                half g = dot(c, half3(0.3, 0.55, 0.15));
                c = lerp(c, lerp(c * 0.62, team * (0.08 + 1.75 * g), _SCTeamTint * 0.74), wet);
                o.c = c; o.wet = wet * step(0.001, h); o.ws = ws; o.pos = TransformWorldToHClip(ws); return o;
            }
            half4 frag(V i) : SV_Target
            {
                Light l = SCSun(i.ws); half3 v = normalize(GetCameraPositionWS() - i.ws);
                half3 c = i.c * (l.color * (0.14 + 0.86 * saturate(l.direction.y)) * l.shadowAttenuation + SampleSH(half3(0, 1, 0)));
                c += i.c * half3(1.2, 1.15, 0.4) * pow(saturate(dot(-v, l.direction)), 4) * 0.5 * l.shadowAttenuation;
                c += i.wet * pow(saturate(dot(half3(0, 1, 0), normalize(l.direction + v))), 30) * 0.5 * l.shadowAttenuation;
                return half4(c, 1);
            }
            ENDHLSL }
    }
}
