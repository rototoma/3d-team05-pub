// 착지 충격 아지랑이(화면 왜곡) 파티클 셰이더
// URP Opaque Texture를 흔들어 그려 땅·배경이 일렁여 보이게 한다. 먼지보다 먼저 그려서(Queue Transparent-10) 먼지 자체는 가리지 않는다
// Opaque Texture가 꺼진 파이프라인(Mobile)에서는 LandingHeatHazeGuard가 이 오브젝트를 꺼 둔다
//
// 파티클 렌더러 Custom Vertex Streams 필요 : Position, Color, UV(TEXCOORD0.xy), StableRandom.x(TEXCOORD0.z), AgePercent(TEXCOORD0.w)
Shader "SpiderLandingDust/HeatHaze"
{
    Properties
    {
        [Enum(Blob,0,Ring,1)]_Shape("Shape", Float) = 0
        _Strength("Distortion Strength", Range(0, 0.1)) = 0.025
        _NoiseScale("Noise Scale", Float) = 4
        _Speed("Speed", Float) = 2.2
        _RingRadius("Ring Radius", Range(0, 0.5)) = 0.38
        _RingWidth("Ring Width", Range(0.01, 0.5)) = 0.12
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Pass
        {
            Name "LandingHeatHaze"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "LandingDustNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float _Shape, _Strength, _NoiseScale, _Speed, _RingRadius, _RingWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float4 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
                float4 uv : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
                o.screenPos = ComputeScreenPos(o.positionCS);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float seed = i.uv.z * 29.0;
                float r = length(i.uv.xy - 0.5) * 2.0;

                float mask;
                if (_Shape < 0.5)
                {
                    mask = smoothstep(1.0, 0.2, r);
                }
                else
                {
                    float band = 1.0 - abs(r * 0.5 - _RingRadius) / _RingWidth;
                    mask = smoothstep(0.0, 1.0, saturate(band));
                }

                mask *= i.color.a;

                float2 offset = LD_Warp(i.uv.xy * _NoiseScale + seed, _Time.y * _Speed) * _Strength * mask;
                float2 suv = i.screenPos.xy / i.screenPos.w;
                float3 scene = SampleSceneColor(suv + offset);

                // 경계가 보이지 않도록 마스크 바깥은 원래 화면과 같은 색을 낸다 (알파로 페이드)
                return half4(scene, saturate(mask * 4.0));
            }
            ENDHLSL
        }
    }
}
