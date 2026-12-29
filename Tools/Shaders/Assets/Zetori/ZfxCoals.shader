// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

Shader "Hidden/Zetori/ZFX Coals"
{
    Properties
    {
        _FireState ("State", Vector) = (1, 0, 1, 1)
        _FireTint ("Tint", Color) = (1, 1, 1, 0)
        [HideInInspector] _ZfxUnseen ("Unseen", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-480" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Coals"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            Cull Front
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex CoalVertex
            #pragma fragment CoalFragment
            #pragma multi_compile _ ZFX_EFFECT_STEREO
            #include "ZfxEffect.hlsl"

            float4 _FireState;
            float4 _FireTint;

            struct CoalAttributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct CoalVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CoalVaryings CoalVertex(CoalAttributes input)
            {
                CoalVaryings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.world = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.world);
                return output;
            }

            float4 CoalFragment(CoalVaryings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                if (_ZfxEffectReadsDepth < 0.5) discard;
                float3 seen = EffectSeen(input.positionCS, input.world);
                float3 own = TransformWorldToObject(seen);
                clip(0.5 - abs(own));
                float width = length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20));
                float away = length(own.xz) * 2.0;
                float height = saturate(own.y + 0.5);
                float close = saturate(1.0 - away * away * 1.7) * saturate(1.1 - height * 1.5);
                float3 grain = seen / max(width, 0.05) * 11.0;
                float breath = _Time.y * 0.35 * _FireState.w;
                float rough = EffectNoise(grain) * 0.6 + EffectNoise(grain * 2.3 + 5.0) * 0.4;
                float drift = EffectNoise(grain * 0.6 + float3(breath, -breath * 0.7, breath * 0.4) + _FireState.y * 19.0);
                float cracks = 1.0 - abs(EffectNoise(grain * 1.6 + 9.0) * 2.0 - 1.0);
                cracks = pow(saturate(cracks), 5.0);
                float pulse = 0.55 + 0.9 * drift;
                float heat = saturate(cracks * 0.95 * pulse + saturate(rough * drift * 2.2 - 0.62) * 0.7) * close * close * _FireState.x;
                float char_ = saturate(close * 1.6) * saturate(rough * 1.2) * 0.85 * _FireState.x;
                float3 warm = lerp(float3(1.0, 0.17, 0.02), _FireTint.rgb, _FireTint.a);
                float3 glow = EffectHot(heat * 1.05, warm) * _FireState.z;
                return float4(glow, saturate(char_ + heat * 0.4));
            }
            ENDHLSL
        }
    }
}
