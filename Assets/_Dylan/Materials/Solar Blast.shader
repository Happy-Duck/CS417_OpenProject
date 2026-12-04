Shader "Dylan/Solar Blast"
{
    Properties
    {
        _EdgeColor ("Orange Glow", Color) = (1, 0.38, 0.035, 0.9)
        _CoreColor ("Golden Center", Color) = (1, 0.84, 0.3, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 4.5 PROCEDURAL_INSTANCING_ON
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma instancing_options procedural:ParticleInstancingSetup
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct SolarBlastInstanceData
            {
                float3x4 transform;
                float age;
            };

            #define UNITY_PARTICLE_INSTANCE_DATA SolarBlastInstanceData
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ParticlesInstancing.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _EdgeColor;
                half4 _CoreColor;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 uvAndAge : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 discUV : TEXCOORD0;
                float age : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS);
                float2 discUV = (input.uvAndAge.xy - float2(0.5, 0.84375)) / 0.15625;
                output.discUV = dot(discUV, discUV) < 0.01 ? float2(0, 0) : discUV;
                #if defined(UNITY_PARTICLE_INSTANCING_ENABLED)
                    output.age = unity_ParticleInstanceData[unity_InstanceID].age;
                #else
                    output.age = input.uvAndAge.z;
                #endif
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float radialUV = length(input.discUV);
                float bandDistance = abs(radialUV - lerp(0.125, 0.625, input.age));
                half glow = 1 - smoothstep(0, 0.085, bandDistance);
                half core = 1 - smoothstep(0, 0.035, bandDistance);
                half4 color = lerp(_EdgeColor, _CoreColor, core);
                color.a *= glow * (1 - smoothstep(0.5, 1, input.age));
                return color;
            }
            ENDHLSL
        }
    }
}
