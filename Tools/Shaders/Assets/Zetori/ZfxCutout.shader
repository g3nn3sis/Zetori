// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

Shader "Hidden/Zetori/ZFX Cutout"
{
    Properties
    {
        _MainTex ("Picture", 2D) = "black" {}
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Cutout"
            Cull Off
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex CutoutVertex
            #pragma fragment CutoutFragment
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

            Texture2D _MainTex;

            float4 CutoutVertex(uint vertexID : SV_VertexID) : SV_POSITION { return GetFullScreenTriangleVertexPosition(vertexID); }

            float4 CutoutFragment(float4 position : SV_POSITION) : SV_Target
            {
                float4 light = _MainTex.Load(int3(position.xy, 0));
                float cover = saturate(max(light.a, max(light.r, max(light.g, light.b))));
                return float4(light.rgb / max(cover, 0.0001), cover);
            }
            ENDHLSL
        }
    }
}
