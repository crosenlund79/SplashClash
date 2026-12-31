Shader "SplashClash/Water"
{
    // Opaque glossy water for streams, slugs and balloon skins. Per-instance colour.
    Properties { _Color ("Colour", Color) = (0.4,0.8,1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" }
        Pass { Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "SCProps_Water.hlsl"
            #include "SCCommon.hlsl"
            struct A { float4 pos : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V vert(A v) { V o; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); o.ws = TransformObjectToWorld(v.pos.xyz); o.pos = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(v.n); return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half4 c = UNITY_ACCESS_INSTANCED_PROP(Props, _Color);
                half3 n = normalize(i.n), v = normalize(GetCameraPositionWS() - i.ws);
                Light l = GetMainLight();
                half f = pow(1 - saturate(dot(n, v)), 2.0);
                half nl = saturate(dot(n, l.direction) * 0.5 + 0.5);
                // Light glows through the far side, as in a real water balloon.
                half through = pow(saturate(dot(-n, l.direction) * 0.5 + 0.5), 2) * 0.35;
                half spec = pow(saturate(dot(n, normalize(l.direction + v))), 160) * 1.6;
                half3 col = c.rgb * (0.45 + 0.7 * nl + through) + f * (0.25 + 0.35 * c.rgb) + spec;
                return half4(col, 1);
            }
            ENDHLSL }

        Pass { Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0 Cull Back
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #include "SCProps_Water.hlsl"
            #include "SCShadowPasses.hlsl"
            ENDHLSL }
        Pass { Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            #include "SCProps_Water.hlsl"
            #include "SCShadowPasses.hlsl"
            ENDHLSL }
        Pass { Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthNormalsFrag
            #pragma multi_compile_instancing
            #include "SCProps_Water.hlsl"
            #include "SCShadowPasses.hlsl"
            ENDHLSL }
    }
}
