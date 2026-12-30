// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

Shader "Hidden/Zetori/ZFX Print"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Print"
            Cull Off
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex PrintVertex
            #pragma fragment PrintFragment
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            #define PRINT_SIDE 8
            #define PRINT_BLOCK 4

            Texture2DArray _ZfxPrintSource;
            int _ZfxPrintLevel;

            float4 PrintVertex(uint vertexID : SV_VertexID) : SV_POSITION { return GetFullScreenTriangleVertexPosition(vertexID); }

            float4 PrintFragment(float4 position : SV_POSITION) : SV_Target
            {
                uint2 pixel = uint2(position.xy);
                uint slice = pixel.y / PRINT_SIDE;
                uint2 cell = uint2(pixel.x, pixel.y % PRINT_SIDE);
                float mean = 0.0;
                float square = 0.0;
                for (int y = 0; y < PRINT_BLOCK; y++)
                {
                    for (int x = 0; x < PRINT_BLOCK; x++)
                    {
                        float3 fine = _ZfxPrintSource.Load(int4(cell * PRINT_BLOCK + uint2(x, y), slice, _ZfxPrintLevel - 2)).rgb;
                        float brightness = dot(LinearToSRGB(fine), float3(0.2126, 0.7152, 0.0722));
                        mean += brightness;
                        square += brightness * brightness;
                    }
                }
                mean /= PRINT_BLOCK * PRINT_BLOCK;
                square /= PRINT_BLOCK * PRINT_BLOCK;
                return float4(_ZfxPrintSource.Load(int4(cell, slice, _ZfxPrintLevel)).rgb, saturate(sqrt(max(square - mean * mean, 0.0)) * 4.0));
            }
            ENDHLSL
        }
    }
}
