// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

Shader "Hidden/Zetori/ZFX Effect Patch"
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
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-485" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Patch"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            Cull Front
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex PatchVertex
            #pragma fragment PatchFragment
            #pragma multi_compile _ ZFX_EFFECT_STEREO
            #pragma multi_compile_local EFFECT_SNOWPATCH EFFECT_WETPATCH EFFECT_LAVAPATCH EFFECT_SNOWPRINT
            #include "ZfxEffect.hlsl"

            struct PatchVaryings
            {
                float4 positionCS : SV_POSITION;
                nointerpolation float4 color : COLOR;
                float3 world : TEXCOORD0;
                nointerpolation float4 centerSize : TEXCOORD1;
                nointerpolation float3 axis : TEXCOORD2;
                nointerpolation float2 ageSeed : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            PatchVaryings PatchVertex(EffectAttributes input)
            {
                PatchVaryings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.world = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.world);
                output.color = float4(FastSRGBToLinear(input.color.rgb), input.color.a);
                output.centerSize = float4(TransformObjectToWorld(input.centerSize.xyz), length(TransformObjectToWorldDir(float3(input.centerSize.w, 0, 0), false)) * 0.5);
                output.axis = normalize(TransformObjectToWorldDir(input.velocity, false) + float3(0, 1e-6, 0));
                output.ageSeed = saturate(input.uvAgeSeed.zw);
                return output;
            }

            float4 PatchFragment(PatchVaryings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                if (_ZfxEffectReadsDepth < 0.5) discard;
                float3 seen = EffectSeen(input.positionCS, input.world);
                float3 away = (seen - input.centerSize.xyz) / input.centerSize.w;
                float above = dot(away, input.axis);
                float3 flat_ = away - input.axis * above;
                float reach = length(flat_);
                clip(1.0 - reach);
                clip(0.3 - abs(above));
                float3 side = normalize(cross(input.axis, abs(input.axis.y) > 0.9 ? float3(1, 0, 0) : float3(0, 1, 0)));
                float2 at = float2(dot(flat_, side), dot(flat_, cross(input.axis, side)));
                float seed = input.ageSeed.y * 40.0;
                float2 heading = at / max(reach, 1e-3);
                float spokes = EffectNoise(float3(heading * 3.6 + 9.0, seed));
                float blots = EffectNoise(float3(at * 7.0, seed)) * 0.6 + EffectNoise(float3(at * 17.0, seed + 3.0)) * 0.4;
                float edge = 0.34 + spokes * 0.5 + (blots - 0.5) * 0.5;
                float body = smoothstep(edge, edge - 0.14, reach);
                float specks = smoothstep(0.7, 0.76, blots) * saturate(1.2 - reach * 1.2);
                float cover = saturate(max(body, specks));
                float age = input.ageSeed.x;
                float3 normal = normalize(cross(ddy(seen), ddx(seen)) + 1e-9);
                #if defined(EFFECT_SNOWPRINT)
                float turn = input.ageSeed.y * 6.28318;
                float2 palm = float2(at.x * cos(turn) - at.y * sin(turn), at.x * sin(turn) + at.y * cos(turn)) * float2(1.0, 1.35);
                float ragged = length(palm) + (blots - 0.5) * 0.4;
                float deep = pow(saturate(1.0 - input.ageSeed.x), 0.6) * saturate(input.ageSeed.x * 200.0) * input.color.a;
                float slope = smoothstep(0.32, 0.5, ragged) * smoothstep(0.68, 0.5, ragged);
                float outer = smoothstep(0.52, 0.64, ragged) * smoothstep(0.95, 0.68, ragged);
                float hollow = smoothstep(0.62, 0.36, ragged);
                float2 outward = at / max(reach, 1e-3);
                float3 inward = -(side * outward.x + cross(input.axis, side) * outward.y);
                float toward = dot(inward, _ZfxEffectSun.xyz);
                float shade = saturate(hollow * 0.3 + slope * saturate(0.35 - toward) * 0.55) * deep;
                float3 lift = _ZfxEffectSunColor.rgb * saturate(toward) * slope * 0.16 + (_ZfxEffectSkyColor.rgb + _ZfxEffectSunColor.rgb) * 0.018 * outer;
                return float4(lift * deep * _EffectGlow, shade);
                #elif defined(EFFECT_SNOWPATCH)
                float left = smoothstep(age * 1.05, age * 1.05 + 0.16, blots * 0.55 + (1.0 - reach) * 0.6);
                float alpha = cover * left * input.color.a;
                float3 light = EffectAmbient(input.axis) * (0.95 + 0.3 * blots) + _ZfxEffectSunColor.rgb * saturate(dot(input.axis, _ZfxEffectSun.xyz) * 0.8 + 0.2);
                return float4(input.color.rgb * light * _EffectGlow * alpha, alpha);
                #elif defined(EFFECT_WETPATCH)
                float dry = saturate((1.0 - age) * 1.6);
                float alpha = cover * dry * input.color.a;
                float3 view = normalize(GetCameraPositionWS() - seen);
                float shine = pow(saturate(dot(reflect(-view, normalize(input.axis + (blots - 0.5) * 0.25)), _ZfxEffectSun.xyz)), 40.0) * 1.2;
                float mirror = pow(1.0 - saturate(dot(view, input.axis)), 4.0) * 0.5;
                return float4((_ZfxEffectSunColor.rgb * shine + _ZfxEffectSkyColor.rgb * mirror) * alpha, alpha * 0.45);
                #else
                float cool = saturate(age * 1.25);
                float heat = saturate(1.15 - cool * 1.25 - blots * (0.3 + cool)) * cover;
                float fade = saturate((1.0 - age) * 3.0);
                float alpha = cover * fade * input.color.a;
                float3 rock = float3(0.05, 0.035, 0.03) * EffectAmbient(input.axis);
                return float4((rock + EffectLava(heat * 0.95, input.color.rgb) * _EffectGlow) * alpha, alpha);
                #endif
            }
            ENDHLSL
        }
    }
}
