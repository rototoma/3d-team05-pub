Shader "Team05/Boss Arena/Stone"
{
    Properties
    {
        _BaseColor ("Stone", Color) = (0.29, 0.34, 0.44, 1)
        _InlayColor ("Inlay", Color) = (0.83, 0.53, 0.22, 1)
        _FloorPattern ("Arena Floor Pattern", Range(0, 1)) = 0
        _Glow ("Inlay Glow", Range(0, 2)) = 0.40
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float4 _InlayColor;
            float _FloorPattern;
            float _Glow;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            // Decal Layers가 켜져 있으면 URP가 이 패스에서 렌더링 레이어를 함께 기록하게 할 수 있다(MSAA 끔일 때)
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float3 position : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.world = TransformObjectToWorld(input.position);
                output.position = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.uv = input.uv;
                return output;
            }

            float Hash(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Line(float distance, float width)
            {
                return 1.0 - smoothstep(width, width + max(0.004, fwidth(distance)), distance);
            }

            void Frag(Varyings input
                , out half4 outColor : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = EncodeMeshRenderingLayer();
            #endif

                float3 n = normalize(input.normal);
                float weather = 0.5 + 0.5 * sin(input.world.x * 0.47 + sin(input.world.z * 0.51))
                    * sin(input.world.y * 0.59 + input.world.z * 0.67);
                float grain = Hash(floor(input.world * 20.0));
                float3 albedo = _BaseColor.rgb * (0.83 + weather * 0.26 + grain * 0.14);

                // The floor mesh supplies local XZ coordinates so the design follows the prefab.
                float2 p = input.uv;
                float distance = length(p);
                float angle = atan2(p.y, p.x + 1e-5) + 3.14159265;
                float ring = floor(distance / 4.8);
                float sector = angle * (12.0 / 6.2831853) + ring * 0.5;
                float radialJoint = abs(frac(sector + 0.5) - 0.5) * distance * 0.5236;
                float crossJoint = abs(frac(distance / 4.8 + 0.5) - 0.5) * 4.8;
                float joints = max(Line(radialJoint, 0.038) * smoothstep(4.5, 5.0, distance),
                    Line(crossJoint, 0.044) * smoothstep(4.5, 5.0, distance));
                float slab = Hash(float3(floor(sector + 0.5), ring, 1.0));
                albedo *= lerp(1.0, (0.91 + slab * 0.16) * (1.0 - joints * 0.43), _FloorPattern);

                float inlay = max(Line(abs(distance - 27.7), 0.060), Line(abs(distance - 28.25), 0.026));
                inlay = max(inlay, Line(abs(distance - 4.5), 0.044) * 0.64);
                float mark = abs(frac(angle * (8.0 / 6.2831853) + 0.5) - 0.5) * distance;
                inlay = max(inlay, Line(mark, 0.071) * smoothstep(24.8, 25.0, distance)
                    * (1.0 - smoothstep(27.55, 27.65, distance)));
                inlay *= _FloorPattern;

                Light key = GetMainLight(TransformWorldToShadowCoord(input.world));
                float3 ambient = max(SampleSH(n), float3(0.13, 0.17, 0.26));
                float3 lighting = ambient + key.color * saturate(dot(n, key.direction)) * key.shadowAttenuation;
                outColor = half4(lerp(albedo, _InlayColor.rgb, inlay * 0.5) * lighting
                    + _InlayColor.rgb * inlay * _Glow, 1);
            }
            ENDHLSL
        }

        // 깊이 사전 패스용. 없으면 사전 패스를 쓸 때 바닥이 깊이 텍스처에 빠져 Decal이 투영될 표면이 없다
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag

            struct Attributes
            {
                float3 position : POSITION;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
            };

            Varyings DepthVert(Attributes input)
            {
                Varyings output;
                output.position = TransformObjectToHClip(input.position);
                return output;
            }

            half DepthFrag(Varyings input) : SV_Target
            {
                return input.position.z;
            }
            ENDHLSL
        }

        // 깊이·법선 사전 패스용. Decal Layers 판정에 쓰는 렌더링 레이어도 여기서 기록한다(MSAA 켬일 때 등)
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex DepthNormalsVert
            #pragma fragment DepthNormalsFrag
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            struct Attributes
            {
                float3 position : POSITION;
                float3 normal : NORMAL;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 normal : TEXCOORD0;
            };

            Varyings DepthNormalsVert(Attributes input)
            {
                Varyings output;
                output.position = TransformObjectToHClip(input.position);
                output.normal = TransformObjectToWorldNormal(input.normal);
                return output;
            }

            void DepthNormalsFrag(Varyings input
                , out half4 outNormalWS : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
                outNormalWS = half4(NormalizeNormalPerPixel(input.normal), 0.0);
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
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
    }
    Fallback Off
}
