// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

Shader "Hidden/Zetori/ZFX Effect Glow"
{
    Properties
    {
        _EffectTint ("Tint", Color) = (1, 1, 1, 1)
        _EffectGlow ("Glow", Float) = 1
        _EffectStrength ("Strength", Float) = 1
        [HideInInspector] _ZfxUnseen ("Unseen", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-490" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Glow"
            Tags { "LightMode" = "UniversalForward" }
            Blend DstColor One
            Cull Front
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex GlowVertex
            #pragma fragment GlowFragment
            #pragma multi_compile _ ZFX_EFFECT_STEREO
            #include "ZfxEffect.hlsl"

            struct GlowVaryings
            {
                float4 positionCS : SV_POSITION;
                nointerpolation float4 color : COLOR;
                float3 world : TEXCOORD0;
                nointerpolation float4 centerSize : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            GlowVaryings GlowVertex(EffectAttributes input)
            {
                GlowVaryings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.world = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.world);
                output.color = float4(FastSRGBToLinear(input.color.rgb), input.color.a);
                output.centerSize = float4(TransformObjectToWorld(input.centerSize.xyz), length(TransformObjectToWorldDir(float3(input.centerSize.w, 0, 0), false)) * 0.5);
                return output;
            }

            float4 GlowFragment(GlowVaryings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                if (_ZfxEffectReadsDepth < 0.5) discard;
                float3 eye = GetCameraPositionWS();
                float3 ray = input.world - eye;
                float forward = dot(ray, -UNITY_MATRIX_V[2].xyz);
                float3 seen = eye + ray * (EffectSceneDistance(input.positionCS) / max(forward, 1e-3));
                float3 away = input.centerSize.xyz - seen;
                float share = saturate(1.0 - dot(away, away) / (input.centerSize.w * input.centerSize.w));
                clip(share - 0.001);
                float3 normal = normalize(cross(ddy(seen), ddx(seen)) + 1e-9);
                normal = dot(normal, ray) > 0.0 ? -normal : normal;
                float facing = saturate(dot(normal, normalize(away)) * 0.4 + 0.6);
                float near = 1.0 / (1.0 + dot(away, away) * 2.0 / max(input.centerSize.w, 0.1));
                float3 light = input.color.rgb * _EffectTint.rgb * input.color.a * share * share * near * facing * _EffectStrength * _EffectGlow;
                float3 lit = max(_ZfxEffectSkyColor.rgb * 0.7 + _ZfxEffectGroundColor.rgb * 0.3 + _ZfxEffectSunColor.rgb * 0.6, 0.03);
                return float4(min(light * 0.9 / lit, 16.0), 0.0);
            }
            ENDHLSL
        }
    }
}
