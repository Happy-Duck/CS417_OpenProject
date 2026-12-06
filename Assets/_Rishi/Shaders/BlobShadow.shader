// Soft round contact shadow drawn under trees, bushes and rocks (GPU instanced by IslandDecor).
// Real shadows only reach a few metres on Quest, so without this the vegetation looks pasted onto the grass.
// Multiply blending darkens whatever ground is underneath (1 = untouched), and fog fades it back to 1.
Shader "Rishi/Blob Shadow"
{
	Properties
	{
		_Strength ("Darkness", Range(0, 1)) = 0.3
		_Softness ("Soft edge (share of the radius)", Range(0.05, 1)) = 0.7
	}
	SubShader
	{
		Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
		Pass
		{
			Name "BlobShadow"
			Tags { "LightMode" = "UniversalForward" }
			Blend DstColor Zero
			ZWrite Off
			Offset -1, -1
			Cull Off

			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_instancing
			#pragma multi_compile_fog
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			CBUFFER_START(UnityPerMaterial)
				float _Strength;
				float _Softness;
			CBUFFER_END

			struct Attributes
			{
				float4 positionOS : POSITION;
				float2 uv : TEXCOORD0;
				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct Varyings
			{
				float4 positionCS : SV_POSITION;
				float2 disc : TEXCOORD0;
				float fog : TEXCOORD1;
				UNITY_VERTEX_OUTPUT_STEREO
			};

			Varyings vert(Attributes input)
			{
				Varyings o;
				UNITY_SETUP_INSTANCE_ID(input);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
				o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
				// -1..1 across the quad, so the edge of the disc is length 1
				o.disc = input.uv * 2.0 - 1.0;
				o.fog = ComputeFogFactor(o.positionCS.z);
				return o;
			}

			half4 frag(Varyings i) : SV_Target
			{
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
				float d = length(i.disc);
				float shade = (1.0 - smoothstep(1.0 - _Softness, 1.0, d)) * _Strength;
				half3 col = 1.0 - shade;
				col = MixFogColor(col, half3(1, 1, 1), i.fog);
				return half4(col, 1);
			}
			ENDHLSL
		}
	}
}
