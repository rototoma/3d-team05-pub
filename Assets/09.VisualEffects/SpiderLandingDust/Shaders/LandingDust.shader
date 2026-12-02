// 착지 먼지 파티클용 알파 블렌드 셰이더 (텍스처 없음)
// _Shape 0 = 뭉게 먼지 덩어리, 1 = 바닥에 깔리는 고리, 2 = 작은 흙 알갱이
// 노이즈 도메인 워프로 먼지 결이 계속 일렁이고, 나이(AgePercent)가 들수록 가장자리부터 흩어진다
//
// 파티클 렌더러 Custom Vertex Streams 필요 : Position, Color, UV(TEXCOORD0.xy), StableRandom.x(TEXCOORD0.z), AgePercent(TEXCOORD0.w)
Shader "SpiderLandingDust/Dust"
{
    Properties
    {
        _Color("Lit Color", Color) = (0.62, 0.61, 0.6, 1)
        _ShadowColor("Shadow Color", Color) = (0.33, 0.32, 0.31, 1)
        [Enum(Puff,0,Ring,1,Speck,2)]_Shape("Shape", Float) = 0
        _NoiseScale("Noise Scale", Float) = 3.2
        _WarpStrength("Warp Strength (일렁임 세기)", Range(0, 0.4)) = 0.12
        _WarpSpeed("Warp Speed (일렁임 속도)", Float) = 1.4
        _Density("Density", Range(0, 2)) = 1
        _Dissolve("Dissolve By Age", Range(0, 1)) = 0.55
        _RingRadius("Ring Radius", Range(0, 0.5)) = 0.36
        _RingWidth("Ring Width", Range(0.01, 0.5)) = 0.14
        [Toggle(_SOFTPARTICLES_ON)]_SoftParticles("Soft Particles", Float) = 1
        _SoftFade("Soft Fade Distance", Float) = 0.6
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Pass
        {
            Name "LandingDust"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _SOFTPARTICLES_ON
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "LandingDustNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _Color, _ShadowColor;
            float _Shape, _NoiseScale, _WarpStrength, _WarpSpeed, _Density, _Dissolve;
            float _RingRadius, _RingWidth, _SoftFade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float4 uv : TEXCOORD0; // xy = UV, z = StableRandom.x, w = AgePercent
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
                float seed = i.uv.z * 37.0;
                float age = saturate(i.uv.w);
                float t = _Time.y * _WarpSpeed;

                // 일렁임 : 시간에 따라 흐르는 노이즈로 UV를 비튼다
                float2 warp = LD_Warp(i.uv.xy * 2.2 + seed, t);
                float2 uv = i.uv.xy + warp * _WarpStrength;
                float2 c = uv - 0.5;
                float r = length(c) * 2.0;

                float n = LD_Fbm(uv * _NoiseScale + seed + float2(0.0, -t * 0.35));
                float density;
                float shadeMask;

                if (_Shape < 0.5)
                {
                    // 뭉게 먼지 : 둥근 덩어리를 노이즈로 깎고, 늙을수록 성기게 흩어진다
                    float body = saturate(1.0 - r);
                    density = body * 1.6 - 0.45 + (n - 0.5) * 1.1 - age * _Dissolve;
                    // 위쪽은 밝고 아래쪽은 어둡게 (빛을 받는 듯한 부피감)
                    shadeMask = saturate(0.35 + c.y * 1.2 + (n - 0.5) * 0.9);
                }
                else if (_Shape < 1.5)
                {
                    // 바닥 고리 : 안쪽은 비고 가장자리에 먼지가 몰린 원형 띠
                    float band = 1.0 - abs(r * 0.5 - _RingRadius) / _RingWidth;
                    float inner = smoothstep(0.0, _RingRadius * 2.0, r) * 0.35;
                    density = saturate(band) * 1.5 + inner - 0.35 + (n - 0.5) * 1.2 - age * _Dissolve;
                    shadeMask = saturate(0.4 + (n - 0.5) * 1.4);
                }
                else
                {
                    // 흙 알갱이 : 작고 단단한 점
                    density = saturate(1.0 - r) * 3.0 - 1.2;
                    shadeMask = saturate(0.3 + c.y);
                }

                float alpha = smoothstep(0.0, 0.45, density) * _Density * i.color.a;

                #if defined(_SOFTPARTICLES_ON)
                    // 바닥과 겹치는 부분을 부드럽게 (딱딱한 교차선 제거)
                    float2 suv = i.screenPos.xy / i.screenPos.w;
                    float sceneZ = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                    float fragZ = i.screenPos.w;
                    alpha *= saturate((sceneZ - fragZ) / max(_SoftFade, 1e-3));
                #endif

                float3 col = lerp(_ShadowColor.rgb, _Color.rgb, shadeMask) * i.color.rgb;
                return half4(col, saturate(alpha));
            }
            ENDHLSL
        }
    }
}
