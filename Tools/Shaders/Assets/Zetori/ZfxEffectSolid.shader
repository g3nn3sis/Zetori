// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

Shader "Hidden/Zetori/ZFX Effect Solid"
{
    Properties
    {
        _BaseColor ("Color", Color) = (1, 1, 1, 1)
        _EffectTint ("Tint", Color) = (1, 1, 1, 1)
        _EffectGlow ("Glow", Float) = 1
        _EffectStrength ("Detail", Float) = 40
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" "RenderType" = "Opaque" }

        HLSLINCLUDE
        #pragma target 4.5
        #pragma vertex SolidVertex
        #pragma multi_compile_instancing
        #pragma multi_compile _ ZFX_EFFECT_STEREO
        #include "ZfxEffect.hlsl"

        CBUFFER_START(UnityPerMaterial)
        float4 _BaseColor;
        CBUFFER_END

        struct SolidAttributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float4 color : COLOR;
            float4 uvAgeSeed : TEXCOORD0;
            float4 centerSize : TEXCOORD1;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct SolidVaryings
        {
            float4 positionCS : SV_POSITION;
            float4 color : COLOR;
            float3 normal : TEXCOORD0;
            float3 world : TEXCOORD1;
            float3 own : TEXCOORD2;
            nointerpolation float2 ageSeed : TEXCOORD3;
            UNITY_VERTEX_OUTPUT_STEREO
        };

        SolidVaryings SolidVertex(SolidAttributes input)
        {
            SolidVaryings output;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            output.world = TransformObjectToWorld(input.positionOS.xyz);
            output.positionCS = TransformWorldToHClip(output.world);
            output.normal = TransformObjectToWorldNormal(input.normalOS);
            #if defined(EFFECT_LOOSE)
            output.own = (input.positionOS.xyz - input.centerSize.xyz) / max(input.centerSize.w, 1e-4) + input.uvAgeSeed.w * 9.0;
            output.ageSeed = saturate(input.uvAgeSeed.zw);
            output.color = float4(FastSRGBToLinear(input.color.rgb), input.color.a);
            #else
            output.own = input.positionOS.xyz * 9.0;
            output.ageSeed = float2(0.0, 0.5);
            output.color = _BaseColor;
            #endif
            return output;
        }
        ENDHLSL

        Pass
        {
            Name "Solid"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma fragment SolidFragment
            #pragma multi_compile_local EFFECT_SNOW EFFECT_STONE EFFECT_ICE EFFECT_MOLTEN EFFECT_ARC
            #pragma multi_compile_local _ EFFECT_LOOSE

            float3 SolidBumps(float3 own, float3 normal, float scale, float depth)
            {
                float3 p = own * scale;
                float here = EffectNoise(p) + EffectNoise(p * 2.7) * 0.5;
                float3 rise = float3(EffectNoise(p + float3(0.35, 0, 0)) + EffectNoise((p + float3(0.35, 0, 0)) * 2.7) * 0.5, EffectNoise(p + float3(0, 0.35, 0)) + EffectNoise((p + float3(0, 0.35, 0)) * 2.7) * 0.5, EffectNoise(p + float3(0, 0, 0.35)) + EffectNoise((p + float3(0, 0, 0.35)) * 2.7) * 0.5) - here;
                return normalize(normal - rise * depth);
            }

            float4 SolidFragment(SolidVaryings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 smooth_ = normalize(input.normal);
                float3 view = normalize(GetCameraPositionWS() - input.world);
                float3 sun = _ZfxEffectSun.xyz;
                float3 tint = input.color.rgb * _EffectTint.rgb;
                #if defined(EFFECT_ARC)
                float buzz = 0.75 + 0.5 * EffectNoise(float3(input.ageSeed.x * 40.0, input.ageSeed.y * 20.0, _Time.y * 30.0));
                float core = pow(saturate(dot(smooth_, view)), 1.5);
                float3 color = (tint * 0.6 + lerp(tint, 1.0, 0.8) * core) * buzz * (1.0 - input.ageSeed.x * 0.4) * input.color.a;
                #elif defined(EFFECT_SNOW)
                float3 normal = SolidBumps(input.own, smooth_, _EffectStrength * 0.25, 0.55);
                float wrap = saturate((dot(normal, sun) + 0.35) / 1.35);
                float hollow = 0.92 + 0.35 * EffectNoise(input.own * _EffectStrength * 0.22);
                float grain = EffectHash(floor(input.own * _EffectStrength * 3.0));
                float glint = pow(saturate(dot(reflect(-view, normalize(normal + (grain - 0.5) * 0.9)), sun)), 40.0) * step(0.93, grain) * 1.6;
                float3 light = EffectAmbient(normal) * hollow * float3(0.94, 0.98, 1.06) + _ZfxEffectSunColor.rgb * wrap;
                float3 color = tint * light + _ZfxEffectSunColor.rgb * glint;
                #elif defined(EFFECT_STONE)
                float3 normal = SolidBumps(input.own, smooth_, _EffectStrength * 0.2, 0.7);
                float stain = 0.7 + 0.5 * EffectNoise(input.own * _EffectStrength * 0.13);
                float3 color = tint * stain * (EffectAmbient(normal) + _ZfxEffectSunColor.rgb * saturate(dot(normal, sun)));
                #elif defined(EFFECT_ICE)
                float3 normal = SolidBumps(input.own, smooth_, _EffectStrength * 0.08, 0.35);
                float edge = pow(1.0 - saturate(dot(normal, view)), 3.0);
                float3 mirror = reflect(-view, normal);
                float shine = pow(saturate(dot(mirror, sun)), 50.0) * 2.0;
                float crack = smoothstep(0.62, 0.78, EffectNoise(input.own * _EffectStrength * 0.3)) * 0.35;
                float through = saturate(dot(-view, sun)) * 0.35;
                float3 light = EffectAmbient(normal) * 1.15 + _ZfxEffectSunColor.rgb * (0.45 + 0.45 * saturate(dot(normal, sun)) + through);
                float3 color = tint * light * (0.75 + crack) + EffectAmbient(mirror) * edge + _ZfxEffectSunColor.rgb * shine;
                #else
                float crust = EffectNoise(input.own * _EffectStrength * 0.12) * 0.65 + EffectNoise(input.own * _EffectStrength * 0.3) * 0.35;
                float cool = input.ageSeed.x * 0.75 + 0.18;
                float heat = saturate((1.05 - cool - crust) * 2.4 + 0.25 * (1.0 - input.ageSeed.x)) * input.color.a;
                float3 normal = SolidBumps(input.own, smooth_, _EffectStrength * 0.15, 0.6);
                float3 rock = float3(0.05, 0.035, 0.03) * (EffectAmbient(normal) + _ZfxEffectSunColor.rgb * saturate(dot(normal, sun)));
                float3 color = rock + EffectLava(heat * 0.95, tint);
                #endif
                return float4(color * _EffectGlow, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Depth"
            Tags { "LightMode" = "DepthOnly" }
            Cull Back
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma fragment SolidDepthFragment
            #pragma multi_compile_local _ EFFECT_LOOSE

            float SolidDepthFragment(SolidVaryings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }
}
