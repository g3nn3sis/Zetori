// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

Shader "Hidden/Zetori/ZFX Fire"
{
    Properties
    {
        [NoScaleOffset] _FireVolume ("Volume", 3D) = "black" {}
        [NoScaleOffset] _FireDetail ("Detail", 3D) = "gray" {}
        _FireTiles ("Tiles", Vector) = (8, 8, 64, 30)
        _FireRise ("Rise", Float) = 0.04
        _FireState ("State", Vector) = (1, 0, 1, 1)
        _FireTint ("Tint", Color) = (1, 1, 1, 0)
        _FireSteps ("Steps", Float) = 36
        _FireLean ("Lean", Vector) = (0, 0, 0, 0)
        [Enum(UnityEngine.Rendering.CullMode)] _FireCull ("Cull", Float) = 2
        [Enum(UnityEngine.Rendering.CompareFunction)] _FireTest ("Test", Float) = 4
        [HideInInspector] _ZfxUnseen ("Unseen", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Fire"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            Cull [_FireCull]
            ZWrite Off
            ZTest [_FireTest]

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex FireVertex
            #pragma fragment FireFragment
            #pragma multi_compile _ ZFX_EFFECT_STEREO
            #include "ZfxEffect.hlsl"

            TEXTURE3D(_FireVolume);
            TEXTURE3D(_FireDetail);
            float4 _FireTiles;
            float4 _FireState;
            float4 _FireTint;
            float _FireRise;
            float _FireSteps;
            float4 _FireLean;

            static const float FireReach = 0.43;
            static const float FireSway = 0.08;
            static const float FireLeap = 1.5;
            static const float2 FireInset = float2(0.5 / 48.0, 47.5 / 48.0);

            struct FireAttributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct FireVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            FireVaryings FireVertex(FireAttributes input)
            {
                FireVaryings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.world = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.world);
                return output;
            }

            float FireFrame(float3 place, float frame)
            {
                float2 tiles = _FireTiles.xy;
                float2 tile = float2(fmod(frame, tiles.x), floor(frame / tiles.x));
                float2 across = (tile + clamp(place.xz, FireInset.x, FireInset.y)) / tiles;
                return SAMPLE_TEXTURE3D_LOD(_FireVolume, sampler_LinearClamp, float3(across, place.y), 0).r;
            }

            float FireHeat(float3 place, float time)
            {
                float count = _FireTiles.z;
                float at = frac(time / count) * count;
                float first = floor(at);
                float share = at - first;
                float next = first + 1.0 >= count ? 0.0 : first + 1.0;
                float3 rise = float3(0.0, _FireRise, 0.0);
                return lerp(FireFrame(place - rise * share, first), FireFrame(place + rise * (1.0 - share), next), share);
            }

            float2 FireRound(float2 from, float2 along, float radius)
            {
                float a = max(dot(along, along), 1e-6);
                float b = dot(from, along);
                float inside = b * b - a * (dot(from, from) - radius * radius);
                clip(inside);
                float half_ = sqrt(max(inside, 0.0));
                return float2(-b - half_, -b + half_) / a;
            }

            float3 FireGlow(float warmth)
            {
                return float3(warmth * 2.6, pow(max(warmth - 0.18, 0.0), 1.35) * 2.3, pow(max(warmth - 0.52, 0.0), 1.7) * 2.2);
            }

            float4 FireFragment(FireVaryings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 eye = GetCameraPositionWS();
                float3 toward = normalize(input.world - eye);
                float3 origin = TransformWorldToObject(eye);
                float3 ray = mul((float3x3)GetWorldToObjectMatrix(), toward);
                float stage = _FireState.x;
                float tall = lerp(0.3, 1.0, stage);
                float wide = lerp(0.5, 1.0, saturate(stage * 1.6));
                float3 low = (float3(-0.5, 0.0, -0.5) - origin) / ray;
                float3 high = (float3(0.5, tall, 0.5) - origin) / ray;
                float3 enter = min(low, high);
                float3 leave = max(low, high);
                float start = max(max(enter.x, enter.y), max(enter.z, 0.0));
                float stop = min(leave.x, min(leave.y, leave.z));
                float2 round = FireRound(origin.xz, ray.xz, FireReach * wide + FireSway + length(_FireLean.xz));
                start = max(start, round.x);
                stop = min(stop, round.y);
                if (_ZfxEffectReadsDepth > 0.5)
                {
                    float forward = max(dot(toward, -UNITY_MATRIX_V[2].xyz), 1e-3);
                    stop = min(stop, EffectSceneDistance(input.positionCS) / forward);
                }
                clip(stop - start);

                float time = _Time.y * _FireTiles.w * _FireState.w + _FireState.y * _FireTiles.z;
                int steps = (int)_FireSteps;
                float across = length(ray * (stop - start));
                float slice = across / steps;
                float dither = frac(52.9829189 * frac(dot(input.positionCS.xy, float2(0.06711056, 0.00583715))));
                float sway = sin(_Time.y * 1.3 + _FireState.y * 40.0) * 0.05 + sin(_Time.y * 2.9 + _FireState.y * 17.0) * 0.025;
                float3 light = 0.0;
                float soot = 0.0;
                float stride = (stop - start) / steps;
                float at = start + stride * dither;
                for (int i = 0; i < steps && at < stop; i++)
                {
                    float3 place = origin + ray * at;
                    float up = place.y / tall;
                    at += stride * FireLeap;
                    place.xz -= (float2(sway, 0.0) + _FireLean.xz) * up * up;
                    if (dot(place.xz, place.xz) > 0.25 * wide * wide) continue;
                    float3 grain = float3(place.x, place.y * 0.8, place.z) * 3.2 - float3(0.0, _Time.y * _FireState.w * 1.35, _FireState.y * 7.0);
                    float3 rough = SAMPLE_TEXTURE3D_LOD(_FireDetail, sampler_LinearRepeat, grain, 0).rgb;
                    float2 bend = rough.xy - 0.5;
                    float fine = rough.z;
                    place.xz += bend * (0.03 + 0.09 * up);
                    float heat = FireHeat(float3(place.x / wide + 0.5, up, place.z / wide + 0.5), time);
                    heat = saturate(heat * heat * 1.2);
                    heat = saturate(heat - fine * fine * (0.06 + 0.42 * up) * saturate(1.2 - heat) - (1.0 - stage) * 0.08);
                    if (heat <= 0.0) continue;
                    at -= stride * (FireLeap - 1.0);
                    float glow = heat * smoothstep(0.0, 0.05, up);
                    light += FireGlow(saturate(0.27 + 0.58 * heat - 0.2 * up)) * glow * slice;
                    soot += glow * slice;
                }
                light = 1.0 - exp(-light * 6.4 * _FireState.z);
                float3 tinted = max(light.r, max(light.g, light.b)) * _FireTint.rgb + light.b * 0.6;
                light = lerp(light, tinted, _FireTint.a);
                return float4(light, 1.0 - exp(-soot * 5.0));
            }
            ENDHLSL
        }
    }
}
