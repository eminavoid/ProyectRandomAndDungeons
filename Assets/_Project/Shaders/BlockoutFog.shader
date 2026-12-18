Shader "Dungeon/BlockoutFog"
{
    Properties
    {
        _BaseColor ("Color", Color) = (0.5, 0.5, 0.5, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END

            TEXTURE2D(_SightRays);
            SAMPLER(sampler_SightRays);
            TEXTURE2D(_LightRays);
            SAMPLER(sampler_LightRays);
            TEXTURE2D(_SightMemTex);
            SAMPLER(sampler_SightMemTex);
            float4 _SightOrigin;
            float4 _SightMemRect;
            float4 _Light0;
            float4 _Light1;
            float4 _Light2;
            float4 _Light3;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            float BandOf(float4 light, int index, float2 worldXZ)
            {
                if (light.w <= 0.01)
                    return 0;

                float2 delta = worldXZ - light.xy;
                float dist = length(delta);
                if (dist > light.w)
                    return 0;

                float angle = atan2(delta.y, delta.x);
                float rayU = angle * (0.5 / PI) + 0.5;
                float rayV = ((float)index + 0.5) / 4.0;
                float clear = SAMPLE_TEXTURE2D(_LightRays, sampler_LightRays, float2(rayU, rayV)).r * light.w;
                if (dist > clear + 0.05)
                    return 0;
                if (dist <= light.z)
                    return 2;
                return 1;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 delta = input.positionWS.xz - _SightOrigin.xy;
                float dist = length(delta);
                float angle = atan2(delta.y, delta.x);
                float rayU = angle * (0.5 / PI) + 0.5;
                float wall = SAMPLE_TEXTURE2D(_SightRays, sampler_SightRays, float2(rayU, 0.5)).r * _SightOrigin.z;
                float los = 1.0 - smoothstep(wall - 0.02, wall + 0.18, dist);
                float3 normalWS = normalize(input.normalWS);
                if (abs(normalWS.y) < 0.5 && los <= 0.001)
                    clip(-1);

                float2 worldXZ = input.positionWS.xz;
                float band = BandOf(_Light0, 0, worldXZ);
                band = max(band, BandOf(_Light1, 1, worldXZ));
                band = max(band, BandOf(_Light2, 2, worldXZ));
                band = max(band, BandOf(_Light3, 3, worldXZ));

                float effective = band;
                bool gray = false;
                if (band < 0.5)
                {
                    if (dist <= _SightOrigin.w)
                    {
                        effective = 1;
                        gray = true;
                    }
                    else
                        effective = 0;
                }
                else if (band < 1.5 && dist <= _SightOrigin.w)
                {
                    effective = 2;
                }

                float2 memUv = (input.positionWS.xz - _SightMemRect.xy) / max(_SightMemRect.zw, float2(1.0, 1.0));
                float remembered = SAMPLE_TEXTURE2D(_SightMemTex, sampler_SightMemTex, memUv).r;

                float shade = saturate(dot(normalize(input.normalWS), normalize(float3(0.35, 0.85, 0.25))));
                shade = lerp(0.55, 1, shade);
                half3 lit = _BaseColor.rgb * shade;
                half luma = dot(_BaseColor.rgb, half3(0.30, 0.59, 0.11));
                half3 grey = lerp(half3(luma, luma, luma), half3(0.58, 0.58, 0.60), 0.72) * 0.82;
                half3 dimmed = lit * 0.58;

                if (los <= 0.001 || effective < 0.5)
                {
                    if (remembered < 0.08)
                        clip(-1);
                    return half4(grey, 1);
                }

                if (gray)
                    return half4(grey * 1.15, 1);
                if (effective < 1.5)
                    return half4(dimmed, 1);
                return half4(lit, 1);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
