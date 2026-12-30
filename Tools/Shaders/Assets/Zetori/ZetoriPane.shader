// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

Shader "Hidden/Zetori/Pane"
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
            Name "Pane"
            Cull Off
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex PaneVertex
            #pragma fragment PaneFragment
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

            Texture2D _MainTex;
            float _Room;
            float _Bright;

            float4 PaneVertex(uint vertexID : SV_VertexID) : SV_POSITION { return GetFullScreenTriangleVertexPosition(vertexID); }

            float4 PaneFragment(float4 position : SV_POSITION) : SV_Target
            {
                float3 color = max(_MainTex.Load(int3(position.xy, 0)).rgb, 0);
                color = saturate(color);
                if (_Bright > 0.5) color = 1 - color;
                float light = max(dot(color, float3(0.299, 0.587, 0.114)), 0.0001);
                color = saturate(color * (_Room * (1 - exp(-light / _Room)) / light));
                if (_Bright > 0.5) color = 1 - color;
                return float4(color, 1);
            }
            ENDHLSL
        }
    }
}
