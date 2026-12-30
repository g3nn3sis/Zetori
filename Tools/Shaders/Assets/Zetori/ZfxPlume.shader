// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

Shader "Hidden/Zetori/ZFX Plume"
{
    Properties
    {
        [NoScaleOffset] _EffectSheet ("Sheet", 2D) = "black" {}
        _EffectFrames ("Frames", Vector) = (8, 8, 64, 1)
        _PlumeRate ("Rate", Float) = 16
        _PlumeRise ("Rise", Float) = 0.02
        _EffectSoftness ("Softness", Float) = 0.3
        _FireState ("State", Vector) = (1, 0, 1, 1)
        _FireTint ("Tint", Color) = (1, 1, 1, 0)
        [HideInInspector] _ZfxUnseen ("Unseen", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "ZfxEffect.hlsl"

        float4 _FireState;
        float4 _FireTint;
        float _PlumeRate;
        float _PlumeRise;

        struct PlumeAttributes
        {
            float4 positionOS : POSITION;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct PlumeVaryings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
            float3 world : TEXCOORD1;
            float sun : TEXCOORD2;
            UNITY_VERTEX_OUTPUT_STEREO
        };

        PlumeVaryings PlumeVertex(PlumeAttributes input)
        {
            PlumeVaryings output;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            float3 base = TransformObjectToWorld(float3(0, 0, 0));
            float3 up = TransformObjectToWorldDir(float3(0, 1, 0), false);
            float width = length(TransformObjectToWorldDir(float3(1, 0, 0), false));
            float3 toward = GetCameraPositionWS() - base;
            float3 right = normalize(cross(up, toward) + 1e-5) * width;
            float lean = sin(_Time.y * 0.45 + _FireState.y * 30.0) * 0.16 + sin(_Time.y * 0.21 + _FireState.y * 11.0) * 0.12;
            float height = input.positionOS.y;
            output.world = base + up * height + right * (input.positionOS.x + lean * height * height);
            output.sun = EffectSunReach(output.world);
            output.positionCS = TransformWorldToHClip(output.world);
            output.uv = float2(input.positionOS.x + 0.5, height);
            return output;
        }

        float4 PlumeSheet(float2 uv, float time)
        {
            float count = _EffectFrames.x * _EffectFrames.y;
            float at = frac(time / count) * count;
            float share = frac(at);
            float4 now = EffectCell(uv - float2(0.0, _PlumeRise * share), floor(at));
            float4 later = EffectCell(uv + float2(0.0, _PlumeRise * (1.0 - share)), fmod(floor(at) + 1.0, count));
            return lerp(now, later, share);
        }

        float4 PlumeFragment(PlumeVaryings input) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            float2 uv = input.uv;
            float4 cloud = PlumeSheet(uv, _Time.y * _PlumeRate * _FireState.w + _FireState.y * 64.0);
            float2 slope = cloud.rg * 2.0 - 1.0;
            float3 right, up;
            EffectAxes(input.world, input.uv, right, up);
            float3 lean = right * slope.x + up * slope.y;
            float sun = saturate(cloud.b * 0.8 + dot(lean, _ZfxEffectSun.xyz) * 0.55);
            float3 light = EffectAmbient(lean) * (0.6 + 0.7 * cloud.b) + _ZfxEffectSunColor.rgb * (sun * input.sun);
            float3 warm = lerp(float3(1.0, 0.34, 0.07), _FireTint.rgb, _FireTint.a);
            light = light * 0.85 + warm * (exp(-uv.y * 5.5) * 0.85 * _FireState.z * saturate(0.75 - slope.y * 0.5));
            float ends = smoothstep(0.0, 0.1, uv.y) * smoothstep(1.0, 0.55, uv.y);
            float thin = lerp(1.0, 0.45, uv.y);
            float alpha = saturate(cloud.a * ends * thin * _FireState.x * 1.7) * EffectFade(input.positionCS);
            return float4(light * alpha, alpha);
        }
        ENDHLSL

        Pass
        {
            Name "Plume"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex PlumeVertex
            #pragma fragment PlumeFragment
            #pragma multi_compile _ ZFX_EFFECT_STEREO
            ENDHLSL
        }

        Pass
        {
            Name "Veil"
            Tags { "LightMode" = "ZfxVeil" }
            Blend Zero OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex PlumeVertex
            #pragma fragment PlumeFragment
            #pragma multi_compile _ ZFX_EFFECT_STEREO
            ENDHLSL
        }
    }
}
