// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

Shader "Hidden/Zetori/ZFX Surface"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Surface"
            Cull Off
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex SurfaceVertex
            #pragma fragment SurfaceFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ ZFX_SURFACE_STEREO
            #if defined(ZFX_SURFACE_STEREO)
            #undef STEREO_INSTANCING_ON
            #define STEREO_INSTANCING_ON 1
            #endif
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
            #include "ZfxMaterials.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D_ARRAY(_BaseMap_Atlas);
            SAMPLER(sampler_BaseMap_Atlas);
            TEXTURE2D(_EmissionMap);
            TEXTURE2D_ARRAY(_EmissionMap_Atlas);

            TEXTURE2D_X_FLOAT(_ZfxSceneDepth);
            float4 _ZfxSurfaceSize;
            float4 _BaseMap_ST;
            float4 _BaseColor;
            float4 _EmissionColor;
            float4 _EmissionMap_ST;
            int _ColorSource;
            int _TransparencyMode;
            float _BaseMap_AtlasSlice;
            float _BaseMap_AtlasSliceSource;
            float _USE_TEX_ARRAY_ATLAS;
            float _EmissionMap_AtlasSlice;
            float _EmissionToggle;
            float _EmissionMaskByBaseMapAlpha;
            float _UseVertexColor;
            float _UseSpecular;
            float _ReflectToggle;
            float _ReflectOpacity;
            float _Smoothness;
            float _Cutoff;
            float _Cull;
            float _SrcBlend;
            float _ZfxUnseen;

            struct SurfaceAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 uv : TEXCOORD0;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct SurfaceVaryings
            {
                float4 positionCS : SV_POSITION;
                float4 uv : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 world : TEXCOORD2;
                float3 own : TEXCOORD3;
                float3 facing : TEXCOORD4;
                nointerpolation int row : TEXCOORD5;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            struct SurfaceTargets
            {
                float4 albedo : SV_Target0;
                float4 normal : SV_Target1;
                float4 emission : SV_Target2;
                float4 relief : SV_Target3;
            };

            float3 SurfaceScale()
            {
                float4x4 place = GetObjectToWorldMatrix();
                return float3(length(place._m00_m10_m20), length(place._m01_m11_m21), length(place._m02_m12_m22));
            }

            int SurfaceRow()
            {
                if (_ZfxMaterial.x < 0.5 || _USE_TEX_ARRAY_ATLAS < 0.5 || _ColorSource != 1 || _EmissionToggle > 0.5) return -1;
                float width, height, slices, levels;
                _BaseMap_Atlas.GetDimensions(0, width, height, slices, levels);
                return ZfxKindRow(width, slices);
            }

            SurfaceVaryings SurfaceVertex(SurfaceAttributes input)
            {
                SurfaceVaryings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.world = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normalOS, false);
                output.uv = input.uv;
                output.own = input.positionOS.xyz * SurfaceScale();
                output.facing = input.normalOS;
                output.row = SurfaceRow();
                output.color = input.color;
                return output;
            }

            bool SurfaceIsHidden(bool front)
            {
                bool bothSides = _SrcBlend > 0.5 && _Cull < 0.5;
                bool insideOnly = _Cull > 0.5 && _Cull < 1.5;
                return !bothSides && front == insideOnly;
            }

            bool SurfaceIsUnseen(float4 positionCS)
            {
                float own = positionCS.w;
                float slope = fwidth(own);
                float seen = LinearEyeDepth(SAMPLE_TEXTURE2D_X_LOD(_ZfxSceneDepth, sampler_PointClamp, positionCS.xy * _ZfxSurfaceSize.zw, 0).r, _ZBufferParams);
                return abs(own - seen) > 0.01 + own * 0.01 + slope * 1.5;
            }

            float4 SurfaceBase(SurfaceVaryings input)
            {
                float2 uv = input.uv.xy * _BaseMap_ST.xy + _BaseMap_ST.zw;
                float slice = _BaseMap_AtlasSliceSource > 0.5 ? input.uv.z : _BaseMap_AtlasSlice;
                float4 packed = SAMPLE_TEXTURE2D_ARRAY(_BaseMap_Atlas, sampler_BaseMap_Atlas, uv, slice);
                float4 plain = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
                float4 base = _USE_TEX_ARRAY_ATLAS > 0.5 ? packed : plain;
                base = _ColorSource == 1 ? base : 1.0;
                base *= _BaseColor;
                return _UseVertexColor > 0.5 ? base * input.color : base;
            }

            float3 SurfaceEmission(float2 position, float alpha)
            {
                if (_EmissionToggle < 0.5) return 0.0;
                float2 uv = position * _EmissionMap_ST.xy + _EmissionMap_ST.zw;
                float3 packed = SAMPLE_TEXTURE2D_ARRAY_LOD(_EmissionMap_Atlas, sampler_BaseMap_Atlas, uv, _EmissionMap_AtlasSlice, 0).rgb;
                float3 plain = SAMPLE_TEXTURE2D_LOD(_EmissionMap, sampler_BaseMap, uv, 0).rgb;
                float3 glow = _USE_TEX_ARRAY_ATLAS > 0.5 ? packed : plain;
                return glow * _EmissionColor.rgb * (_EmissionMaskByBaseMapAlpha > 0.5 ? alpha : 1.0);
            }

            float SurfaceHeight(float2 uv, float slice)
            {
                return sqrt(dot(SAMPLE_TEXTURE2D_ARRAY(_BaseMap_Atlas, sampler_BaseMap_Atlas, uv, slice).rgb, float3(0.2126, 0.7152, 0.0722)));
            }

            ZfxDetail SurfaceDetail(SurfaceVaryings input, float3 normal, float3 facing, bool player)
            {
                ZfxDetail detail;
                detail.normal = normal;
                detail.shade = 1.0;
                detail.smooth = 0.0;
                float2 uv = input.uv.xy * _BaseMap_ST.xy + _BaseMap_ST.zw;
                float slice = _BaseMap_AtlasSliceSource > 0.5 ? input.uv.z : _BaseMap_AtlasSlice;
                ZfxPlace place;
                place.world = input.world;
                place.worldX = ddx(input.world);
                place.worldY = ddy(input.world);
                place.own = input.own;
                place.ownX = ddx(input.own);
                place.ownY = ddy(input.own);
                place.facing = facing;
                place.scale = SurfaceScale();
                place.uv = uv;
                place.uvX = ddx(uv);
                place.uvY = ddy(uv);
                place.depth = input.positionCS.w;
                float2 rise = 0.0;
                if (_ZfxMaterial.x > 1.5)
                {
                    float height = SurfaceHeight(uv, slice);
                    rise = float2(SurfaceHeight(uv + place.uvX, slice), SurfaceHeight(uv + place.uvY, slice)) - height;
                }
                if (input.row < 0 || player) return detail;
                ZfxKind kind = ZfxFindKind(input.row, slice, uv);
                [branch]
                if (kind.kind > 0 && kind.kind <= ZFX_STONE) detail = ZfxDetailed(place, kind, normal, rise);
                return detail;
            }

            SurfaceTargets SurfaceFragment(SurfaceVaryings input, bool front : SV_IsFrontFace)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                if (_ZfxUnseen > 0.5 || SurfaceIsHidden(front) || SurfaceIsUnseen(input.positionCS)) discard;
                SurfaceTargets output;
                float4 base = SurfaceBase(input);
                if (_TransparencyMode == 1) clip(base.a - max(_Cutoff, 0.002));
                float3 flat = cross(ddy(input.world), ddx(input.world));
                float3 normal = dot(input.normal, input.normal) > 0.01 ? input.normal : flat;
                float3 view = GetCameraPositionWS() - input.world;
                normal *= dot(normal, view) < 0.0 && dot(normalize(normal), normalize(view)) < -0.2 ? -1.0 : 1.0;
                bool known = _BaseColor.a > 0.0 || any(_BaseColor.rgb > 0.0);
                bool player = (asuint(unity_RenderingLayer.x) & (1u << 30)) != 0;
                float gloss = max(_ReflectToggle * saturate(_ReflectOpacity), _UseSpecular) * _Smoothness;
                normal = normalize(normal);
                float3 facing = dot(input.facing, input.facing) > 0.01 ? normalize(input.facing) : normalize(TransformWorldToObjectDir(normal, false));
                ZfxDetail detail = SurfaceDetail(input, normal, facing, player);
                output.relief = float4(detail.shade * 0.5, detail.smooth, PackNormalOctQuadEncode(normal) * 0.5 + 0.5);
                output.albedo = float4(saturate(base.rgb), saturate(gloss));
                output.normal = float4(detail.normal * 0.5 + 0.5, player ? 1.0 : known ? 0.667 : 0.333);
                output.emission = float4(SurfaceEmission(input.uv.xy, base.a), 1.0);
                return output;
            }
            ENDHLSL
        }
    }
}
