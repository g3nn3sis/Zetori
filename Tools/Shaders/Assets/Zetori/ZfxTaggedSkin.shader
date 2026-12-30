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
            return output;
        }

        float SkinFold(float3 position) { return 1.0 - abs(EffectNoise(position) * 2.0 - 1.0); }

        float SkinReach(float2 uv, out float3 at)
        {
            at = float3(uv * _SkinSpan, _SkinSeed);
            float reached = _SkinSpread * 1.3 - EffectNoise(at * 5.0 + 3.0) * 0.6 - EffectNoise(at * 13.0) * 0.4;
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

            float3 SkinTint(float3 own) { return lerp(own, _EffectTint.rgb * max(own.r, max(own.g, own.b)), _EffectTint.a); }

            float4 SkinFragment(SkinVaryings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 at;
                float reached = SkinReach(input.uv, at);
                float3 smooth_ = normalize(input.normal);
                float3 view = normalize(GetCameraPositionWS() - input.world);
                float3 sun = _ZfxEffectSun.xyz;
                float front = saturate(1.0 - abs(reached - 0.06) * 9.0) * saturate((1.0 - _SkinSpread) * 6.0);
                #if defined(SKIN_MOLTEN)
                float3 drift = float3(0.0, -_Time.y * 0.035, _Time.y * 0.03);
                float broad = SkinFold(at * 7.0 + drift);
                float fine = SkinFold(at * 19.0 + drift * 2.0);
                float crack = saturate(broad * 0.72 + fine * 0.36);
                float pulse = 0.85 + 0.15 * sin(_Time.y * 1.7 + EffectNoise(at * 3.0) * 9.0);
                float heat = (pow(crack, 8.0) * 1.5 + 0.13 * smoothstep(0.4, 0.85, crack)) * pulse + front;
                float3 normal = SkinBent(input.world, smooth_, -crack, 0.012);
                float3 rock = float3(0.075, 0.045, 0.035) * (EffectAmbient(normal) * 1.4 + _ZfxEffectSunColor.rgb * saturate(dot(normal, sun)));
                float rim = pow(1.0 - saturate(dot(smooth_, view)), 2.5) * 0.35;
                float3 color = rock + EffectLava(saturate(heat) * 0.46 + rim * 0.2, SkinTint(float3(1.0, 0.17, 0.02))) * 0.78;
                #elif defined(SKIN_STONE)
                float broad = SkinFold(at * 6.0);
                float grain = EffectNoise(at * 34.0) * 0.5 + EffectNoise(at * 80.0) * 0.5;
                float crack = smoothstep(0.88, 0.985, broad);
                float height = EffectNoise(at * 9.0) + grain * 0.35 - crack * 1.2;
                float3 normal = SkinBent(input.world, smooth_, height, 0.009);
                float3 base = SkinTint(float3(0.4, 0.385, 0.365)) * (0.7 + 0.55 * EffectNoise(at * 4.0 + 11.0)) * (0.82 + 0.36 * grain) * (1.0 - crack * 0.75);
                float3 color = base * (EffectAmbient(normal) * 1.5 + _ZfxEffectSunColor.rgb * saturate(dot(normal, sun)) * 1.2);
                #else
                float fold = SkinFold(at * 5.0) * 0.6 + SkinFold(at * 14.0) * 0.4;
                float crack = smoothstep(0.84, 0.97, fold);
                float frost = smoothstep(0.42, 0.75, EffectNoise(at * 8.0 + 5.0) * 0.65 + EffectNoise(at * 40.0) * 0.35);
                float3 normal = SkinBent(input.world, smooth_, EffectNoise(at * 11.0) * 0.6 + crack * 0.5, 0.008);
                float edge = pow(1.0 - saturate(dot(normal, view)), 3.0);
                float shine = pow(saturate(dot(reflect(-view, normal), normalize(sun + 1e-4))), 60.0) * 2.5;
                float3 body = lerp(SkinTint(float3(0.32, 0.62, 0.86)), float3(0.88, 0.95, 1.0), saturate(frost * 0.7 + crack * 0.8 + front));
                float3 light = EffectAmbient(normal) * 1.5 + _ZfxEffectSunColor.rgb * (0.3 + 0.7 * saturate(dot(normal, sun)));
                float3 color = body * light + EffectAmbient(reflect(-view, normal)) * edge * 0.9 + _ZfxEffectSunColor.rgb * shine;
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
