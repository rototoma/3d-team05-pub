Shader "Team05/StageMap/RoR2GroundGrass"
{
    Properties
    {
        [MainTexture] _BaseMap("Color Atlas", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1,1,1,1)
        _StyleTint("Style Tint", Color) = (1,1,1,1)
        _StyleSaturation("Style Saturation", Range(0,2)) = 1
        _TextureWeight("Texture Weight", Range(0,1)) = 1
        _ShadowColor("Cool Shadow", Color) = (0.16,0.25,0.40,1)
        _LightColor("Lit Face", Color) = (1,1,0.85,1)
        _ShadeThreshold("Shade Threshold", Range(-1,1)) = 0.22
        _ShadeSoftness("Shade Softness", Range(0.01,0.5)) = 0.12
        _Midtone("Middle Tone", Range(0,1)) = 0.55
        _AmbientStrength("Ambient Fill", Range(0,1)) = 0.22
        _RimColor("Edge Color", Color) = (0.3,0.7,0.8,1)
        _RimStrength("Edge Strength", Range(0,3)) = 0.08
        _RimPower("Edge Tightness", Range(1,10)) = 4
        [HDR] _EmissionColor("Emission", Color) = (0,0,0,1)
        _Cutoff("Alpha Cutoff", Range(0,1)) = 0.5
        [Toggle(_ALPHATEST_ON)] _AlphaClip("Alpha Clip", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 200
        Cull [_Cull]

        // One material layout for every pass keeps SRP Batcher compatibility.
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _StyleTint;
            half4 _ShadowColor;
            half4 _LightColor;
            half4 _RimColor;
            half4 _EmissionColor;
            half _ShadeThreshold;
            half _ShadeSoftness;
            half _Midtone;
            half _AmbientStrength;
            half _RimStrength;
            half _RimPower;
            half _Cutoff;
            half _StyleSaturation;
            half _TextureWeight;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            half4 color : COLOR;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            half3 normalWS : TEXCOORD1;
            float2 uv : TEXCOORD2;
            half fogFactor : TEXCOORD3;
            half4 color : TEXCOORD4;
            UNITY_VERTEX_INPUT_INSTANCE_ID
            UNITY_VERTEX_OUTPUT_STEREO
        };

        Varyings StageVertex(Attributes input)
        {
            Varyings output = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_TRANSFER_INSTANCE_ID(input, output);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            // Alpha holds blade height. Roots remain fixed in every render pass.
            input.positionOS.x += sin(_Time.y*1.6 + input.positionOS.x*0.7 + input.positionOS.z*0.5) * input.color.a * 0.035;
            output.color = input.color;
            VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
            output.positionCS = position.positionCS;
            output.positionWS = position.positionWS;
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
            output.fogFactor = ComputeFogFactor(position.positionCS.z);
            return output;
        }

        half4 StageAlbedo(float2 uv)
        {
            half4 textureColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
            half4 color = half4(lerp(half3(1,1,1), textureColor.rgb, _TextureWeight), textureColor.a) * _BaseColor;
            #if defined(_ALPHATEST_ON)
                clip(color.a - _Cutoff);
            #endif
            return color;
        }
        ENDHLSL

        // Deferred scenes render this material in their forward-only stage.
        Pass
        {
            Name "StylizedForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex StageVertex
            #pragma fragment StageFragment
            // Decal Layers가 켜져 있으면 URP가 이 패스에서 렌더링 레이어를 함께 기록하게 한다.
            // 기록하지 않으면 렌더링 레이어가 0이 되어 Decal Receiver 레이어를 요구하는 데칼(AoE 경고 등)이 그려지지 않는다
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fog

            half4 StageFragmentColor(Varyings input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 albedo = StageAlbedo(input.uv).rgb * _StyleTint.rgb * input.color.rgb;
                half luminance = dot(albedo, half3(0.2126, 0.7152, 0.0722));
                albedo = max(0, lerp(luminance.xxx, albedo, _StyleSaturation));
                half3 normal = NormalizeNormalPerPixel(input.normalWS);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 shadowCoord = ComputeScreenPos(TransformWorldToHClip(input.positionWS));
                #else
                    float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #endif
                Light sun = GetMainLight(shadowCoord);
                half diffuse = dot(normal, sun.direction);
                half edge = max(_ShadeSoftness, fwidth(diffuse));
                half mid = smoothstep(-0.25-edge, -0.25+edge, diffuse);
                half bright = smoothstep(_ShadeThreshold-edge, _ShadeThreshold+edge, diffuse);
                half ramp = lerp(0.0h, _Midtone, mid);
                ramp = lerp(ramp, 1.0h, bright) * sun.shadowAttenuation;
                AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(input.positionCS));
                half3 lighting = lerp(_ShadowColor.rgb, _LightColor.rgb * sun.color, ramp * ao.directAmbientOcclusion);
                half3 color = albedo * (lighting + max(0, SampleSH(normal)) * _AmbientStrength) * ao.indirectAmbientOcclusion;

                // C clustered light support: URP's official directional + LIGHT_LOOP_BEGIN path.
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = input.positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                    #if USE_CLUSTER_LIGHT_LOOP
                        [loop] for (uint lightIndex = 0u; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
                        {
                            CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
                            Light light = GetAdditionalLight(lightIndex, input.positionWS, half4(1,1,1,1));
                            half ndotl = saturate(dot(normal, light.direction));
                            half lit = lerp(ndotl, smoothstep(0.1,0.6,ndotl), 0.35);
                            color += albedo * light.color * lit * light.distanceAttenuation * light.shadowAttenuation * ao.directAmbientOcclusion;
                        }
                    #endif
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light light = GetAdditionalLight(lightIndex, input.positionWS, half4(1,1,1,1));
                        half ndotl = saturate(dot(normal, light.direction));
                        half lit = lerp(ndotl, smoothstep(0.1,0.6,ndotl), 0.35);
                        color += albedo * light.color * lit * light.distanceAttenuation * light.shadowAttenuation * ao.directAmbientOcclusion;
                    LIGHT_LOOP_END
                #endif

                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half rim = pow(1.0h - saturate(dot(normal, view)), _RimPower);
                // Subtle environment edge; character/gimmick materials can raise the strength.
                color += _RimColor.rgb * rim * _RimStrength * lerp(0.35h, 1.0h, saturate(diffuse));
                color += _EmissionColor.rgb;
                return half4(MixFog(color, input.fogFactor), 1);
            }

            // StageFragmentColor의 결과를 내보내고, 필요하면 렌더링 레이어도 함께 기록한다
            void StageFragment(Varyings input
                , out half4 outColor : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
                outColor = StageFragmentColor(input);
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = EncodeMeshRenderingLayer();
            #endif
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex StageShadowVertex
            #pragma fragment StageDepthFragment
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightDirection;
            float3 _LightPosition;
            Varyings StageShadowVertex(Attributes input)
            {
                Varyings output = StageVertex(input);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 direction = normalize(_LightPosition - output.positionWS);
                #else
                    float3 direction = _LightDirection;
                #endif
                output.positionCS = TransformWorldToHClip(ApplyShadowBias(output.positionWS, output.normalWS, direction));
                output.positionCS = ApplyShadowClamping(output.positionCS);
                return output;
            }
            half4 StageDepthFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                StageAlbedo(input.uv);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex StageVertex
            #pragma fragment StageDepthFragment
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            half StageDepthFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                StageAlbedo(input.uv);
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormalsOnly"
            Tags { "LightMode"="DepthNormalsOnly" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex StageVertex
            #pragma fragment StageNormalsFragment
            // Decal Layers가 켜져 있으면 URP가 이 패스에서 렌더링 레이어를 함께 기록하게 한다.
            // 기록하지 않으면 렌더링 레이어가 0이 되어 Decal Receiver 레이어를 요구하는 데칼(AoE 경고 등)이 그려지지 않는다
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 StageNormalsFragmentColor(Varyings input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                StageAlbedo(input.uv);
                float3 normal = NormalizeNormalPerPixel(input.normalWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 octNormal = PackNormalOctQuadEncode(normal);
                    return half4(PackFloat2To888(saturate(octNormal * 0.5 + 0.5)), 0);
                #else
                    return half4(normal, 0);
                #endif
            }

            // StageNormalsFragmentColor의 결과를 내보내고, 필요하면 렌더링 레이어도 함께 기록한다
            void StageNormalsFragment(Varyings input
                , out half4 outNormalWS : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
                outNormalWS = StageNormalsFragmentColor(input);
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = EncodeMeshRenderingLayer();
            #endif
            }
            ENDHLSL
        }
    }
    Fallback Off
}
