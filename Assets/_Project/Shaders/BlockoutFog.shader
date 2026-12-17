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

            Cull Back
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
            TEXTURE2D(_SightMemTex);
            SAMPLER(sampler_SightMemTex);
            float4 _SightOrigin;
            float4 _SightMemRect;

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

            half4 Frag(Varyings input) : SV_Target
            {
                float2 delta = input.positionWS.xz - _SightOrigin.xy;
                float dist = length(delta);
                float angle = atan2(delta.y, delta.x);
                float rayU = angle * (0.5 / PI) + 0.5;
                float wall = SAMPLE_TEXTURE2D(_SightRays, sampler_SightRays, float2(rayU, 0.5)).r * _SightOrigin.z;
                float reach = min(wall, _SightOrigin.z);
                float visible = 1.0 - smoothstep(max(reach - 0.75, 0.0), reach, dist);

                float2 memUv = (input.positionWS.xz - _SightMemRect.xy) / max(_SightMemRect.zw, float2(1.0, 1.0));
                float remembered = SAMPLE_TEXTURE2D(_SightMemTex, sampler_SightMemTex, memUv).r;

                float shade = saturate(dot(normalize(input.normalWS), normalize(float3(0.35, 0.85, 0.25))));
                shade = lerp(0.55, 1, shade);
                half3 lit = _BaseColor.rgb * shade;
                half luma = dot(_BaseColor.rgb, half3(0.30, 0.59, 0.11));
                half3 grey = lerp(half3(luma, luma, luma), half3(0.58, 0.58, 0.60), 0.72) * 0.82;

                if (visible <= 0.001)
                {
                    if (remembered < 0.08)
                        clip(-1);
                    return half4(grey, 1);
                }

                if (remembered < 0.08)
                    return half4(lit, 1);

                return half4(lerp(lit, grey, 1.0 - visible), 1);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
