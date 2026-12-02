// 보스 사망 연출용 디졸브 셰이더 (URP Lit 대체)
// _DissolveAmount가 0이면 URP Lit과 같은 PBR 결과를 내고, 1로 갈수록 노이즈 + 높이 방향으로 몸이 사라진다.
// 사라지는 경계에는 _EdgeColor(HDR)로 빛나는 테두리가 생긴다.
// URP Lit의 프로퍼티 이름(_BaseColor, _EmissionColor 등)을 그대로 써서 기존 MaterialPropertyBlock 색 연출과 호환된다.
Shader "Team05/Boss/Dissolve Lit"
{
    Properties
    {
        [Header(Surface)]
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        _Metallic("Metallic", Range(0, 1)) = 0
        _Smoothness("Smoothness", Range(0, 1)) = 0.5
        [HDR] _EmissionColor("Emission Color", Color) = (0, 0, 0, 1)

        [Header(Dissolve)]
        _DissolveAmount("Dissolve Amount", Range(0, 1)) = 0
        _NoiseScale("Noise Scale (Object Space)", Float) = 0.35
        _DirectionWeight("Direction Weight", Range(0, 1)) = 0.4
        [ToggleUI] _DissolveFromTop("Dissolve From Top", Float) = 1
        _DissolveHeightRange("Height Range From Pivot (World, x=Bottom y=Top)", Vector) = (-4.6, 5.2, 0, 0)

        [Header(Edge)]
        _EdgeWidth("Edge Width", Range(0.001, 0.3)) = 0.05
        [HDR] _EdgeColor("Edge Color", Color) = (6, 3.2, 0.8, 1)
        _EdgeCharColor("Edge Char Color", Color) = (0.05, 0.03, 0.02, 1)

        [Header(Render)]
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "TransparentCutout"
            "Queue" = "AlphaTest"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        // 모든 Pass가 같은 레이아웃을 써야 SRP Batcher가 유지된다.
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Metallic;
            half _Smoothness;
            half4 _EmissionColor;
            float _DissolveAmount;
            float _NoiseScale;
            float _DirectionWeight;
            float _DissolveFromTop;
            float4 _DissolveHeightRange;
            float _EdgeWidth;
            half4 _EdgeColor;
            half4 _EdgeCharColor;
            float _Cull;
        CBUFFER_END

        float3 DissolveHash3(float3 p)
        {
            p = float3(dot(p, float3(127.1, 311.7, 74.7)),
                       dot(p, float3(269.5, 183.3, 246.1)),
                       dot(p, float3(113.5, 271.9, 124.6)));
            return -1.0 + 2.0 * frac(sin(p) * 43758.5453123);
        }

        // 3D 그라디언트 노이즈, 대략 [-1, 1]
        float DissolveGradientNoise(float3 p)
        {
            float3 i = floor(p);
            float3 f = frac(p);
            float3 u = f * f * (3.0 - 2.0 * f);

            float n000 = dot(DissolveHash3(i + float3(0, 0, 0)), f - float3(0, 0, 0));
            float n100 = dot(DissolveHash3(i + float3(1, 0, 0)), f - float3(1, 0, 0));
            float n010 = dot(DissolveHash3(i + float3(0, 1, 0)), f - float3(0, 1, 0));
            float n110 = dot(DissolveHash3(i + float3(1, 1, 0)), f - float3(1, 1, 0));
            float n001 = dot(DissolveHash3(i + float3(0, 0, 1)), f - float3(0, 0, 1));
            float n101 = dot(DissolveHash3(i + float3(1, 0, 1)), f - float3(1, 0, 1));
            float n011 = dot(DissolveHash3(i + float3(0, 1, 1)), f - float3(0, 1, 1));
            float n111 = dot(DissolveHash3(i + float3(1, 1, 1)), f - float3(1, 1, 1));

            float nx00 = lerp(n000, n100, u.x);
            float nx10 = lerp(n010, n110, u.x);
            float nx01 = lerp(n001, n101, u.x);
            float nx11 = lerp(n011, n111, u.x);
            return lerp(lerp(nx00, nx10, u.y), lerp(nx01, nx11, u.y), u.z);
        }

        // 3옥타브 노이즈를 [0, 1]로 펴서 반환한다.
        float DissolveNoise01(float3 p)
        {
            float sum = DissolveGradientNoise(p) * 0.5714;
            sum += DissolveGradientNoise(p * 2.03 + 17.1) * 0.2857;
            sum += DissolveGradientNoise(p * 4.07 + 41.7) * 0.1429;
            return saturate(sum * 1.1 + 0.5);
        }

        // 0에 가까울수록 먼저 사라지는 값.
        // 노이즈는 오브젝트 공간이라 애니메이션 중에도 몸에 붙어 있고,
        // 높이는 오브젝트 피벗(스킨드 메시는 루트 본) 기준 월드 Y라 쓰러지는 모션에서도 위아래 의미가 유지된다.
        float DissolveValue(float3 positionOS, float3 positionWS)
        {
            float noise = DissolveNoise01(positionOS * _NoiseScale);
            float pivotY = GetObjectToWorldMatrix()._m13;
            float range = max(_DissolveHeightRange.y - _DissolveHeightRange.x, 1e-4);
            float height01 = saturate((positionWS.y - pivotY - _DissolveHeightRange.x) / range);
            height01 = lerp(height01, 1.0 - height01, _DissolveFromTop);
            float value = lerp(noise, height01, _DirectionWeight);

            // 노이즈 값은 대부분 0.25~0.75에 몰려 있으므로, 섞은 값을 0~1로 다시 펴서
            // _DissolveAmount가 시간에 따라 고르게 진행되게 한다.
            float low = (1.0 - _DirectionWeight) * 0.25;
            float high = _DirectionWeight + (1.0 - _DirectionWeight) * 0.75;
            return saturate((value - low) / max(high - low, 1e-4));
        }

        // 사라질 픽셀은 버리고, 경계 띠의 세기(0~1)를 반환한다.
        // 기본 알파(_BaseColor.a)와 무관하게 동작한다.
        half DissolveClip(float3 positionOS, float3 positionWS)
        {
            float width = max(_EdgeWidth, 1e-4);
            // Amount 0이면 경계 띠도 보이지 않고, 1이면 전부 사라진다.
            float cutoff = lerp(-width, 1.001, _DissolveAmount);
            float value = DissolveValue(positionOS, positionWS);
            clip(value - cutoff);
            return (half)smoothstep(0.0, 1.0, 1.0 - saturate((value - cutoff) / width));
        }
        ENDHLSL

        Pass
        {
            Name "DissolveForward"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull [_Cull]
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DissolveVertex
            #pragma fragment DissolveFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                float3 normalWS : TEXCOORD3;
                half fogFactor : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DissolveVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positionInputs.positionCS;
                output.positionWS = positionInputs.positionWS;
                output.positionOS = input.positionOS.xyz;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = ComputeFogFactor(positionInputs.positionCS.z);
                return output;
            }

            half4 DissolveFragment(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half edge = DissolveClip(input.positionOS, input.positionWS);

                // Cull Off로 뚫린 구멍 안쪽(뒷면)이 보일 때 노멀을 뒤집는다.
                float3 normalWS = NormalizeNormalPerPixel(input.normalWS);
                normalWS = IS_FRONT_VFACE(face, normalWS, -normalWS);

                half4 baseSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);

                SurfaceData surface = (SurfaceData)0;
                // 경계 바로 안쪽은 그을린 색으로 어둡게 만든다.
                surface.albedo = lerp(baseSample.rgb * _BaseColor.rgb, _EdgeCharColor.rgb, edge);
                surface.alpha = 1.0;
                surface.metallic = _Metallic;
                surface.smoothness = _Smoothness;
                surface.occlusion = 1.0;
                surface.normalTS = half3(0, 0, 1);
                surface.emission = _EmissionColor.rgb + _EdgeColor.rgb * edge;

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.positionCS = input.positionCS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    inputData.shadowCoord = ComputeScreenPos(TransformWorldToHClip(input.positionWS));
                #else
                    inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #endif
                inputData.fogCoord = input.fogFactor;
                inputData.bakedGI = SampleSH(normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                half4 color = UniversalFragmentPBR(inputData, surface);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                color.a = 1.0;
                return color;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            Cull [_Cull]
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DissolveShadowVertex
            #pragma fragment DissolveDepthFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 positionOS : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings DissolveShadowVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                output.positionCS = ApplyShadowClamping(positionCS);
                output.positionWS = positionWS;
                output.positionOS = input.positionOS.xyz;
                return output;
            }

            half4 DissolveDepthFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                DissolveClip(input.positionOS, input.positionWS);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            Cull [_Cull]
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DissolveDepthVertex
            #pragma fragment DissolveDepthFragment
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 positionOS : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DissolveDepthVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.positionOS = input.positionOS.xyz;
                return output;
            }

            half4 DissolveDepthFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                DissolveClip(input.positionOS, input.positionWS);
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormalsOnly"
            Tags { "LightMode" = "DepthNormalsOnly" }
            Cull [_Cull]
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DissolveDepthNormalsVertex
            #pragma fragment DissolveDepthNormalsFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 positionOS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DissolveDepthNormalsVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.positionOS = input.positionOS.xyz;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 DissolveDepthNormalsFragment(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                DissolveClip(input.positionOS, input.positionWS);

                float3 normalWS = normalize(input.normalWS);
                normalWS = IS_FRONT_VFACE(face, normalWS, -normalWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 octNormalWS = PackNormalOctQuadEncode(normalWS);
                    float2 remappedOctNormalWS = saturate(octNormalWS * 0.5 + 0.5);
                    half3 packedNormalWS = PackFloat2To888(remappedOctNormalWS);
                    return half4(packedNormalWS, 0.0);
                #else
                    return half4(NormalizeNormalPerPixel(normalWS), 0.0);
                #endif
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
