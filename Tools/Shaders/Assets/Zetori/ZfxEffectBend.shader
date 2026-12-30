// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

Shader "Hidden/Zetori/ZFX Effect Bend"
{
    Properties
    {
        [NoScaleOffset] _EffectSheet ("Sheet", 2D) = "white" {}
        _EffectTint ("Tint", Color) = (1, 1, 1, 1)
        _EffectFrames ("Frames", Vector) = (8, 4, 31, 0)
        _EffectGlow ("Glow", Float) = 1
        _EffectSoftness ("Softness", Float) = 0.05
        _EffectStrength ("Strength", Float) = 1
        _EffectLift ("Lift", Float) = 0
        _EffectPace ("Pace", Float) = 1
        _EffectAnchor ("Anchor", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "ZfxEffect.hlsl"

        TEXTURE2D_X(_ZfxEffectScene);

        static float BendShown = 1.0;

        float3 BendScene(float4 positionCS, float2 offset)
        {
            float2 uv = clamp(EffectScreenUv(positionCS) + offset, 0.001, 0.999);
            return SAMPLE_TEXTURE2D_X_LOD(_ZfxEffectScene, sampler_LinearClamp, uv, 0).rgb;
        }

        float2 BendOffset(float3 normal, float strength, float distance)
        {
            float3 view = mul((float3x3)UNITY_MATRIX_V, normal);
            return view.xy * float2(_ScreenSize.y * _ScreenSize.z, 1.0) * strength / max(distance, 0.35);
        }

        float4 BendWater(EffectVaryings input, float3 normal, float3 tint, float alpha, float thickness)
        {
            float3 view = normalize(GetCameraPositionWS() - input.world);
            float facing = saturate(dot(normal, view));
            float edge = pow(1.0 - facing, 4.0);
            float3 mirror = reflect(-view, normal);
            float3 sky = lerp(EffectAmbient(mirror), dot(EffectAmbient(mirror), 0.3333), 0.4) * 1.25;
            float shine = pow(saturate(dot(mirror, _ZfxEffectSun.xyz)), 90.0) * 2.5 + pow(saturate(dot(mirror, _ZfxEffectSun.xyz)), 14.0) * 0.25;
            float3 behind = BendScene(input.positionCS, BendOffset(normal, -0.10 * _EffectStrength, input.positionCS.w));
            float3 lit = EffectAmbient(normal) + EffectSunlight(input) * (0.35 + 0.4 * saturate(dot(normal, _ZfxEffectSun.xyz))) + EffectLamplight(input, normal);
            float gleam = pow(saturate(dot(mirror, normalize(input.lampFrom + 1e-4))), 24.0) * 1.5;
            float3 body = lerp(behind, tint * lit, saturate(0.06 + 0.28 * thickness));
            BendShown = (1.0 - saturate(0.06 + 0.28 * thickness)) * (1.0 - saturate(0.04 + 0.7 * edge));
            float3 color = lerp(body, sky, 0.04 + 0.7 * edge) + EffectSunlight(input) * shine + input.lampSun.rgb * gleam;
            return float4(color * _EffectGlow * alpha, alpha);
        }

        float4 BendCrown(EffectVaryings input, float fade)
        {
            float2 uv = input.uv;
            bool mirrored = input.ageSeed.y > 0.5;
            uv.x = mirrored ? 1.0 - uv.x : uv.x;
            float4 sheet = EffectSheet(uv, input.ageSeed.x);
            float2 slope = (sheet.rg * 2.0 - 1.0) * float2(mirrored ? -1.0 : 1.0, 1.0);
            float3 right, up;
            EffectAxes(input.world, input.uv, right, up);
            float3 toward = normalize(GetCameraPositionWS() - input.world);
            float3 normal = normalize(right * slope.x + up * slope.y + toward * sqrt(saturate(1.0 - dot(slope, slope)) + 0.02));
            float alpha = smoothstep(0.08, 0.6, sheet.a) * input.color.a * fade;
            return BendWater(input, normal, input.color.rgb, alpha, sheet.b);
        }

        float4 BendDroplet(EffectVaryings input, float fade)
        {
            float2 at = input.uv * 2.0 - 1.0;
            float away = dot(at, at);
            clip(1.0 - away);
            float3 right, up;
            EffectAxes(input.world, input.uv, right, up);
            float3 toward = normalize(GetCameraPositionWS() - input.world);
            float3 normal = normalize(right * at.x + up * at.y + toward * sqrt(1.0 - away));
            float alpha = saturate((1.0 - away) * 5.0) * input.color.a * fade;
            return BendWater(input, normal, input.color.rgb, alpha, 0.35 * (1.0 - away));
        }

        float4 BendRipple(EffectVaryings input, float fade)
        {
            float2 at = input.uv * 2.0 - 1.0;
            float away = length(at);
            float age = input.ageSeed.x;
            float front = lerp(0.12, 0.93, 1.0 - (1.0 - age) * (1.0 - age));
            float back = front - 0.42 * (0.35 + 0.65 * age);
            float ring = smoothstep(back, lerp(back, front, 0.7), away) * (1.0 - smoothstep(front - 0.05, front + 0.05, away));
            float calm = (1.0 - age) * (1.0 - age) * ring * saturate((1.0 - away) * 8.0);
            float wobble = (EffectNoise(float3(at * 3.0, input.ageSeed.y * 20.0)) - 0.5) * 0.05;
            float phase = (away + wobble - front) * 44.0;
            float slope = cos(phase) * calm * input.color.a;
            float2 outward = at / max(away, 1e-3);
            float3 right, up;
            EffectAxes(input.world, input.uv, right, up);
            float3 flat_ = float3(0, 1, 0);
            float3 normal = normalize(flat_ - (right * outward.x + up * outward.y) * slope * 0.55);
            float3 view = normalize(GetCameraPositionWS() - input.world);
            float3 mirror = reflect(-view, normal);
            float3 level = reflect(-view, flat_);
            float edge = pow(1.0 - saturate(dot(normal, view)), 3.0);
            float shine = pow(saturate(dot(mirror, _ZfxEffectSun.xyz)), 60.0) * 1.4;
            float3 behind = BendScene(input.positionCS, BendOffset(normal - flat_, 0.10 * _EffectStrength, input.positionCS.w));
            float3 change = (EffectAmbient(mirror) - EffectAmbient(level)) * (0.5 + edge) + EffectSunlight(input) * shine;
            float speck = EffectNoise(float3(at * 26.0, input.ageSeed.y * 31.0));
            float foam = saturate(speck * 1.7 - 0.75 - age * 0.9) * calm * 1.3 * input.color.a;
            float3 color = max(behind + change * calm, 0.0) * _EffectGlow;
            color = lerp(color, input.color.rgb * (_ZfxEffectSkyColor.rgb + EffectSunlight(input) * 0.6 + input.lampSun.rgb), foam);
            BendShown = 1.0 - foam;
            float alpha = saturate(calm * 6.0) * fade;
            return float4(color * alpha, alpha);
        }

        float4 BendHaze(EffectVaryings input, float fade)
        {
            float2 at = input.uv * 2.0 - 1.0;
            float shape = saturate(1.0 - dot(at, at));
            float3 place = input.world * float3(9.0, 5.0, 9.0) - float3(0, _Time.y * 7.0, 0);
            float2 wave = float2(EffectNoise(place), EffectNoise(place + 31.7)) - 0.5;
            float strength = shape * shape * input.color.a * fade;
            float3 behind = BendScene(input.positionCS, wave * strength * 0.03 * _EffectStrength / max(input.positionCS.w, 0.6));
            float alpha = saturate(strength * 6.0);
            return float4(behind * alpha, alpha);
        }

        float4 BendShock(EffectVaryings input, float fade)
        {
            float2 at = input.uv * 2.0 - 1.0;
            float away = length(at);
            float front = lerp(0.1, 0.9, 1.0 - pow(1.0 - input.ageSeed.x, 2.4));
            float ring = exp(-pow((away - front) * 9.0, 2.0)) * saturate((1.0 - away) * 6.0) * (1.0 - input.ageSeed.x) * input.color.a * fade;
            float2 push = at / max(away, 1e-3) * float2(_ScreenSize.y * _ScreenSize.z, 1.0);
            float3 behind = BendScene(input.positionCS, -push * ring * 0.05 * _EffectStrength / max(input.positionCS.w, 0.6));
            float alpha = saturate(ring * 8.0);
            return float4(behind * alpha, alpha);
        }

        float4 BendColor(EffectVaryings input)
        {
            float fade = EffectFade(input.positionCS);
            input.color *= _EffectTint;
            #if defined(EFFECT_CROWN)
            return BendCrown(input, fade);
            #elif defined(EFFECT_DROPLET)
            return BendDroplet(input, fade);
            #elif defined(EFFECT_RIPPLE)
            return BendRipple(input, fade);
            #elif defined(EFFECT_SHOCK)
            return BendShock(input, fade);
            #else
            return BendHaze(input, fade);
            #endif
        }

        float4 BendFragment(EffectVaryings input) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            float4 color = BendColor(input);
            return _ZfxEffectVeilScale > 1.0 ? color.a * (1.0 - BendShown) : color;
        }
        ENDHLSL

        Pass
        {
            Name "Bend"
            Tags { "LightMode" = "ZfxBend" }
            Blend One OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex EffectVertex
            #pragma fragment BendFragment
            #pragma multi_compile _ ZFX_EFFECT_STEREO
            #pragma multi_compile_local EFFECT_CROWN EFFECT_DROPLET EFFECT_RIPPLE EFFECT_HAZE EFFECT_SHOCK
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
            #pragma vertex EffectVertex
            #pragma fragment BendFragment
            #pragma multi_compile _ ZFX_EFFECT_STEREO
            #pragma multi_compile_local EFFECT_CROWN EFFECT_DROPLET EFFECT_RIPPLE EFFECT_HAZE EFFECT_SHOCK
            ENDHLSL
        }
    }
}
