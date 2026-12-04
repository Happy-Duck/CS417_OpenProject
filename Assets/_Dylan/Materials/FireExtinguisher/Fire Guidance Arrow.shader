Shader "Dylan/Fire Guidance Arrow"
{
    Properties
    {
        [NoScaleOffset] _Arrow ("Arrow", 2D) = "white" {}
        _Color ("Color", Color) = (1, 0.85, 0.08, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "DisableBatching" = "True"
        }

        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Off
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Arrow);
            SAMPLER(sampler_Arrow);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 handleWS = TransformObjectToWorld(float3(0.0, 0.0, 0.0));
                #if defined(USING_STEREO_MATRICES)
                    float3 viewerWS = (unity_StereoWorldSpaceCameraPos[0] + unity_StereoWorldSpaceCameraPos[1]) * 0.5;
                #else
                    float3 viewerWS = GetCameraPositionWS();
                #endif
                float3 towardViewer = viewerWS - handleWS;
                float3 rightWS = float3(-towardViewer.z, 0.0, towardViewer.x);
                rightWS = dot(rightWS, rightWS) > 0.000001 ? normalize(rightWS) : float3(1.0, 0.0, 0.0);
                float bob = 0.01 * sin(_Time.y * TWO_PI * 0.6);
                float3 positionWS = handleWS + rightWS * (0.12 * input.positionOS.x);
                positionWS.y += 0.20 + 0.30 * input.positionOS.y + bob;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float scroll = input.uv.y * 2.0 + _Time.y;
                float2 iconCenter = float2(44.0, 32.0) / 64.0;
                float2 iconWindow = float2(40.0, 32.0) / 64.0;
                float2 arrowUV = iconCenter + float2(0.5 - frac(scroll), input.uv.x - 0.5) * iconWindow;
                float2 continuousUV = float2(-scroll, input.uv.x) * iconWindow;
                half mask = SAMPLE_TEXTURE2D_GRAD(_Arrow, sampler_Arrow, arrowUV, ddx(continuousUV), ddy(continuousUV)).a;
                half fade = smoothstep(0.0, 0.13, min(input.uv.y, 1.0 - input.uv.y));
                return half4(_Color.rgb, _Color.a * mask * fade);
            }
            ENDHLSL
        }
    }
}
