// The spyglass lens: shows what the camera at the far end of the tube sees.
// Each pixel looks the picture up by the direction from the eye through it, not by its place on the lens, so the view
// sits at the horizon like real optics: the zoom is the same however close you hold it (the 60 degree field matches
// Spyglass's "60 / fov" zoom label), and looking in off-axis slides the dark field stop across, like a real eyepiece.
// The disc's own edge (dark rim) sits under the eyepiece lip, so the opening of the tube frames the picture.
Shader "Rishi/Spyglass Lens"
{
	Properties
	{
		[MainTexture] _BaseMap ("View (Spyglass sets it at runtime)", 2D) = "black" {}
		_Field ("Apparent field of view (degrees)", Range(20, 90)) = 60
		_Vignette ("Darkening toward the field stop", Range(0, 1)) = 0.4
		_Rim ("Dark rim (share of the radius)", Range(0, 0.3)) = 0.08
		_RimColor ("Rim colour", Color) = (0.02, 0.018, 0.015, 1)
	}
	SubShader
	{
		Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
		Pass
		{
			Name "SpyglassLens"
			Tags { "LightMode" = "UniversalForward" }
			Cull Back
			ZWrite On

			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_instancing
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			TEXTURE2D(_BaseMap);
			SAMPLER(sampler_BaseMap);

			CBUFFER_START(UnityPerMaterial)
				float _Field;
				float _Vignette;
				float _Rim;
				half4 _RimColor;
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
				float3 ray : TEXCOORD1;
				UNITY_VERTEX_OUTPUT_STEREO
			};

			Varyings vert(Attributes input)
			{
				Varyings o;
				UNITY_SETUP_INSTANCE_ID(input);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
				float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
				o.positionCS = TransformWorldToHClip(positionWS);
				// -1..1 across the quad, so the edge of the disc is length 1
				o.disc = input.uv * 2.0 - 1.0;
				// eye to this point in the lens's own axes (right, up, down the tube); per eye in stereo.
				// It is linear in position, so it interpolates exactly across the quad.
				float3 d = positionWS - GetCameraPositionWS();
				float3 right = normalize(UNITY_MATRIX_M._m00_m10_m20);
				float3 up = normalize(UNITY_MATRIX_M._m01_m11_m21);
				float3 along = normalize(UNITY_MATRIX_M._m02_m12_m22);
				o.ray = float3(dot(d, right), dot(d, up), dot(d, along));
				return o;
			}

			half4 frag(Varyings i) : SV_Target
			{
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
				float d = length(i.disc);
				clip(1.0 - d);
				// direction to place in the picture: the field stop (its edge) is _Field / 2 off the axis
				float2 p = (i.ray.xy / max(i.ray.z, 1e-5)) / tan(radians(_Field * 0.5));
				float f = length(p);
				half3 col = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, p * 0.5 + 0.5).rgb;
				col *= 1.0 - _Vignette * smoothstep(0.55, 1.0, f);
				float fa = fwidth(f);
				col *= 1.0 - smoothstep(1.0 - fa, 1.0 + fa, f);   // black past the field stop
				col *= step(0.0, i.ray.z);                        // never from behind
				float da = fwidth(d);
				col = lerp(col, _RimColor.rgb, smoothstep(1.0 - _Rim - da, 1.0 - _Rim + da, d));
				return half4(col, 1);
			}
			ENDHLSL
		}
	}
}
