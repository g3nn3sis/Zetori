// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

Shader "Hidden/Zetori/ZFX Blocks"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Blocks"
            Cull Off
            ZWrite Off
            ZTest Always
            ColorMask 0

            HLSLPROGRAM
            #pragma target 5.0
            #pragma vertex BlockVertex
            #pragma fragment BlockFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ZfxBase.hlsl"
            #include "ZfxBlockSpace.hlsl"

            RWTexture3D<unorm float4> _ZfxBlocksWritten : register(u1);

            struct BlockAttributes
            {
                float4 positionOS : POSITION;
                float4 uv : TEXCOORD0;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct BlockVaryings
            {
                float4 positionCS : SV_POSITION;
                float4 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                float4 color : COLOR;
            };

            BlockVaryings BlockVertex(BlockAttributes input)
            {
                BlockVaryings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.world = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.world);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            float4 BlockFragment(BlockVaryings input) : SV_Target
            {
                float4 base = ZfxBaseColor(input.uv, input.color);
                if (_TransparencyMode == 1) clip(base.a - max(_Cutoff, 0.002));
                int3 block = ZfxBlockAt(input.world);
                if (!ZfxIsBlock(block)) return 0.0;
                float3 glow = ZfxGlow(input.uv.xy, base.a);
                bool glows = max(glow.r, max(glow.g, glow.b)) > 0.1;
                _ZfxBlocksWritten[block] = glows ? float4(sqrt(saturate(glow / ZfxBrightestGlow)), 0.5) : float4(sqrt(saturate(base.rgb)), 1.0);
                return 0.0;
            }
            ENDHLSL
        }
    }
}
