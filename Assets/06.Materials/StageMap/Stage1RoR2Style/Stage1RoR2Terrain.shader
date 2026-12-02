// 1구역 룩데브(Stage1_RoR2Style) 지형 셰이더.
// 큰 둥근 지형 덩어리에 쓰는 방식: 월드 노말로 윗면은 풀, 옆면은 바위를 나누고(트라이플래너 대신 절차 노이즈),
// 풀 가장자리에 밝은 테두리를 두며, 바위는 휘어진 지층 + 큰 붓터치 노이즈로 칠한다. 노말맵은 쓰지 않는다.
// 조명은 팀의 Readability 계열(툰 램프·그림자색·안개·추가 광원)을 그대로 따른다.
Shader "Team05/StageMap/Stage1RoR2Terrain"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (1,1,1,1)
        _StyleTint("Style Tint", Color) = (1,1,1,1)
        _StyleSaturation("Style Saturation", Range(0,2)) = 1
        _ShadowColor("Cool Shadow", Color) = (0.16,0.25,0.40,1)
        _LightColor("Lit Face", Color) = (1,1,0.85,1)
        _ShadeThreshold("Shade Threshold", Range(-1,1)) = 0.22
        _ShadeSoftness("Shade Softness", Range(0.01,0.8)) = 0.25
        _Midtone("Middle Tone", Range(0,1)) = 0.55
        _AmbientStrength("Ambient Fill", Range(0,1)) = 0.4
        _RimColor("Edge Color", Color) = (0.4,0.75,0.8,1)
        _RimStrength("Edge Strength", Range(0,1)) = 0.06
        _RimPower("Edge Tightness", Range(1,10)) = 4

        [Header(Grass Tops)]
        _GrassLight("Grass Light", Color) = (0.50,0.64,0.36,1)
        _GrassDark("Grass Dark", Color) = (0.30,0.44,0.30,1)
        _GrassLip("Grass Edge Highlight", Color) = (0.62,0.74,0.42,1)
        _GrassStart("Grass Starts At Normal Y", Range(0,1)) = 0.62
        _GrassEnd("Grass Full At Normal Y", Range(0,1)) = 0.78
        _GrassEdgeNoise("Grass Edge Breakup", Range(0,0.5)) = 0.22
        _BakedGrass("Use Baked Grass Cap (Vertex R)", Range(0,1)) = 1
        _UplandLight("Upland Grass Light (Vertex G)", Color) = (0.62,0.70,0.40,1)
        _UplandDark("Upland Grass Dark (Vertex G)", Color) = (0.44,0.54,0.32,1)
        _GroundSplat("Grass Patch Map (R)", 2D) = "gray" {}
        _GroundSplatRect("Patch Map World XZ Origin / Size", Vector) = (-88,-88,176,176)
        _PatchDarken("Dark Patch Amount", Range(0,1)) = 0.35

        [Header(Rock Sides)]
        _RockLight("Rock Light", Color) = (0.36,0.45,0.50,1)
        _RockDark("Rock Dark", Color) = (0.17,0.24,0.30,1)
        _MossColor("Rock Moss", Color) = (0.26,0.40,0.32,1)
        _StrataScale("Strata Bands Per Metre", Float) = 0.9
        _StrataWarp("Strata Warp", Range(0,3)) = 1.2
        _MossAmount("Moss On Rock", Range(0,1)) = 0.35

        [Header(Painterly)]
        _PaintScale("Paint Blotch Scale", Float) = 0.07
        _PaintStrength("Paint Blotch Strength", Range(0,0.5)) = 0.16
        _LowTint("Low Ground Tint", Color) = (0.70,0.86,0.92,1)
        _LowTintHeight("Low Tint Below Height", Float) = 1.5

        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 200
        Cull [_Cull]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        TEXTURE2D(_GroundSplat); SAMPLER(sampler_GroundSplat);

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _StyleTint, _ShadowColor, _LightColor, _RimColor;
            half4 _GrassLight, _GrassDark, _GrassLip, _UplandLight, _UplandDark, _RockLight, _RockDark, _MossColor, _LowTint;
            float4 _GroundSplatRect;
            half _StyleSaturation, _ShadeThreshold, _ShadeSoftness, _Midtone, _AmbientStrength, _RimStrength, _RimPower;
            half _GrassStart, _GrassEnd, _GrassEdgeNoise, _PatchDarken, _BakedGrass;
            float _StrataScale, _StrataWarp, _PaintScale, _LowTintHeight;
            half _MossAmount, _PaintStrength;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            half4 color : COLOR;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            half3 normalWS : TEXCOORD1;
            half fogFactor : TEXCOORD2;
            half4 color : TEXCOORD3;
            UNITY_VERTEX_INPUT_INSTANCE_ID
            UNITY_VERTEX_OUTPUT_STEREO
        };

        Varyings StageVertex(Attributes input)
        {
            Varyings output = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_TRANSFER_INSTANCE_ID(input, output);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
            output.positionCS = position.positionCS;
            output.positionWS = position.positionWS;
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            output.fogFactor = ComputeFogFactor(position.positionCS.z);
            output.color = input.color;
            return output;
        }
        ENDHLSL

        Pass
        {
            Name "StylizedForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex StageVertex
            #pragma fragment StageFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fog
            // 데칼(AoE 경고 등)이 렌더링 레이어로 받는 면을 가릴 수 있게 메시 렌더링 레이어를 기록한다
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            float Hash3(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float Noise3(float3 x)
            {
                float3 i = floor(x), f = frac(x);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(Hash3(i + float3(0,0,0)), Hash3(i + float3(1,0,0)), f.x),
                                 lerp(Hash3(i + float3(0,1,0)), Hash3(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(Hash3(i + float3(0,0,1)), Hash3(i + float3(1,0,1)), f.x),
                                 lerp(Hash3(i + float3(0,1,1)), Hash3(i + float3(1,1,1)), f.x), f.y), f.z);
            }

            float Fbm3(float3 x)
            {
                return Noise3(x) * 0.55 + Noise3(x * 2.13 + 11.7) * 0.3 + Noise3(x * 4.71 + 3.1) * 0.15;
            }

            half4 StageFragment(Varyings input
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
                ) : SV_Target
            {
                #ifdef _WRITE_RENDERING_LAYERS
                    outRenderingLayers = EncodeMeshRenderingLayer();
                #endif
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 p = input.positionWS;
                half3 normal = NormalizeNormalPerPixel(input.normalWS);

                // ---- 붓터치 같은 큰 얼룩
                float blotch = Fbm3(p * _PaintScale);
                float fine = Noise3(p * 0.9 + 5.3);

                // ---- 윗면 풀
                half grassMask = smoothstep(_GrassStart, _GrassEnd, normal.y + (fine - 0.5) * _GrassEdgeNoise + (blotch - 0.5) * 0.12);
                // 높이맵에서 미리 구운 풀 덮개(고원 윗선을 따라 매끈함)를 우선 쓴다. 정점 노말로 가르면 격자 톱니가 생긴다.
                half baked = smoothstep(0.32h, 0.62h, input.color.r + (fine - 0.5h) * 0.1h);
                grassMask = lerp(grassMask, baked, _BakedGrass);
                half splat = SAMPLE_TEXTURE2D(_GroundSplat, sampler_GroundSplat, (p.xz - _GroundSplatRect.xy) / _GroundSplatRect.zw).r;
                half patch = smoothstep(0.35h, 0.55h, splat);
                half3 grass = lerp(_GrassDark.rgb, _GrassLight.rgb, saturate(blotch * 1.3 - 0.15));
                grass *= lerp(1.0h - _PatchDarken, 1.0h, patch);
                // 고원·언덕 윗면은 바닥과 다른 풀색으로 칠해 표면이 이어져 보이지 않게 한다 (정점 G = 고지대).
                half3 upland = lerp(_UplandDark.rgb, _UplandLight.rgb, saturate(blotch * 1.3 - 0.15));
                grass = lerp(grass, upland, input.color.g);
                half lip = smoothstep(0.25h, 0.55h, grassMask) * (1.0h - smoothstep(0.55h, 0.9h, grassMask));
                grass = lerp(grass, _GrassLip.rgb, lip * 0.75h);

                // ---- 옆면 바위: 휘어진 지층 + 큰 얼룩 + 위를 향한 면의 이끼
                float warp = Fbm3(p * 0.11) * _StrataWarp * 4.0;
                float band = frac((p.y + warp) * _StrataScale);
                half strata = smoothstep(0.0h, 0.12h, band) * (1.0h - smoothstep(0.75h, 1.0h, band));
                // 지층은 은은하게만 남기고 큰 얼룩이 주가 되게 한다 (규칙적인 줄무늬 = 돌담처럼 보임).
                float rockBlotch = Fbm3(p * float3(0.16, 0.35, 0.16) + 21.0);
                half3 rock = lerp(_RockDark.rgb, _RockLight.rgb, saturate(rockBlotch * 0.9h + strata * 0.18h + blotch * 0.25h - 0.2h));
                rock *= lerp(0.92h, 1.06h, fine);
                half moss = smoothstep(0.25h, 0.6h, normal.y + (blotch - 0.5h) * 0.5h) * _MossAmount;
                rock = lerp(rock, _MossColor.rgb, moss);
                rock *= lerp(0.75h, 1.0h, saturate(normal.y + 1.0h));   // 아래를 향한 면은 어둡게

                half3 albedo = lerp(rock, grass, grassMask);
                albedo *= 1.0h + (blotch - 0.5h) * 2.0h * _PaintStrength;
                albedo *= lerp(_LowTint.rgb, half3(1,1,1), smoothstep(-0.5h, _LowTintHeight, p.y));
                albedo *= _BaseColor.rgb * _StyleTint.rgb;
                half luminance = dot(albedo, half3(0.2126h, 0.7152h, 0.0722h));
                albedo = max(0, lerp(luminance.xxx, albedo, _StyleSaturation));

                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 shadowCoord = ComputeScreenPos(TransformWorldToHClip(p));
                #else
                    float4 shadowCoord = TransformWorldToShadowCoord(p);
                #endif
                Light sun = GetMainLight(shadowCoord);
                half diffuse = dot(normal, sun.direction);
                half edge = max(_ShadeSoftness, fwidth(diffuse));
                half mid = smoothstep(-0.25 - edge, -0.25 + edge, diffuse);
                half bright = smoothstep(_ShadeThreshold - edge, _ShadeThreshold + edge, diffuse);
                half ramp = lerp(0.0h, _Midtone, mid);
                ramp = lerp(ramp, 1.0h, bright) * sun.shadowAttenuation;
                AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(input.positionCS));
                half3 lighting = lerp(_ShadowColor.rgb, _LightColor.rgb * sun.color, ramp * ao.directAmbientOcclusion);
                half3 color = albedo * (lighting + max(0, SampleSH(normal)) * _AmbientStrength) * ao.indirectAmbientOcclusion;

                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = p;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                    #if USE_CLUSTER_LIGHT_LOOP
                        [loop] for (uint lightIndex = 0u; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
                        {
                            CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
                            Light light = GetAdditionalLight(lightIndex, p, half4(1,1,1,1));
                            half ndotl = saturate(dot(normal, light.direction));
                            color += albedo * light.color * lerp(ndotl, smoothstep(0.1, 0.6, ndotl), 0.35) * light.distanceAttenuation * light.shadowAttenuation * ao.directAmbientOcclusion;
                        }
                    #endif
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light light = GetAdditionalLight(lightIndex, p, half4(1,1,1,1));
                        half ndotl = saturate(dot(normal, light.direction));
                        color += albedo * light.color * lerp(ndotl, smoothstep(0.1, 0.6, ndotl), 0.35) * light.distanceAttenuation * light.shadowAttenuation * ao.directAmbientOcclusion;
                    LIGHT_LOOP_END
                #endif

                half3 view = GetWorldSpaceNormalizeViewDir(p);
                half rim = pow(1.0h - saturate(dot(normal, view)), _RimPower);
                color += _RimColor.rgb * rim * _RimStrength;
                return half4(MixFog(color, input.fogFactor), 1);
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
            half4 StageDepthFragment(Varyings input) : SV_Target { return 0; }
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
            half StageDepthFragment(Varyings input) : SV_Target { return input.positionCS.z; }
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
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            half4 StageNormalsFragment(Varyings input
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
                ) : SV_Target
            {
                #ifdef _WRITE_RENDERING_LAYERS
                    outRenderingLayers = EncodeMeshRenderingLayer();
                #endif
                float3 normal = NormalizeNormalPerPixel(input.normalWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 octNormal = PackNormalOctQuadEncode(normal);
                    return half4(PackFloat2To888(saturate(octNormal * 0.5 + 0.5)), 0);
                #else
                    return half4(normal, 0);
                #endif
            }
            ENDHLSL
        }
    }
    Fallback Off
}
