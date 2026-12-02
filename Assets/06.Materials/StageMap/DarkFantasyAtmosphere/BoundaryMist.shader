Shader "Team05/StageMap/BoundaryMist"
{
    Properties
    {
        _FogColor("Mist Color", Color) = (0.33,0.42,0.49,1)
        _Density("Density Per Meter", Range(0,0.5)) = 0.14666667
        _InnerStart("Inner Edge Start (relative to boundary)", Float) = 0.8
        _InnerEnd("Full Density Edge", Float) = 9
        _OuterStart("Outer Fade Start", Float) = 20
        _OuterEnd("Outer Fade End", Float) = 38
        _HeightFalloff("Height Falloff", Float) = 16
        _MaxHeight("Top Fade Height", Float) = 27
        _FlowSpeed("Drift Speed", Range(0,1)) = 0.08
    }
    SubShader
    {
        // Render before regular transparent combat VFX so their bright contours remain clear.
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-50" }
        Pass
        {
            Name "BoundaryMist"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            ZWrite Off
            ZTest Always
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _FogColor;
                float _Density, _InnerStart, _InnerEnd, _OuterStart, _OuterEnd;
                float _HeightFalloff, _MaxHeight, _FlowSpeed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            float DensityAt(float3 p)
            {
                // The existing 92m chamfered-octagon boundary: |x|<=46, |z|<=46, |x|+|z|<=80.
                float edge = max(max(abs(p.x)-46, abs(p.z)-46), (abs(p.x)+abs(p.z)-80)*0.70710678);
                // Never generate local mist density inside the playable octagon.
                if (edge <= 0) return 0;
                float innerStart = max(0, _InnerStart);
                float inner = smoothstep(innerStart, max(innerStart+0.1, _InnerEnd), edge);
                float outer = 1-smoothstep(_OuterStart, max(_OuterStart+0.1, _OuterEnd), edge);
                float height = smoothstep(-2, 1.5, p.y) * exp(-max(p.y-3, 0)/max(_HeightFalloff, 0.1));
                height *= 1-smoothstep(_MaxHeight-5, _MaxHeight, p.y);
                float drift = _Time.y * _FlowSpeed;
                float billow = 0.85 + 0.15*sin(p.x*0.19+p.z*0.12+drift)*sin(p.y*0.23-p.z*0.14-drift*0.7);
                return inner * outer * height * billow * _Density;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS);
                float rawDepth = SampleSceneDepth(uv);
                #if UNITY_REVERSED_Z
                    float nearDepth = 1;
                #else
                    float nearDepth = UNITY_NEAR_CLIP_VALUE;
                    rawDepth = lerp(UNITY_NEAR_CLIP_VALUE, 1, rawDepth);
                #endif
                // Per-pixel near-plane origin supports both shoulder and orthographic overview cameras.
                float3 origin = ComputeWorldSpacePosition(uv, nearDepth, UNITY_MATRIX_I_VP);
                float3 opaque = ComputeWorldSpacePosition(uv, rawDepth, UNITY_MATRIX_I_VP);
                float3 direction = normalize(input.positionWS-origin);
                float opaqueDistance = max(0, dot(opaque-origin, direction));
                float3 localOrigin = TransformWorldToObject(origin);
                float3 localDirection = TransformWorldToObjectDir(direction, false);
                float3 reciprocal = rcp(localDirection + 0.000001);
                float3 a = (-0.5-localOrigin)*reciprocal;
                float3 b = (0.5-localOrigin)*reciprocal;
                float3 nearBox = min(a,b), farBox = max(a,b);
                float start = max(0, max(max(nearBox.x,nearBox.y),nearBox.z));
                float end = min(opaqueDistance, min(min(farBox.x,farBox.y),farBox.z));

                // Jump across the guaranteed-clear inner square before doing any expensive samples.
                float clearStart = max(0, _InnerStart);
                float clearHalf = min(46+clearStart, 40+clearStart*0.70710678)-0.1;
                if (max(abs(origin.x),abs(origin.z)) < clearHalf)
                {
                    float2 border = lerp(-clearHalf, clearHalf, step(0, direction.xz));
                    float2 exitInner = (border-origin.xz)/(direction.xz+0.000001);
                    start = max(start, min(exitInner.x,exitInner.y));
                }
                if (end <= start) discard;
                const int steps = 32;
                float stride = (end-start)/steps;
                float transmission = 1;
                [loop] for (int i=0; i<steps; i++)
                {
                    float3 p = origin+direction*(start+(i+0.5)*stride);
                    transmission *= exp(-DensityAt(p)*stride);
                    if (transmission < 0.02) break;
                }
                half opacity = 1-transmission;
                return half4(_FogColor.rgb*opacity,opacity);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
