Shader "SplashClash/Bubble"
{
    // Transparent shell: spawn protection, soaked bubble and the dome of water in big bursts.
    Properties { _Color ("Colour", Color) = (0.5,0.9,1,0.5) _Fill ("Fill", Range(0,1)) = 0.1 _Break ("Break up", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass { Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "SCCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Color; half _Fill; half _Break;
            CBUFFER_END
            struct A { float4 pos : POSITION; float3 n : NORMAL; };
            struct V { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; float3 os : TEXCOORD2; };
            V vert(A v)
            {
                V o; float3 p = v.pos.xyz;
                p += v.n * (SCNoise(p.xz * 3 + _Time.y * 3) - 0.5) * (0.06 + 0.25 * _Break);
                o.ws = TransformObjectToWorld(p); o.pos = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(v.n); o.os = v.pos.xyz; return o;
            }
            half4 frag(V i) : SV_Target
            {
                half3 n = normalize(i.n), v = normalize(GetCameraPositionWS() - i.ws);
                half f = pow(1 - saturate(dot(n, v)), 2.2);
                Light l = GetMainLight();
                half spec = pow(saturate(dot(n, normalize(l.direction + v))), 90);
                half holes = _Break > 0 ? smoothstep(_Break - 0.15, _Break + 0.1, SCNoise(i.os.xy * 6 + i.os.z * 6)) : 1;
                half a = saturate(_Fill + f * 0.9 + (_Break > 0 ? 0.25 * smoothstep(0.55, 0.8, SCNoise(i.os.xz * 9 + i.os.y * 11)) : 0)) * _Color.a * holes + spec * holes * _Color.a;
                half3 sky = SCSky(reflect(-v, n));
                return half4(lerp(_Color.rgb * (0.75 + 0.4 * f), sky, 0.25 + 0.4 * f) + spec, saturate(a));
            }
            ENDHLSL }
    }
}
