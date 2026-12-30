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

        HLSLINCLUDE
        #include "ZfxEffect.hlsl"

        struct PatchVaryings
        {
            float4 positionCS : SV_POSITION;
            nointerpolation float4 color : COLOR;
            float3 world : TEXCOORD0;
            nointerpolation float4 centerSize : TEXCOORD1;
            nointerpolation float3 axis : TEXCOORD2;
            nointerpolation float2 ageSeed : TEXCOORD3;
            nointerpolation float4 lampSun : TEXCOORD4;
            nointerpolation float3 lampFrom : TEXCOORD5;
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
            float3 above = output.centerSize.xyz + output.axis * 0.08;
            output.lampSun = float4(EffectLamps(above, output.lampFrom), EffectSunReach(above));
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

        static const float PrintDepth = 0.32;
        static const float PrintLip = 0.06;

        struct PatchFrame
        {
            float3 side;
            float3 other;
            float3 axis;
        };

        float3 ToPatch(PatchFrame frame, float3 direction) { return float3(dot(direction, frame.side), dot(direction, frame.other), dot(direction, frame.axis)); }

        float3 SnowGlow(PatchVaryings input, float3 normal, float3 axis, float sunlit, float open)
        {
            return EffectAmbient(axis) * (open * (0.55 + 0.45 * saturate(dot(normal, axis)))) + _ZfxEffectSunColor.rgb * (saturate(dot(normal, _ZfxEffectSun.xyz)) * sunlit * input.lampSun.w)
                + input.lampSun.rgb * (0.25 + 0.95 * saturate(dot(normal, input.lampFrom))) * lerp(0.5, 1.0, open);
        }

        #if defined(EFFECT_SNOWPRINT)
        struct PrintPose
        {
            float2 fingers;
            float2 across;
            float flip;
            float ragged;
            float deep;
        };

        float PrintHeight(PrintPose pose, float2 at)
        {
            float inside = PrintShape(float2(dot(at, pose.across) * pose.flip, dot(at, pose.fingers))) + pose.ragged;
            float sunk = smoothstep(0.03, -0.1, inside);
            float lip = smoothstep(-0.01, 0.05, inside) * smoothstep(0.2, 0.06, inside);
            return (lip * PrintLip - sunk * PrintDepth) * pose.deep;
        }

        float2 PrintSeen(PrintPose pose, float2 at, float3 view)
        {
            float2 slide = -view.xy / max(view.z, 0.3);
            float before = 0.0;
            float beforeHeight = PrintHeight(pose, at);
            if (beforeHeight >= 0.0) return at;
            float2 here = at;
            [loop]
            for (int i = 1; i <= 10; i++)
            {
                float down = PrintDepth * i / 10.0;
                float2 next = at + slide * down;
                float height = PrintHeight(pose, next);
                if (height >= -down)
                {
                    float share = saturate((beforeHeight + before) / min(beforeHeight + before - height - down, -1e-4));
                    return lerp(here, next, saturate(abs(share)));
                }
                before = down;
                beforeHeight = height;
                here = next;
            }
            return here;
        }

        float PrintSunlit(PrintPose pose, float2 at, float height, float3 sun)
        {
            if (sun.z <= 0.02) return 0.0;
            float2 slide = sun.xy / max(sun.z, 0.12);
            float lit = 1.0;
            [loop]
            for (int i = 1; i <= 5; i++)
            {
                float up = (PrintLip - height) * i / 5.0;
                lit = min(lit, saturate(1.0 - (PrintHeight(pose, at + slide * up) - height - up) * 22.0));
            }
            return lit;
        }
        #endif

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
            #if defined(EFFECT_SNOWPRINT)
            float2 mark = PrintMark(input.color.a);
            float2 fingers = float2(cos(mark.x), sin(mark.x));
            float2 across = float2(-fingers.y, fingers.x);
            PatchFrame frame;
            frame.side = side;
            frame.other = cross(input.axis, side);
            frame.axis = input.axis;
            PrintPose pose;
            pose.fingers = fingers;
            pose.across = across;
            pose.flip = mark.y;
            pose.ragged = (blots - 0.5) * 0.08;
            pose.deep = pow(saturate(1.0 - age), 0.6) * saturate(age * 400.0);
            float3 view = ToPatch(frame, normalize(GetCameraPositionWS() - seen));
            float2 bottom = PrintSeen(pose, at, view);
            float height = PrintHeight(pose, bottom);
            float2 rise = float2(PrintHeight(pose, bottom + float2(0.025, 0.0)), PrintHeight(pose, bottom + float2(0.0, 0.025))) - height;
            rise = rise / 0.025 + (blots - 0.5) * 0.25 * saturate(-height * 8.0);
            float3 dented = normalize(frame.side * -rise.x + frame.other * -rise.y + frame.axis);
            float sunlit = PrintSunlit(pose, bottom, height, ToPatch(frame, _ZfxEffectSun.xyz));
            float open = 1.0 - 0.62 * saturate(-height / PrintDepth);
            float3 flatLight = SnowGlow(input, frame.axis, frame.axis, 1.0, 1.0);
            float3 dentLight = SnowGlow(input, dented, frame.axis, sunlit, open);
            float share = dot(dentLight, float3(0.3, 0.5, 0.2)) / max(dot(flatLight, float3(0.3, 0.5, 0.2)), 1e-3);
            float edgeFade = smoothstep(1.0, 0.85, reach);
            float shade = saturate(1.0 - share) * 0.95 * edgeFade;
            float3 lift = max(dentLight - flatLight, 0.0) * 0.4 + _ZfxEffectSkyColor.rgb * shade * float3(0.03, 0.05, 0.09);
            return float4(lift * edgeFade * _EffectGlow, shade);
            #elif defined(EFFECT_SNOWPATCH)
            float left = smoothstep(age * 1.05, age * 1.05 + 0.16, blots * 0.55 + (1.0 - reach) * 0.6);
            float alpha = cover * left * input.color.a;
            float bowl = smoothstep(0.3, 0.06, reach + (spokes - 0.5) * 0.12);
            float slope = smoothstep(0.04, 0.16, reach) * smoothstep(0.36, 0.22, reach);
            float outside = smoothstep(0.26, 0.36, reach) * smoothstep(0.62, 0.4, reach);
            float2 bumps = float2(EffectNoise(float3(at * 9.0 + float2(0.25, 0.0), seed)) - EffectNoise(float3(at * 9.0 - float2(0.25, 0.0), seed)), EffectNoise(float3(at * 9.0 + float2(0.0, 0.25), seed)) - EffectNoise(float3(at * 9.0 - float2(0.0, 0.25), seed)));
            float2 tilt = heading * (outside * 0.7 - slope * 1.6) - bumps * 1.1;
            float3 dented = normalize(side * tilt.x + cross(input.axis, side) * tilt.y + input.axis);
            float open = (1.0 - bowl * 0.5) * (0.88 + 0.24 * blots);
            float3 light = SnowGlow(input, dented, dented, 1.0 - bowl * 0.35 * saturate(1.2 - dot(input.axis, _ZfxEffectSun.xyz)), open);
            return float4(input.color.rgb * light * _EffectGlow * alpha, alpha);
            #elif defined(EFFECT_WETPATCH)
            float dry = saturate((1.0 - age) * 1.6);
            float alpha = cover * dry * input.color.a;
            float3 view = normalize(GetCameraPositionWS() - seen);
            float shine = pow(saturate(dot(reflect(-view, normalize(input.axis + (blots - 0.5) * 0.25)), _ZfxEffectSun.xyz)), 40.0) * 1.2;
            float mirror = pow(1.0 - saturate(dot(view, input.axis)), 4.0) * 0.5;
            return float4((_ZfxEffectSunColor.rgb * (shine * input.lampSun.w) + _ZfxEffectSkyColor.rgb * mirror + input.lampSun.rgb * 0.25) * alpha, alpha * 0.45);
            #else
            float cool = saturate(age * 1.25);
            float heat = saturate(1.15 - cool * 1.25 - blots * (0.3 + cool)) * cover;
            float fade = saturate((1.0 - age) * 3.0);
            float alpha = cover * fade * input.color.a;
            float3 rock = float3(0.05, 0.035, 0.03) * (EffectAmbient(input.axis) + input.lampSun.rgb);
            return float4((rock + EffectLava(heat * 0.95, input.color.rgb) * _EffectGlow) * alpha, alpha);
            #endif
        }
        ENDHLSL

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
            ENDHLSL
        }

        Pass
        {
            Name "Veil"
            Tags { "LightMode" = "ZfxVeil" }
            Blend Zero OneMinusSrcAlpha
            Cull Front
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex PatchVertex
            #pragma fragment PatchFragment
            #pragma multi_compile _ ZFX_EFFECT_STEREO
            #pragma multi_compile_local EFFECT_SNOWPATCH EFFECT_WETPATCH EFFECT_LAVAPATCH EFFECT_SNOWPRINT
            ENDHLSL
        }
    }
}
