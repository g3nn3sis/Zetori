// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

Shader "Zetori/Sky"
{
    Properties
    {
        [HideInInspector] _ZetoriSkyDepth ("Far Depth", Float) = 1
        [HideInInspector] _ZetoriSkyWrite ("Depth Write", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite [_ZetoriSkyWrite]
        ZTest LEqual

        HLSLINCLUDE
        #pragma target 4.5
        #pragma vertex SkyVertex
        #pragma multi_compile _ ZETORI_STEREO
        #if defined(ZETORI_STEREO)
        #undef STEREO_INSTANCING_ON
        #define STEREO_INSTANCING_ON 1
        #endif
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
        float _ZetoriSkyDepth;
        float _ZetoriSkyWrite;
        CBUFFER_END

        struct SkyAttributes
        {
            float4 positionOS : POSITION;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct SkyVaryings
        {
            float4 positionCS : SV_POSITION;
            float3 direction : TEXCOORD0;
            UNITY_VERTEX_OUTPUT_STEREO
        };

        SkyVaryings SkyVertex(SkyAttributes input)
        {
            SkyVaryings output;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            float3 world = TransformObjectToWorld(input.positionOS.xyz);
            output.positionCS = TransformWorldToHClip(world);
            #if UNITY_REVERSED_Z
            if (_ZetoriSkyDepth > 0.5) output.positionCS.z = 1e-6 * output.positionCS.w;
            #else
            if (_ZetoriSkyDepth > 0.5) output.positionCS.z = (1.0 - 1e-6) * output.positionCS.w;
            #endif
            output.direction = world - GetCameraPositionWS();
            return output;
        }
        ENDHLSL

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma fragment SkyFragment

            TEXTURE2D(_ZetoriSkyA);
            TEXTURE2D(_ZetoriSkyB);
            float4 _ZetoriSkyParams;
            float4 _ZetoriSkyMotion;
            float4 _ZetoriSkyTint;
            float4 _ZetoriSkyHaze;
            float4 _ZetoriSkyStars;
            float4 _ZetoriSkySun;
            float4 _ZetoriSkySunColor;
            float4 _ZetoriSkyGlow;

            #include "ZetoriLiveSky.hlsl"

            float SkyHash(float3 value)
            {
                value = frac(value * 0.1031);
                value += dot(value, value.zyx + 31.32);
                return frac((value.x + value.y) * value.z);
            }

            float SkyNoise(float3 position)
            {
                float3 cell = floor(position);
                float3 blend = frac(position);
                blend = blend * blend * (3.0 - 2.0 * blend);
                float4 near = float4(SkyHash(cell), SkyHash(cell + float3(1, 0, 0)), SkyHash(cell + float3(0, 1, 0)), SkyHash(cell + float3(1, 1, 0)));
                float4 far = float4(SkyHash(cell + float3(0, 0, 1)), SkyHash(cell + float3(1, 0, 1)), SkyHash(cell + float3(0, 1, 1)), SkyHash(cell + float3(1, 1, 1)));
                float4 plane = lerp(near, far, blend.z);
                float2 rows = lerp(plane.xz, plane.yw, blend.x);
                return lerp(rows.x, rows.y, blend.y);
            }

            float2 SkyUv(float3 direction)
            {
                float longitude = atan2(direction.x, direction.z) * (0.5 * INV_PI) + 0.5 + _ZetoriSkyParams.y;
                return float2(longitude, asin(clamp(direction.y, -1.0, 1.0)) * INV_PI + 0.5);
            }

            float3 SkyPanorama(float3 direction)
            {
                float2 uv = SkyUv(direction);
                float3 color = SAMPLE_TEXTURE2D_LOD(_ZetoriSkyA, sampler_LinearRepeat, float2(uv.x, clamp(uv.y, 0.002, 0.998)), 0).rgb;
                if (_ZetoriSkyParams.x > 0.001)
                {
                    float3 next = SAMPLE_TEXTURE2D_LOD(_ZetoriSkyB, sampler_LinearRepeat, float2(uv.x, clamp(uv.y, 0.002, 0.998)), 0).rgb;
                    float dissolve = SkyNoise(direction * 5.0) * 0.6 + 0.2;
                    color = lerp(color, next, smoothstep(dissolve - 0.2, dissolve + 0.2, _ZetoriSkyParams.x * 1.2 - 0.1));
                }
                return color;
            }

            float3 SkyDrift(float3 direction)
            {
                float drift = _ZetoriSkyMotion.x;
                float3 color = SkyPanorama(direction);
                if (drift > 0.0)
                {
                    float elevation = saturate(direction.y * 6.0) * saturate(1.6 - direction.y * 1.5);
                    float3 wind = float3(SkyNoise(direction * 3.0 + 11.0) - 0.5, (SkyNoise(direction * 3.0 + 37.0) - 0.5) * 0.35, SkyNoise(direction * 3.0 + 71.0) - 0.5);
                    wind = (wind + float3(0.35, 0.0, 0.15)) * drift * elevation * 0.05 * smoothstep(0.997, 0.975, dot(direction, _ZetoriSkySun.xyz));
                    float phase = frac(_ZetoriSkyMotion.y);
                    float other = frac(_ZetoriSkyMotion.y + 0.5);
                    float3 first = SkyPanorama(normalize(direction - wind * (phase - 0.5)));
                    float3 second = SkyPanorama(normalize(direction - wind * (other - 0.5)));
                    color = lerp(first, second, abs(phase * 2.0 - 1.0));
                }
                return color;
            }

            float3 SkyStars(float3 direction, float dark)
            {
                float3 stars = 0.0;
                float time = _ZetoriSkyMotion.z;
                for (int layer = 0; layer < 2; layer++)
                {
                    float density = layer == 0 ? 90.0 : 170.0;
                    float3 position = direction * density;
                    float3 cell = floor(position);
                    float seed = SkyHash(cell + layer * 19.0);
                    if (seed < 0.955) continue;
                    float3 center = cell + 0.3 + 0.4 * float3(SkyHash(cell + 3.1), SkyHash(cell + 7.7), SkyHash(cell + 13.3));
                    float span = length(cross(direction, center / density)) * density;
                    float size = lerp(0.05, 0.15, frac(seed * 91.7));
                    float twinkle = 0.65 + 0.35 * sin(time * (1.0 + 3.0 * frac(seed * 37.1)) + seed * 400.0);
                    float3 hue = lerp(float3(0.7, 0.82, 1.0), float3(1.0, 0.86, 0.68), frac(seed * 57.3));
                    stars += hue * smoothstep(size, 0.0, span) * twinkle * (0.4 + 1.8 * pow(frac(seed * 91.7), 3.0));
                }
                return stars * dark * smoothstep(0.02, 0.3, direction.y);
            }

            float3 SkyMeteor(float3 direction)
            {
                float cycle = _ZetoriSkyMotion.z * 0.11;
                float index = floor(cycle);
                float progress = frac(cycle) * 9.0;
                if (progress > 1.0 || direction.y < 0.05) return 0.0;
                float angle = SkyHash(float3(index, 1.0, 2.0)) * TWO_PI;
                float height = lerp(0.35, 0.8, SkyHash(float3(index, 3.0, 4.0)));
                float3 start = normalize(float3(sin(angle), height, cos(angle)));
                float3 along = normalize(cross(start, float3(0.0, 1.0, 0.0)) * (SkyHash(float3(index, 5.0, 6.0)) > 0.5 ? 1.0 : -1.0) - float3(0.0, 0.45, 0.0));
                float3 head = normalize(start + along * progress * 0.7);
                float3 offset = direction - head;
                float behind = -dot(offset, along);
                float across = length(offset + along * behind);
                float tail = saturate(1.0 - behind / 0.22) * step(0.0, behind);
                return float3(0.8, 0.92, 1.0) * tail * tail * smoothstep(0.0028, 0.0, across) * sin(progress * PI) * 2.0;
            }

            float3 SkyPainted(float3 direction)
            {
                float3 color = SkyDrift(direction);
                float luma = dot(color, float3(0.2126, 0.7152, 0.0722));

                if (_ZetoriSkyGlow.x > 0.0)
                {
                    float2 uv = SkyUv(direction);
                    float ripple = SkyNoise(float3(uv.x * 46.0, uv.y * 3.0 - _ZetoriSkyMotion.z * 0.11, _ZetoriSkyMotion.z * 0.23));
                    float chroma = max(color.r, max(color.g, color.b)) - min(color.r, min(color.g, color.b));
                    color *= 1.0 + (ripple * 2.0 - 0.85) * _ZetoriSkyGlow.x * saturate(chroma * 3.0) * saturate(direction.y * 5.0);
                }

                color = lerp(luma, color, _ZetoriSkyTint.a) * _ZetoriSkyTint.rgb * _ZetoriSkyParams.z;

                if (_ZetoriSkyStars.x > 0.0)
                {
                    float dark = smoothstep(_ZetoriSkyStars.y, 0.0, luma) * _ZetoriSkyStars.x;
                    color += SkyStars(direction, dark);
                    if (_ZetoriSkyStars.z > 0.0) color += SkyMeteor(direction) * dark;
                }

                float sun = saturate(dot(direction, _ZetoriSkySun.xyz));
                if (_ZetoriSkySun.w > 0.0)
                {
                    float halo = pow(sun, 420.0) * 0.5 + pow(sun, 24.0) * 0.12;
                    color += _ZetoriSkySunColor.rgb * halo * _ZetoriSkySun.w;
                }

                float haze = exp(-abs(direction.y) * _ZetoriSkyParams.w) * _ZetoriSkyHaze.a;
                haze = direction.y < 0.0 ? max(haze, saturate(-direction.y * 2.5) * _ZetoriSkyHaze.a) : haze;
                color = lerp(color, _ZetoriSkyHaze.rgb * _ZetoriSkyParams.z, saturate(haze));
                return max(color, 0.0);
            }

            float4 SkyFragment(SkyVaryings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 direction = normalize(input.direction);
                float footprint = length(fwidth(direction)) * 0.7;
                float live = _ZetoriLiveBlend.z;
                float3 color = 0.0;
                if (live < 0.999) color = SkyPainted(direction) * (1.0 - live);
                if (live > 0.001) color += LiveSkyColor(direction, footprint, true) * live;
                float dither = frac(52.9829189 * frac(dot(input.positionCS.xy, float2(0.06711056, 0.00583715)))) - 0.5;
                float luma = dot(color, float3(0.2126, 0.7152, 0.0722));
                return float4(max(color + dither / 255.0 * (0.4 + sqrt(saturate(luma))), 0.0), 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma fragment SkyDepthFragment

            float SkyDepthFragment(SkyVaryings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }
}
