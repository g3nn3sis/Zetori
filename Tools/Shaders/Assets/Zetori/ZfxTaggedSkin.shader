// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

Shader "Hidden/Zetori/ZFX Tagged Skin"
{
    Properties
    {
        _EffectTint ("Tint", Color) = (1, 1, 1, 0)
        _EffectGlow ("Glow", Float) = 1
        _SkinSpread ("Spread", Float) = 1
        _SkinSpan ("Span", Float) = 4.4
        _SkinSeed ("Seed", Float) = 0
        [HideInInspector] _ZfxUnseen ("Unseen", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-490" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #pragma target 4.5
        #pragma vertex SkinVertex
        #pragma multi_compile _ ZFX_EFFECT_STEREO
        #include "ZfxEffect.hlsl"

        float _SkinSpread;
        float _SkinSpan;
        float _SkinSeed;

        struct SkinAttributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct SkinVaryings
        {
            float4 positionCS : SV_POSITION;
            float3 normal : TEXCOORD0;
            float3 world : TEXCOORD1;
            float2 uv : TEXCOORD2;
            float4 lampSun : TEXCOORD3;
            UNITY_VERTEX_OUTPUT_STEREO
        };

        SkinVaryings SkinVertex(SkinAttributes input)
        {
            SkinVaryings output;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            output.world = TransformObjectToWorld(input.positionOS.xyz);
            output.positionCS = TransformWorldToHClip(output.world);
            output.normal = TransformObjectToWorldNormal(input.normalOS);
            output.uv = input.uv;
            output.lampSun = float4(EffectLampsOn(output.world, output.normal), EffectSunReach(output.world + output.normal * 0.06));
            return output;
        }

        static const float3x3 SkinTurn = float3x3(0.00, 0.80, 0.60, -0.80, 0.36, -0.48, -0.60, -0.48, 0.64);

        float SkinNoise(float3 position) { return EffectNoise(mul(SkinTurn, position)); }

        float SkinFold(float3 position) { return 1.0 - abs(SkinNoise(position) * 2.0 - 1.0); }

        float SkinReach(float2 uv, out float3 at)
        {
            at = float3(uv * _SkinSpan, _SkinSeed);
            float reached = _SkinSpread * 1.3 - SkinNoise(at * 5.0 + 3.0) * 0.6 - SkinNoise(at * 13.0) * 0.4;
            clip(reached - 0.03);
            return reached;
        }
        ENDHLSL

        Pass
        {
            Name "Skin"
            Cull Back
            ZWrite Off
            ZTest LEqual
            Offset -1, -1

            HLSLPROGRAM
            #pragma fragment SkinFragment
            #pragma multi_compile_local SKIN_MOLTEN SKIN_STONE SKIN_ICE

            float3 SkinBent(float3 world, float3 normal, float height, float depth)
            {
                float3 along = ddx(world);
                float3 down = ddy(world);
                float3 first = cross(down, normal);
                float3 second = cross(normal, along);
                float facing = dot(along, first);
                float3 slope = sign(facing) * (ddx(height) * first + ddy(height) * second);
                return normalize(abs(facing) * normal - slope * depth + normal * 1e-9);
            }

            static const float SkinNearPixel = 0.004;
            static const float SkinFarPixel = 0.011;
            static const float SkinMostSlide = 9.0;

            float2 SkinSlide(float3 world, float2 at, float3 normal, float3 view, out float near)
            {
                float3 along = ddx(world);
                float3 down = ddy(world);
                float2 alongAt = ddx(at);
                float2 downAt = ddy(at);
                near = smoothstep(SkinFarPixel, SkinNearPixel, max(length(along), length(down)));
                float facing = dot(view, normal);
                near *= smoothstep(0.08, 0.3, facing);
                float3 inward = (normal * facing - view) / max(facing, 0.3);
                float first = dot(along, along);
                float mixed = dot(along, down);
                float second = dot(down, down);
                float spread = max(first * second - mixed * mixed, first * second * 1e-4 + 1e-30);
                float a = dot(inward, along);
                float b = dot(inward, down);
                float2 slide = (alongAt * (a * second - b * mixed) + downAt * (b * first - a * mixed)) / spread;
                return slide * min(1.0, SkinMostSlide / max(length(slide), 1e-4)) * near;
            }

            float SkinGroove(float fold, float lip, float floor_) { return smoothstep(lip, floor_, fold); }

            float3 SkinInto(float3 at, float2 slide, float3 drift, float scale, float depth, float lip, float floor_, out float sunk)
            {
                float before = 0.0;
                float beforeGroove = SkinGroove(SkinFold(at * scale + drift), lip, floor_);
                float2 here = at.xy;
                sunk = beforeGroove;
                if (dot(slide, slide) < 1e-6 || beforeGroove <= 0.001) return at;
                [loop]
                for (int i = 1; i <= 7; i++)
                {
                    float down = i / 7.0;
                    float2 next = at.xy + slide * (depth * down);
                    float groove = SkinGroove(SkinFold(float3(next, at.z) * scale + drift), lip, floor_);
                    if (groove <= down)
                    {
                        float share = saturate((beforeGroove - before) / max(beforeGroove - before + down - groove, 1e-4));
                        sunk = lerp(before, down, share);
                        return float3(lerp(here, next, share), at.z);
                    }
                    before = down;
                    beforeGroove = groove;
                    here = next;
                }
                sunk = 1.0;
                return float3(here, at.z);
            }

            float3 SkinTint(float3 own) { return lerp(own, _EffectTint.rgb * max(own.r, max(own.g, own.b)), _EffectTint.a); }

            float4 SkinFragment(SkinVaryings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 at;
                float reached = SkinReach(input.uv, at);
                float3 smooth_ = normalize(input.normal);
                float3 view = normalize(GetCameraPositionWS() - input.world);
                float3 sun = _ZfxEffectSun.xyz;
                float3 sunlight = _ZfxEffectSunColor.rgb * input.lampSun.w;
                float near;
                float sunk = 0.0;
                float2 slide = SkinSlide(input.world, at.xy, smooth_, view, near);
                float front = saturate(1.0 - abs(reached - 0.06) * 9.0) * saturate((1.0 - _SkinSpread) * 6.0);
                #if defined(SKIN_MOLTEN)
                float3 drift = float3(0.0, -_Time.y * 0.035, _Time.y * 0.03);
                at = SkinInto(at, slide, drift, 7.0, 0.034, 0.78, 0.985, sunk);
                sunk *= near;
                float broad = SkinFold(at * 7.0 + drift);
                float fine = SkinFold(at * 19.0 + drift * 2.0);
                float crack = saturate(broad * 0.72 + fine * 0.36);
                float pulse = 0.85 + 0.15 * sin(_Time.y * 1.7 + SkinNoise(at * 3.0) * 9.0);
                float heat = (pow(crack, 8.0) * 1.5 + 0.13 * smoothstep(0.4, 0.85, crack)) * pulse + front;
                float plates = SkinNoise(at * 31.0) * 0.5 + SkinNoise(at * 12.0) * 0.5;
                float3 normal = SkinBent(input.world, smooth_, plates * 0.6 * near - crack, 0.012);
                float3 rock = float3(0.075, 0.045, 0.035) * (0.7 + 0.6 * plates) * (EffectAmbient(normal) * 1.4 + sunlight * saturate(dot(normal, sun)) + input.lampSun.rgb);
                float molten = 0.06 * smoothstep(0.0, 0.3, sunk) + sunk * sunk * sunk * (0.5 + 1.1 * plates);
                heat = lerp(heat, (heat - front) * 0.3 + molten * pulse + front, near);
                float rim = pow(1.0 - saturate(dot(smooth_, view)), 2.5) * 0.35;
                float3 color = rock + EffectLava(saturate(heat) * lerp(0.46, 0.62, near) + rim * 0.2, SkinTint(float3(1.0, 0.17, 0.02))) * 0.78;
                #elif defined(SKIN_STONE)
                at = SkinInto(at, slide, 0.0, 6.0, 0.022, 0.8, 0.97, sunk);
                sunk *= near;
                float broad = SkinFold(at * 6.0);
                float grain = SkinNoise(at * 34.0) * 0.5 + SkinNoise(at * 80.0) * 0.5;
                float crack = smoothstep(0.88, 0.985, broad);
                float height = SkinNoise(at * 9.0) + grain * 0.35 - crack * 1.2;
                float3 normal = SkinBent(input.world, smooth_, height, 0.009);
                float3 base = SkinTint(float3(0.4, 0.385, 0.365)) * (0.7 + 0.55 * SkinNoise(at * 4.0 + 11.0)) * (0.82 + 0.36 * grain) * (1.0 - crack * 0.75) * (1.0 - 0.45 * sunk);
                float3 color = base * (EffectAmbient(normal) * 1.5 + sunlight * saturate(dot(normal, sun)) * 1.2 * (1.0 - 0.6 * sunk) + input.lampSun.rgb);
                #else
                float fold = SkinFold(at * 5.0) * 0.6 + SkinFold(at * 14.0) * 0.4;
                float crack = smoothstep(0.84, 0.97, fold);
                float frost = smoothstep(0.42, 0.75, SkinNoise(at * 8.0 + 5.0) * 0.65 + SkinNoise(at * 40.0) * 0.35);
                float3 normal = SkinBent(input.world, smooth_, SkinNoise(at * 11.0) * 0.6 + crack * 0.5, 0.008);
                float edge = pow(1.0 - saturate(dot(normal, view)), 3.0);
                float shine = pow(saturate(dot(reflect(-view, normal), normalize(sun + 1e-4))), 60.0) * 2.5;
                float3 whole = lerp(SkinTint(float3(0.32, 0.62, 0.86)), float3(0.88, 0.95, 1.0), saturate(frost * 0.7 + crack * 0.8 + front));
                float3 seenInto = 0.0;
                float left = 1.0;
                float3 absorbed = 1.0;
                [branch]
                if (near > 0.0)
                {
                    [loop]
                    for (int i = 1; i <= 5; i++)
                    {
                        float3 inside = float3(at.xy + slide * (0.0095 * i), at.z + i * 0.045);
                        float sheet = smoothstep(0.86, 0.985, SkinFold(inside * 5.0)) * 0.75;
                        float bubble = i & 1 ? smoothstep(0.8, 0.9, SkinNoise(inside * 46.0)) * 0.6 : 0.0;
                        float held = saturate(sheet + bubble);
                        absorbed *= float3(0.68, 0.86, 0.95);
                        seenInto += left * held * absorbed * float3(0.9, 0.97, 1.0);
                        left *= 1.0 - held;
                    }
                }
                seenInto += left * absorbed * SkinTint(float3(0.5, 0.78, 0.98)) * 0.72;
                float hidden = saturate(frost * 0.75 + crack * 0.55 + front + (1.0 - near));
                float3 body = lerp(seenInto, whole, hidden);
                float3 light = EffectAmbient(normal) * 1.5 + sunlight * (0.3 + 0.7 * saturate(dot(normal, sun))) + input.lampSun.rgb;
                float3 color = body * light + EffectAmbient(reflect(-view, normal)) * edge * 0.9 + sunlight * shine;
                #endif
                return float4(max(color * _EffectGlow, 0.006), 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Blank"
            Cull Back
            ZWrite Off
            ZTest LEqual
            Offset -1, -1

            HLSLPROGRAM
            #pragma fragment BlankFragment

            float4 BlankFragment(SkinVaryings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 at;
                SkinReach(input.uv, at);
                return float4(0.0, 0.0, 0.0, 1.0);
            }
            ENDHLSL
        }
    }
}
