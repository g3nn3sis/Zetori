// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

Shader "Hidden/Zetori/ZFX"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off
        ZTest Always

        HLSLINCLUDE
        #pragma target 4.5
        #pragma vertex ZfxVertex
        #pragma multi_compile_local _ ZFX_STEREO
        ENDHLSL

        Pass { Name "Geometry" HLSLPROGRAM
            #pragma fragment ZfxGeometryFragment
            #include "ZfxLighting.hlsl"
            ENDHLSL }
        Pass { Name "Trace" HLSLPROGRAM
            #pragma fragment ZfxTraceFragment
            #include "ZfxLighting.hlsl"
            ENDHLSL }
        Pass { Name "Temporal" HLSLPROGRAM
            #pragma fragment ZfxTemporalFragment
            #include "ZfxLighting.hlsl"
            ENDHLSL }
        Pass { Name "Denoise" HLSLPROGRAM
            #pragma fragment ZfxDenoiseFragment
            #include "ZfxLighting.hlsl"
            ENDHLSL }
        Pass { Name "Reflection" HLSLPROGRAM
            #pragma fragment ZfxReflectionFragment
            #include "ZfxLighting.hlsl"
            ENDHLSL }
        Pass { Name "ReflectionResolve" HLSLPROGRAM
            #pragma fragment ZfxReflectionResolveFragment
            #include "ZfxLighting.hlsl"
            ENDHLSL }
        Pass { Name "Light" HLSLPROGRAM
            #pragma fragment ZfxLightFragment
            #include "ZfxLighting.hlsl"
            ENDHLSL }
        Pass { Name "Shrink" HLSLPROGRAM
            #pragma fragment ZfxShrinkFragment
            #include "ZfxFinish.hlsl"
            ENDHLSL }
        Pass { Name "BloomFilter" HLSLPROGRAM
            #pragma fragment ZfxBloomFilterFragment
            #include "ZfxFinish.hlsl"
            ENDHLSL }
        Pass { Name "BloomDown" HLSLPROGRAM
            #pragma fragment ZfxBloomDownFragment
            #include "ZfxFinish.hlsl"
            ENDHLSL }
        Pass { Name "BloomUp" HLSLPROGRAM
            #pragma fragment ZfxBloomUpFragment
            #include "ZfxFinish.hlsl"
            ENDHLSL }
        Pass { Name "Rays" HLSLPROGRAM
            #pragma fragment ZfxRaysFragment
            #include "ZfxFinish.hlsl"
            ENDHLSL }
        Pass { Name "Focus" HLSLPROGRAM
            #pragma fragment ZfxFocusFragment
            #include "ZfxFinish.hlsl"
            ENDHLSL }
        Pass { Name "Motion" HLSLPROGRAM
            #pragma fragment ZfxMotionFragment
            #include "ZfxFinish.hlsl"
            ENDHLSL }
        Pass { Name "Finish" HLSLPROGRAM
            #pragma fragment ZfxFinishFragment
            #include "ZfxFinish.hlsl"
            ENDHLSL }
        Pass { Name "Smooth" HLSLPROGRAM
            #pragma fragment ZfxSmoothFragment
            #include "ZfxFinish.hlsl"
            ENDHLSL }
        Pass { Name "Copy" HLSLPROGRAM
            #pragma fragment ZfxCopyFragment
            #include "ZfxFinish.hlsl"
            ENDHLSL }
        Pass { Name "Shafts" HLSLPROGRAM
            #pragma fragment ZfxShaftsFragment
            #include "ZfxShafts.hlsl"
            ENDHLSL }
        Pass { Name "ShaftsResolve" HLSLPROGRAM
            #pragma fragment ZfxShaftsResolveFragment
            #include "ZfxShafts.hlsl"
            ENDHLSL }
        Pass { Name "Meter" HLSLPROGRAM
            #pragma fragment ZfxMeterFragment
            #include "ZfxFinish.hlsl"
            ENDHLSL }
        Pass { Name "Steady" HLSLPROGRAM
            #pragma fragment ZfxSteadyFragment
            #include "ZfxFinish.hlsl"
            ENDHLSL }
        Pass { Name "Baked" HLSLPROGRAM
            #pragma fragment ZfxBakedFragment
            #include "ZfxLighting.hlsl"
            ENDHLSL }
        Pass { Name "Shade" HLSLPROGRAM
            #pragma fragment ZfxShadeFragment
            #include "ZfxHeadset.hlsl"
            ENDHLSL }
        Pass { Name "Fuse" HLSLPROGRAM
            #pragma fragment ZfxFuseFragment
            #include "ZfxHeadset.hlsl"
            ENDHLSL }
        Pass { Name "AirLight" HLSLPROGRAM
            #pragma fragment ZfxAirLightFragment
            #include "ZfxLighting.hlsl"
            ENDHLSL }
        Pass { Name "ClarityRead" HLSLPROGRAM
            #pragma fragment ZfxClarityReadFragment
            #include "ZfxFinish.hlsl"
            ENDHLSL }
        Pass { Name "ClarityFit" HLSLPROGRAM
            #pragma fragment ZfxClarityFitFragment
            #include "ZfxFinish.hlsl"
            ENDHLSL }
    }
}
