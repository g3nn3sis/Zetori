// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

Shader "Hidden/Zetori/ZFX Effect"
{
    Properties
    {
        [NoScaleOffset] _EffectSheet ("Sheet", 2D) = "white" {}
        _EffectTint ("Tint", Color) = (1, 1, 1, 1)
        _EffectFrames ("Frames", Vector) = (8, 8, 63, 0)
        _EffectGlow ("Glow", Float) = 1
        _EffectSoftness ("Softness", Float) = 0.1
        _EffectStrength ("Strength", Float) = 1
        [HideInInspector] _ZfxUnseen ("Unseen", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Effect"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex EffectVertex
            #pragma fragment EffectFragment
            #pragma multi_compile _ ZFX_EFFECT_STEREO
            #pragma multi_compile_local EFFECT_FLAME EFFECT_PUFF EFFECT_SPARK EFFECT_FLAKE EFFECT_STREAK EFFECT_BEAD
            #include "ZfxEffect.hlsl"

            float4 EffectFlame(EffectVaryings input, float fade)
            {
                float progress = frac(input.ageSeed.y + input.ageSeed.x * _EffectStrength);
                float2 uv = input.uv;
                uv.x = frac(input.ageSeed.y * 7.0) > 0.5 ? 1.0 - uv.x : uv.x;
                float heat = EffectSheet(uv, progress).r;
                heat = heat * heat * 1.9 * input.color.a * fade;
                float3 shade = EffectHot(heat, input.color.rgb) * _EffectGlow;
                return float4(shade, saturate(heat * 0.55));
            }

            float4 EffectPuff(EffectVaryings input, float fade)
            {
                float2 uv = input.uv;
                bool mirrored = frac(input.ageSeed.y * 7.0) > 0.5;
                uv.x = mirrored ? 1.0 - uv.x : uv.x;
                float4 cloud = EffectSheet(uv, lerp(input.ageSeed.y * 0.25, 1.0, input.ageSeed.x));
                float2 slope = (cloud.rg * 2.0 - 1.0) * float2(mirrored ? -1.0 : 1.0, 1.0);
                float3 right, up;
                EffectAxes(input.world, input.uv, right, up);
                float3 lean = right * slope.x + up * slope.y;
                float3 view = normalize(GetCameraPositionWS() - input.world);
                float sun = saturate(cloud.b * 0.8 + dot(lean, _ZfxEffectSun.xyz) * 0.55 + saturate(dot(-view, _ZfxEffectSun.xyz)) * (1.0 - cloud.a) * 0.6);
                float3 light = EffectAmbient(lean) * (0.7 + 0.8 * cloud.b) + _ZfxEffectSunColor.rgb * sun * 1.25;
                float alpha = saturate(cloud.a * input.color.a) * fade;
                return float4(input.color.rgb * light * _EffectGlow * alpha, alpha);
            }

            float4 EffectSpark(EffectVaryings input, float fade)
            {
                float2 at = input.uv * 2.0 - 1.0;
                float away = dot(at, at);
                float core = exp(-away * 14.0);
                float halo = saturate(1.0 - away) * saturate(1.0 - away) * 0.16;
                float flicker = 0.75 + 0.25 * sin((input.ageSeed.x * 40.0 + input.ageSeed.y * 60.0));
                float heat = (core * 1.6 + halo) * input.color.a * fade * flicker * _EffectStrength;
                return float4(EffectHot(heat, input.color.rgb) * _EffectGlow, saturate(core * input.color.a * fade * 0.5));
            }

            float4 EffectFlake(EffectVaryings input, float fade)
            {
                float2 at = input.uv * 2.0 - 1.0;
                float angle = atan2(at.y, at.x) + input.ageSeed.y * 6.28318;
                float arms = 0.78 + 0.1 * cos(angle * 5.0) + 0.12 * cos(angle * 3.0 + input.ageSeed.y * 9.0);
                float edge = saturate(1.0 - length(at) / arms);
                float shape = edge * edge * (3.0 - 2.0 * edge);
                float3 view = normalize(GetCameraPositionWS() - input.world);
                float glint = pow(saturate(sin(input.ageSeed.x * 90.0 * (0.4 + input.ageSeed.y) + input.ageSeed.y * 40.0)), 24.0);
                float through = 0.55 + 0.45 * saturate(dot(-view, _ZfxEffectSun.xyz));
                float3 light = EffectAmbient(float3(0, 0.4, 0)) * 1.7 + _ZfxEffectSunColor.rgb * (through + glint);
                float alpha = shape * input.color.a * fade * _EffectStrength;
                return float4(input.color.rgb * light * _EffectGlow * alpha, alpha);
            }

            float4 EffectStreak(EffectVaryings input, float fade)
            {
                float across = 1.0 - abs(input.uv.x * 2.0 - 1.0);
                float along = smoothstep(0.0, 0.35, input.uv.y) * smoothstep(1.0, 0.8, input.uv.y);
                float width = max(fwidth(input.uv.x) * 2.0, 1e-4);
                float line_ = saturate(across / max(width, 0.55));
                float thin = saturate(0.55 / width);
                float3 view = normalize(GetCameraPositionWS() - input.world);
                float forward = pow(saturate(dot(-view, _ZfxEffectSun.xyz)), 6.0);
                float3 light = _ZfxEffectSkyColor.rgb * 1.15 + _ZfxEffectSunColor.rgb * (0.12 + forward * 0.8);
                float alpha = line_ * along * lerp(0.45, 1.0, thin) * input.color.a * fade * _EffectStrength;
                return float4(input.color.rgb * light * _EffectGlow * alpha, alpha * 0.6);
            }

            float4 EffectBead(EffectVaryings input, float fade)
            {
                float2 at = input.uv * 2.0 - 1.0;
                float away = dot(at, at);
                clip(1.0 - away);
                float3 right, up;
                EffectAxes(input.world, input.uv, right, up);
                float3 view = normalize(GetCameraPositionWS() - input.world);
                float3 normal = normalize(right * at.x + up * at.y + view * sqrt(1.0 - away));
                float3 mirror = reflect(-view, normal);
                float shine = pow(saturate(dot(mirror, _ZfxEffectSun.xyz)), 40.0) * 2.0 + pow(saturate(dot(normal, normalize(up + view))), 30.0) * 0.5;
                float edge = pow(1.0 - saturate(dot(normal, view)), 2.0);
                float alpha = saturate((1.0 - away) * 4.0) * input.color.a * fade;
                float body = 0.3 + 0.5 * edge;
                float3 light = EffectAmbient(normal) * 1.1 + _ZfxEffectSunColor.rgb * (0.35 + 0.4 * saturate(dot(-normal, _ZfxEffectSun.xyz)));
                float3 color = input.color.rgb * light * body + (_ZfxEffectSunColor.rgb + _ZfxEffectSkyColor.rgb) * shine;
                return float4(color * _EffectGlow * alpha, alpha * body);
            }

            float4 EffectFragment(EffectVaryings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float fade = EffectFade(input.positionCS);
                input.color *= _EffectTint;
                #if defined(EFFECT_FLAME)
                return EffectFlame(input, fade);
                #elif defined(EFFECT_PUFF)
                return EffectPuff(input, fade);
                #elif defined(EFFECT_SPARK)
                return EffectSpark(input, fade);
                #elif defined(EFFECT_FLAKE)
                return EffectFlake(input, fade);
                #elif defined(EFFECT_BEAD)
                return EffectBead(input, fade);
                #else
                return EffectStreak(input, fade);
                #endif
            }
            ENDHLSL
        }
    }
}
