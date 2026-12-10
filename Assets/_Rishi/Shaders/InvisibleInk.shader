// Invisible ink for treasure maps: the ink only shows when the surface is viewed at a steep (grazing)
// angle. Look straight down at the map and the X disappears; tilt it and the X appears.
// Optional blacklight mode: instead of the viewer, the ink depends on the angle to a lantern's beam
// (set globally by the BlacklightLantern script).
Shader "Rishi/Invisible Ink"
{
	Properties
	{
		_BaseMap ("Ink", 2D) = "white" {}
		_Color ("Color", Color) = (0.75, 0.05, 0.05, 1)
		_RevealAngle ("Reveal below this angle from the surface (deg)", Range(1, 70)) = 28
		_Softness ("Fade width (deg)", Range(1, 30)) = 7
		[Toggle(_BLACKLIGHT)] _Blacklight ("Blacklight mode", Float) = 0
		_BlacklightCone ("Blacklight cone (deg)", Range(5, 60)) = 22
	}
	SubShader
	{
		Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
		Pass
		{
			Name "InvisibleInk"
			Blend SrcAlpha OneMinusSrcAlpha
			ZWrite Off
			Cull Off

			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_instancing
			#pragma shader_feature_local _BLACKLIGHT
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			struct Attributes
			{
				float4 positionOS : POSITION;
				float3 normalOS : NORMAL;
				float2 uv : TEXCOORD0;
				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct Varyings
			{
				float4 positionCS : SV_POSITION;
				float2 uv : TEXCOORD0;
				float3 normalWS : TEXCOORD1;
				float3 positionWS : TEXCOORD2;
				UNITY_VERTEX_OUTPUT_STEREO
			};

			TEXTURE2D(_BaseMap);
			SAMPLER(sampler_BaseMap);

			CBUFFER_START(UnityPerMaterial)
				float4 _BaseMap_ST;
				float4 _Color;
				float _RevealAngle;
				float _Softness;
				float _BlacklightCone;
			CBUFFER_END

			// set by BlacklightLantern
			float4 _BlacklightPos;
			float4 _BlacklightDir;

			Varyings vert(Attributes input)
			{
				Varyings o;
				UNITY_SETUP_INSTANCE_ID(input);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
				VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
				o.positionCS = p.positionCS;
				o.positionWS = p.positionWS;
				o.normalWS = TransformObjectToWorldNormal(input.normalOS);
				o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
				return o;
			}

			half4 frag(Varyings i) : SV_Target
			{
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
				// shape comes from the texture's alpha (works for an X texture or a font atlas)
				half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
				half4 ink = half4(_Color.rgb, tex.a * _Color.a);
				float reveal;
			#if defined(_BLACKLIGHT)
				// lit only inside the lantern's cone
				float3 toPixel = normalize(i.positionWS - _BlacklightPos.xyz);
				float angle = degrees(acos(saturate(dot(toPixel, normalize(_BlacklightDir.xyz)))));
				reveal = (1.0 - smoothstep(_BlacklightCone - 5.0, _BlacklightCone + 5.0, angle)) * _BlacklightPos.w;
			#else
				// angle between the view ray and the map surface: 90 = straight on, 0 = edge on
				float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
				float3 n = normalize(i.normalWS);
				float fromSurface = degrees(asin(saturate(abs(dot(n, v)))));
				reveal = 1.0 - smoothstep(_RevealAngle - _Softness, _RevealAngle + _Softness, fromSurface);
			#endif
				ink.a *= reveal;
				return ink;
			}
			ENDHLSL
		}
	}
}
