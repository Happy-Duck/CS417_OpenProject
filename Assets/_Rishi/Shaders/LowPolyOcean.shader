// Stylized low-poly ocean for a big, looping sea.
// - Waves are sums of sines in WORLD space, so they never stretch when the mesh follows the player.
//   OceanSurface.HeightAt() mirrors this exact formula for floating objects.
// - Faceted look: the normal comes from screen-space derivatives (one normal per triangle).
// - Turquoise shallows fade into deep blue using the depth texture; a foam band appears only where
//   the water meets land, broken up by world-space noise.
//   The foam marks anything in the depth texture just behind the surface, so seaweed (Materials/Seaweed.mat)
//   draws at queue 2980, after URP's depth copy and before this sea, so it isn't outlined in foam.
// - Fades into a horizon color far away so the edge of the sea melts into the sky.
Shader "Rishi/Low Poly Ocean"
{
	Properties
	{
		_ShallowColor ("Shallow color", Color) = (0.25, 0.78, 0.78, 0.55)
		_DeepColor ("Deep color", Color) = (0.07, 0.33, 0.55, 0.95)
		_DepthDistance ("Depth for full deep color (m)", Float) = 7
		_FoamColor ("Foam color", Color) = (0.95, 0.98, 1, 1)
		_FoamDistance ("Shore foam width (m)", Float) = 1.1
		_FoamNoiseScale ("Foam noise scale", Float) = 0.35
		_FoamSpeed ("Foam drift speed", Float) = 0.35
		_SpecColor2 ("Highlight color", Color) = (1, 0.97, 0.9, 1)
		_Gloss ("Highlight tightness", Float) = 90
		_SpecStrength ("Highlight strength", Float) = 0.8
		_HorizonStart ("Horizon blend start (m)", Float) = 450
		_HorizonEnd ("Horizon blend end (m)", Float) = 2400
	}
	SubShader
	{
		Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "RenderPipeline" = "UniversalPipeline" }
		Pass
		{
			Name "Ocean"
			Tags { "LightMode" = "UniversalForward" }
			Blend SrcAlpha OneMinusSrcAlpha
			ZWrite Off
			Cull Back

			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_instancing
			#pragma multi_compile_fog
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

			CBUFFER_START(UnityPerMaterial)
				float4 _ShallowColor;
				float4 _DeepColor;
				float _DepthDistance;
				float4 _FoamColor;
				float _FoamDistance;
				float _FoamNoiseScale;
				float _FoamSpeed;
				float4 _SpecColor2;
				float _Gloss;
				float _SpecStrength;
				float _HorizonStart;
				float _HorizonEnd;
			CBUFFER_END

			// set every frame by OceanSurface (keeps C# and GPU waves in lock step)
			float _OceanTime;
			float4 _OceanCenter;        // xyz = where the waves are centered (the player), w = fade start
			float4 _OceanFade;          // x = fade end
			float4 _OceanWave0;         // x,y = direction, z = wavenumber k (2pi / length), w = amplitude
			float4 _OceanWave1;
			float4 _OceanWave2;
			float4 _OceanSpeeds;        // angular speed of each wave
			float4 _OceanHorizonColor;  // what the far sea fades into (read off the skybox by OceanSurface)

			struct Attributes
			{
				float4 positionOS : POSITION;
				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct Varyings
			{
				float4 positionCS : SV_POSITION;
				float3 positionWS : TEXCOORD0;
				UNITY_VERTEX_OUTPUT_STEREO
			};

			float Wave(float4 w, float speed, float2 p)
			{
				return w.w * sin(dot(w.xy, p) * w.z + _OceanTime * speed);
			}

			float WaveHeight(float3 p)
			{
				float h = Wave(_OceanWave0, _OceanSpeeds.x, p.xz)
					+ Wave(_OceanWave1, _OceanSpeeds.y, p.xz)
					+ Wave(_OceanWave2, _OceanSpeeds.z, p.xz);
				float d = distance(p.xz, _OceanCenter.xz);
				float fade = 1.0 - saturate((d - _OceanCenter.w) / max(1.0, _OceanFade.x - _OceanCenter.w));
				return h * fade;
			}

			// cheap value noise, no texture needed
			float Hash(float2 p)
			{
				return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
			}

			float Noise(float2 p)
			{
				float2 i = floor(p);
				float2 f = frac(p);
				float2 u = f * f * (3.0 - 2.0 * f);
				return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), u.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), u.x), u.y);
			}

			Varyings vert(Attributes input)
			{
				Varyings o;
				UNITY_SETUP_INSTANCE_ID(input);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
				float3 ws = TransformObjectToWorld(input.positionOS.xyz);
				ws.y += WaveHeight(ws);
				o.positionWS = ws;
				o.positionCS = TransformWorldToHClip(ws);
				return o;
			}

			half4 frag(Varyings i) : SV_Target
			{
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

				// faceted normal (one per triangle)
				float3 n = normalize(cross(ddy(i.positionWS), ddx(i.positionWS)));
				if (n.y < 0) n = -n;
				float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));

				// how much water is between the surface and whatever is behind it
				float2 screenUV = GetNormalizedScreenSpaceUV(i.positionCS);
				float sceneEye = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
				float surfaceEye = LinearEyeDepth(i.positionCS.z, _ZBufferParams);
				float waterDepth = max(0.0, sceneEye - surfaceEye);

				float deep = saturate(waterDepth / _DepthDistance);
				float4 col = lerp(_ShallowColor, _DeepColor, deep);

				// simple faceted lighting
				Light sun = GetMainLight();
				float diffuse = saturate(dot(n, sun.direction)) * 0.45 + 0.55;
				float3 h = normalize(sun.direction + v);
				float spec = pow(saturate(dot(n, h)), _Gloss) * _SpecStrength;
				float fresnel = pow(1.0 - saturate(dot(n, v)), 4.0);
				col.rgb = col.rgb * diffuse * sun.color + _SpecColor2.rgb * spec * sun.color;
				col.rgb = lerp(col.rgb, _OceanHorizonColor.rgb, fresnel * 0.35);

				// foam hugging the shoreline, broken up by drifting noise
				float2 fp = i.positionWS.xz * _FoamNoiseScale;
				float noise = Noise(fp + _OceanTime * _FoamSpeed) * 0.6 + Noise(fp * 2.3 - _OceanTime * _FoamSpeed * 0.7) * 0.4;
				float band = 1.0 - saturate(waterDepth / _FoamDistance);
				float foam = step(1.0 - band, noise * 0.9 + 0.1) * step(0.001, band);
				col.rgb = lerp(col.rgb, _FoamColor.rgb, foam);
				col.a = max(col.a, foam);

				// far away the sea melts into the horizon
				float dist = distance(i.positionWS, _WorldSpaceCameraPos);
				float horizon = saturate((dist - _HorizonStart) / max(1.0, _HorizonEnd - _HorizonStart));
				col.rgb = lerp(col.rgb, _OceanHorizonColor.rgb, horizon);
				col.a = lerp(col.a, 1.0, horizon);

				// fog per pixel: the far skirt triangles are hundreds of meters wide, so per-vertex fog smears
				col.rgb = MixFog(col.rgb, ComputeFogFactor(TransformWorldToHClip(i.positionWS).z));
				return half4(col.rgb, col.a);
			}
			ENDHLSL
		}
	}
}
