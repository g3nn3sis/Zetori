// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

Shader "Hidden/Zetori/Sky Map"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off
        ZTest Always

        HLSLINCLUDE
        #pragma target 4.5
        #pragma vertex MapVertex
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/GlobalSamplers.hlsl"

        TEXTURE2D(_ZetoriMapA);
        TEXTURE2D(_ZetoriMapB);
        float4 _ZetoriMapTint;
        float _ZetoriMapBlend;

        struct MapVaryings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
        };

        MapVaryings MapVertex(uint vertexID : SV_VertexID)
        {
            MapVaryings output;
            output.positionCS = GetFullScreenTriangleVertexPosition(vertexID);
            output.uv = GetFullScreenTriangleTexCoord(vertexID);
            return output;
        }

        static const float2 MapTexel = float2(1.0 / 256.0, 1.0 / 128.0);
        ENDHLSL

        Pass
        {
            Name "Panorama"
            HLSLPROGRAM
            #pragma fragment PanoramaFragment

            float4 PanoramaFragment(MapVaryings input) : SV_Target
            {
                float3 color = 0.0;
                for (int y = 0; y < 4; y++)
                {
                    for (int x = 0; x < 4; x++)
                    {
                        float2 uv = input.uv + (float2(x, y) - 1.5) * 0.25 * MapTexel;
                        float3 current = SAMPLE_TEXTURE2D_LOD(_ZetoriMapA, sampler_LinearRepeat, uv, 0).rgb;
                        float3 next = SAMPLE_TEXTURE2D_LOD(_ZetoriMapB, sampler_LinearRepeat, uv, 0).rgb;
                        color += lerp(current, next, _ZetoriMapBlend);
                    }
                }
                color /= 16.0;
                float luma = dot(color, float3(0.2126, 0.7152, 0.0722));
                return float4(lerp(luma, color, _ZetoriMapTint.a) * _ZetoriMapTint.rgb, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "GameDome"
            HLSLPROGRAM
            #pragma fragment GameDomeFragment

            float4 GameDomeFragment(MapVaryings input) : SV_Target
            {
                float longitude = input.uv.x - 0.5;
                longitude = abs(longitude) > 0.25 ? sign(longitude) * 0.5 - longitude : longitude;
                float2 uv = float2(1.0 - input.uv.y, 0.5 - longitude * 2.0);
                float3 current = SAMPLE_TEXTURE2D_LOD(_ZetoriMapA, sampler_LinearClamp, uv, 2).rgb;
                float3 next = SAMPLE_TEXTURE2D_LOD(_ZetoriMapB, sampler_LinearClamp, uv, 2).rgb;
                return float4(lerp(current, next, _ZetoriMapBlend), 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "LiveNoise"
            HLSLPROGRAM
            #pragma fragment LiveNoiseFragment
            #include "ZetoriLiveBake.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "LiveAir"
            HLSLPROGRAM
            #pragma fragment LiveAirFragment
            #include "ZetoriLiveBake.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "LiveGalaxy"
            HLSLPROGRAM
            #pragma fragment LiveGalaxyFragment
            #include "ZetoriLiveBake.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "LiveClouds"
            HLSLPROGRAM
            #pragma fragment LiveCloudsFragment
            #include "ZetoriLiveBake.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "LiveMap"
            HLSLPROGRAM
            #pragma fragment LiveMapFragment
            #include "ZetoriLiveBake.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "LivePeaks"
            HLSLPROGRAM
            #pragma fragment LivePeaksFragment
            #include "ZetoriLiveBake.hlsl"
            ENDHLSL
        }
    }
}
