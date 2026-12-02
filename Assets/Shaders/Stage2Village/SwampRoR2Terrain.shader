// 2구역(가라앉은 마을 늪) RoR2 방식 지형 셰이더.
// - 조명: 팀 소품 셰이더(Team05/StageMap/ReadabilityStylized)와 같은 2단 툰 램프 + 그림자색 + 림을 써서 지형과 소품이 같은 빛을 받게 한다.
// - 면 나누기: 바닥(진흙) / 고원 윗면(이끼, 가장 밝음) / 경사 벽(어두운 젖은 흙)을 높이·월드 노말로 부드럽게 나눈다.
// - 표면: 텍스처·노말맵 없이 절차 노이즈(큰 붓터치 얼룩, 젖은 진흙 얼룩, 이끼 덩어리, 벽의 세로 물자국)만 쓴다.
// - 반사(광택)는 쓰지 않는다(성능·가독성).
Shader "Team05/Stage2Village/SwampRoR2Terrain"
{
    Properties
    {
        [Header(Style)]
        _BaseColor("Base Color", Color) = (1,1,1,1)
        _StyleTint("Style Tint", Color) = (1,1,1,1)
        _StyleSaturation("Style Saturation", Range(0,2)) = 0.9

        [Header(Lighting Same As ReadabilityStylized)]
        _ShadowColor("Shadow Color", Color) = (0.29,0.31,0.34,1)
        _LightColor("Lit Face", Color) = (0.9,0.9,0.9,1)
        _ShadeThreshold("Shade Threshold", Range(-1,1)) = 0.3
        _ShadeSoftness("Shade Softness", Range(0.01,0.8)) = 0.2
        _Midtone("Middle Tone", Range(0,1)) = 0.52
        _AmbientStrength("Ambient Fill", Range(0,1)) = 0.45
        _RimColor("Edge Color", Color) = (0.55,0.62,0.6,1)
        _RimStrength("Edge Strength", Range(0,1)) = 0.04
        _RimPower("Edge Tightness", Range(1,10)) = 4

        [Header(Floor Mud)]
        _MudDark("Mud Dark", Color) = (0.25,0.23,0.18,1)
        _MudLight("Mud Light", Color) = (0.44,0.38,0.27,1)
        _MudMoss("Mud Moss Patch (unused)", Color) = (0.36,0.39,0.24,1)
        _MudPatternColor("Mud Dark Patch", Color) = (0.22,0.21,0.15,1)
        _PatternMap("Existing Pattern (G)", 2D) = "gray" {}
        _PatternScale("Pattern World Scale", Float) = 0.032
        _PatternWeight("Mud Dark Patch Weight", Range(0,1)) = 0.5
        _PatternScale2("Second Patch Scale Multiplier", Float) = 2.3
        _BlotchScale("Blotch Scale", Float) = 0.06
        _BlotchStrength("Blotch Strength", Range(0,1)) = 0.6

        [Header(Wet Mud)]
        _WetColor("Wet Mud", Color) = (0.17,0.18,0.14,1)
        _WetAmount("Wet Patch Amount", Range(0,1)) = 0.35
        _WetScale("Wet Patch Scale", Float) = 0.11
        _WetFlatStart("Wet Only Above Normal Y (start)", Range(0.8,1)) = 0.955
        _WetFlatEnd("Wet Only Above Normal Y (full)", Range(0.8,1)) = 0.985

        [Header(Upland Tops)]
        _UplandDark("Upland Moss Shade", Color) = (0.37,0.42,0.24,1)
        _UplandLight("Upland Moss", Color) = (0.50,0.53,0.29,1)
        _UplandStart("Upland Starts At Height", Float) = 0.8
        _UplandEnd("Upland Full At Height", Float) = 1.5
        _UplandStrength("Upland Strength", Range(0,1)) = 1
        _ClumpScale("Moss Clump Scale", Float) = 0.45
        _ClumpStrength("Moss Clump Strength", Range(0,1)) = 0.35
        _UplandPatternWeight("Upland Dark Moss Pattern", Range(0,1)) = 0.45

        [Header(Slope Walls)]
        _WallDark("Wall Shade", Color) = (0.24,0.23,0.17,1)
        _WallLight("Wall Dry", Color) = (0.35,0.32,0.25,1)
        _WallStart("Wall Below Normal Y", Range(0,1)) = 0.6
        _WallEnd("Top Above Normal Y", Range(0,1)) = 0.84
        _LipColor("Top Edge Highlight", Color) = (0.60,0.62,0.38,1)
        _LipStrength("Top Edge Strength", Range(0,1)) = 0.5
        _FootDark("Wall Foot Darkening", Range(0,1)) = 0.3

        [Header(Water Line)]
        _WaterLevel("Water Level", Float) = 0.04
        _WaterBand("Wet Band Height (0 = off)", Float) = 0
        _WaterBandColor("Wet Band Color", Color) = (0.17,0.19,0.15,1)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 200

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        TEXTURE2D(_PatternMap); SAMPLER(sampler_PatternMap);

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _StyleTint, _ShadowColor, _LightColor, _RimColor;
            half4 _MudDark, _MudLight, _MudMoss, _MudPatternColor, _WetColor;
            half4 _UplandDark, _UplandLight, _WallDark, _WallLight, _LipColor, _WaterBandColor;
            half _StyleSaturation, _ShadeThreshold, _ShadeSoftness, _Midtone, _AmbientStrength, _RimStrength, _RimPower;
            float _PatternScale, _PatternWeight, _BlotchScale, _BlotchStrength;
            float _WetAmount, _WetScale, _WetFlatStart, _WetFlatEnd, _PatternScale2;
            float _UplandStart, _UplandEnd, _UplandStrength, _ClumpScale, _ClumpStrength, _UplandPatternWeight;
            float _WallStart, _WallEnd, _LipStrength, _FootDark;
            float _WaterLevel, _WaterBand;
        CBUFFER_END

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
            half3 normalWS : TEXCOORD1;
            half fogFactor : TEXCOORD2;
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
            // Decal Layers가 켜져 있으면 URP가 이 패스에서 렌더링 레이어를 함께 기록하게 한다(MSAA 끔일 때).
            // 기록하지 않으면 렌더링 레이어가 0이 되어 Decal Receiver 레이어를 요구하는 데칼(AoE 경고 등)이 바닥에 그려지지 않는다
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            // 2D 값 노이즈(해시 4번). 지형은 대부분 수평이라 3D 노이즈(해시 8번)보다 절반 가볍게 쓴다
            float Hash2(float2 q)
            {
                q = frac(q * float2(123.34, 456.21));
                q += dot(q, q + 45.32);
                return frac(q.x * q.y);
            }

            float Noise2(float2 x)
            {
                float2 i = floor(x), f = frac(x);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash2(i), Hash2(i + float2(1,0)), f.x), lerp(Hash2(i + float2(0,1)), Hash2(i + float2(1,1)), f.x), f.y);
            }

            float Fbm2(float2 x)
            {
                return Noise2(x) * 0.55 + Noise2(x * 2.13 + 11.7) * 0.3 + Noise2(x * 4.71 + 3.1) * 0.15;
            }

            float Fbm2Lite(float2 x)
            {
                return Noise2(x) * 0.65 + Noise2(x * 2.31 + 5.9) * 0.35;
            }

            void StageFragment(Varyings input
                , out half4 outColor : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 p = input.positionWS;
                half3 normal = NormalizeNormalPerPixel(input.normalWS);

                // ---- 공통 노이즈: 큰 붓터치 / 잔노이즈 (높이를 조금 섞어 벽에서도 늘어지지 않게)
                float2 q = p.xz + p.y * float2(0.37, -0.29);
                float blotch = Fbm2(q * _BlotchScale);
                float fine = Noise2(q * 0.9 + 5.3);

                half uplandMask = smoothstep(_UplandStart, _UplandEnd, p.y + (fine - 0.5h) * 0.35h) * _UplandStrength;
                half wall = 1.0h - smoothstep(_WallStart, _WallEnd, normal.y + (fine - 0.5h) * 0.12h);

                // ---- 바닥 진흙: 큰 얼룩으로 밝고 어두운 진흙 + 기존 무늬를 경계가 번진 짙은 얼룩으로
                half3 mud = 0;
                half wet = 0;
                [branch] if (uplandMask < 0.999h)
                {
                    half mudT = saturate((blotch - 0.5h) * 2.2h * _BlotchStrength + 0.5h);
                    mud = lerp(_MudDark.rgb, _MudLight.rgb, mudT);
                    // 큰 얼룩 + 다른 크기·원점의 두 번째 얼룩을 겹쳐 맨 흙 면적을 줄인다
                    half pattern = SAMPLE_TEXTURE2D(_PatternMap, sampler_PatternMap, p.xz * _PatternScale).g;
                    pattern = smoothstep(0.3h, 0.6h, pattern);
                    half pattern2 = SAMPLE_TEXTURE2D(_PatternMap, sampler_PatternMap, p.xz * _PatternScale * _PatternScale2 + float2(0.71, 0.13)).g;
                    pattern = max(pattern, smoothstep(0.35h, 0.62h, pattern2) * 0.8h);
                    mud = lerp(mud, _MudPatternColor.rgb, pattern * _PatternWeight);

                    // 젖은 진흙 얼룩(색조는 녹갈 쪽으로 어둡게) — 명도만 흔들면 언덕처럼 보인다
                    float wetN = Fbm2Lite(p.xz * _WetScale + 31.0);
                    wet = smoothstep(0.6h - _WetAmount * 0.3h, 0.68h - _WetAmount * 0.3h, wetN) * (1.0h - uplandMask * 0.8h);
                    // 물은 평평한 곳에만 고인다: 경사로·둔덕 비탈에는 젖은 얼룩을 두지 않는다
                    wet *= smoothstep(_WetFlatStart, _WetFlatEnd, normal.y);
                }

                // ---- 고원 윗면: 가장 밝은 이끼 + 둥근 이끼 덩어리 + 짙은 이끼 얼룩
                half3 upland = 0;
                [branch] if (uplandMask > 0.001h)
                {
                    float clump = Fbm2Lite(p.xz * _ClumpScale + 7.0);
                    half clumpMask = smoothstep(0.5h, 0.62h, clump);
                    upland = lerp(_UplandDark.rgb, _UplandLight.rgb, saturate(blotch * 1.3h - 0.15h));
                    upland = lerp(upland, upland * 1.25h, clumpMask * _ClumpStrength);
                    // 바닥과 같은 무늬를 크기·원점을 어긋나게 해 짙은 이끼 얼룩으로 깔아 밋밋함을 깬다(바닥 무늬와 이어지지 않음)
                    half umask = SAMPLE_TEXTURE2D(_PatternMap, sampler_PatternMap, p.xz * _PatternScale * 1.37 + float2(0.31, 0.57)).g;
                    umask = smoothstep(0.3h, 0.6h, umask);
                    upland = lerp(upland, _UplandDark.rgb * 0.8h, umask * _UplandPatternWeight);
                }

                half3 top = lerp(mud, upland, uplandMask);
                top = lerp(top, _WetColor.rgb, wet);

                // ---- 경사 벽: 세로로 흐르는 물자국(수평 좌표 합 + 늘린 높이)
                half3 albedo = top;
                [branch] if (wall > 0.001h)
                {
                    float streak = Fbm2Lite(float2((p.x + p.z) * 0.35, p.y * 0.12));
                    half3 wallColor = lerp(_WallDark.rgb, _WallLight.rgb, saturate(streak * 1.2h - 0.1h + blotch * 0.2h));
                    wallColor *= lerp(0.8h, 1.0h, saturate(normal.y + 1.0h));     // 아래를 향한 면은 어둡게
                    albedo = lerp(top, wallColor, wall);
                }

                // ---- 고원 윗선 밝은 테두리 / 벽 발치 어두운 띠
                half lip = saturate(wall * (1.0h - wall) * 4.0h) * (1.0h - wall * 0.5h) * uplandMask;
                albedo = lerp(albedo, _LipColor.rgb, lip * _LipStrength);
                half foot = (1.0h - smoothstep(0.05h, 0.7h, p.y)) * smoothstep(0.05h, 0.45h, wall);
                albedo *= 1.0h - foot * _FootDark;

                // ---- 물가 젖은 띠(수위 위 일정 높이, 윗선을 노이즈로 흔든다)
                half band = 0;
                if (_WaterBand > 0)
                {
                    band = 1.0h - smoothstep(_WaterLevel + _WaterBand * 0.6h, _WaterLevel + _WaterBand, p.y + (fine - 0.5h) * _WaterBand * 0.5h);
                    albedo = lerp(albedo, _WaterBandColor.rgb, band);
                }

                // ---- 스타일 색 보정
                albedo *= _BaseColor.rgb * _StyleTint.rgb;
                half luminance = dot(albedo, half3(0.2126h, 0.7152h, 0.0722h));
                albedo = max(0, lerp(luminance.xxx, albedo, _StyleSaturation));

                // ---- 조명 (ReadabilityStylized와 동일)
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 shadowCoord = ComputeScreenPos(TransformWorldToHClip(p));
                #else
                    float4 shadowCoord = TransformWorldToShadowCoord(p);
                #endif
                Light sun = GetMainLight(shadowCoord);
                half diffuse = dot(normal, sun.direction);
                half edge = max(_ShadeSoftness, fwidth(diffuse));
                half mid = smoothstep(-0.25h - edge, -0.25h + edge, diffuse);
                half bright = smoothstep(_ShadeThreshold - edge, _ShadeThreshold + edge, diffuse);
                half ramp = lerp(0.0h, _Midtone, mid);
                ramp = lerp(ramp, 1.0h, bright) * sun.shadowAttenuation;
                AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(input.positionCS));
                half3 lighting = lerp(_ShadowColor.rgb, _LightColor.rgb * sun.color, ramp * ao.directAmbientOcclusion);
                half3 color = albedo * (lighting + max(0, SampleSH(normal)) * _AmbientStrength) * ao.indirectAmbientOcclusion;

                half3 view = GetWorldSpaceNormalizeViewDir(p);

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
                            half lit = lerp(ndotl, smoothstep(0.1, 0.6, ndotl), 0.35);
                            color += albedo * light.color * lit * light.distanceAttenuation * light.shadowAttenuation * ao.directAmbientOcclusion;
                        }
                    #endif
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light light = GetAdditionalLight(lightIndex, p, half4(1,1,1,1));
                        half ndotl = saturate(dot(normal, light.direction));
                        half lit = lerp(ndotl, smoothstep(0.1, 0.6, ndotl), 0.35);
                        color += albedo * light.color * lit * light.distanceAttenuation * light.shadowAttenuation * ao.directAmbientOcclusion;
                    LIGHT_LOOP_END
                #endif

                half rim = pow(1.0h - saturate(dot(normal, view)), _RimPower);
                color += _RimColor.rgb * rim * _RimStrength * lerp(0.35h, 1.0h, saturate(diffuse));
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = EncodeMeshRenderingLayer();
            #endif
                outColor = half4(MixFog(color, input.fogFactor), 1);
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
            // 깊이·법선 사전 패스를 쓸 때(MSAA 켬 등)는 렌더링 레이어를 여기서 기록한다
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            void StageNormalsFragment(Varyings input
                , out half4 outNormalWS : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 normal = NormalizeNormalPerPixel(input.normalWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 octNormal = PackNormalOctQuadEncode(normal);
                    outNormalWS = half4(PackFloat2To888(saturate(octNormal * 0.5 + 0.5)), 0);
                #else
                    outNormalWS = half4(normal, 0);
                #endif
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = EncodeMeshRenderingLayer();
            #endif
            }
            ENDHLSL
        }
    }
    Fallback Off
}
