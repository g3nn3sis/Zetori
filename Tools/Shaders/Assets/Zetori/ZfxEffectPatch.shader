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

            float2 PrintMark(float packed)
            {
                float doubled = packed * 2.0;
                float right = step(1.0, doubled);
                return float2((doubled - right - 0.02) / 0.96 * 6.28318, right > 0.5 ? -1.0 : 1.0);
            }

            float PrintFinger(float2 at, float2 from, float2 to, float radius)
            {
                float2 along = to - from;
                return length(at - from - along * saturate(dot(at - from, along) / dot(along, along))) - radius;
            }

            float PrintJoin(float a, float b)
            {
                float blend = saturate(0.5 + 0.5 * (b - a) / 0.09);
                return lerp(b, a, blend) - 0.09 * blend * (1.0 - blend);
            }

            float PrintShape(float2 at)
            {
                float palm = length((at - float2(0.0, -0.2)) * float2(1.0, 1.08)) - 0.29;
                float first = PrintFinger(at, float2(0.12, 0.0), float2(0.17, 0.48), 0.115);
                float second = PrintFinger(at, float2(-0.14, 0.0), float2(-0.19, 0.44), 0.115);
                float thumb = PrintFinger(at, float2(0.22, -0.22), float2(0.47, 0.04), 0.085);
                return PrintJoin(PrintJoin(palm, thumb), PrintJoin(first, second));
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
                float2 mark = PrintMark(input.color.a);
                float2 fingers = float2(cos(mark.x), sin(mark.x));
                float2 across = float2(-fingers.y, fingers.x);
                float2 hand = float2(dot(at, across) * mark.y, dot(at, fingers));
                float ragged = (blots - 0.5) * 0.1;
                float inside = PrintShape(hand) + ragged;
                float2 rise = float2(PrintShape(hand + float2(0.03, 0.0)), PrintShape(hand + float2(0.0, 0.03))) + ragged - inside;
                float2 outward = across * (rise.x * mark.y) + fingers * rise.y;
                outward /= max(length(outward), 1e-4);
                float deep = pow(saturate(1.0 - input.ageSeed.x), 0.6) * saturate(input.ageSeed.x * 400.0);
                float hollow = smoothstep(0.02, -0.12, inside);
                float slope = smoothstep(0.07, -0.02, inside) * smoothstep(-0.17, -0.05, inside);
                float outer = smoothstep(0.02, 0.07, inside) * smoothstep(0.24, 0.09, inside);
                float toward = dot(-(side * outward.x + cross(input.axis, side) * outward.y), _ZfxEffectSun.xyz);
                float shade = saturate(hollow * 0.4 + slope * saturate(0.35 - toward) * 0.6) * deep;
                float3 lift = _ZfxEffectSunColor.rgb * saturate(toward) * slope * 0.16 + (_ZfxEffectSkyColor.rgb + _ZfxEffectSunColor.rgb) * 0.02 * outer;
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
