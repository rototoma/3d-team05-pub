// 폭발 충격파의 공간 왜곡 링 파티클 셰이더
// URP Opaque Texture를 링 모양으로 바깥쪽으로 밀어내고 노이즈로 일렁이게 해서 다시 그린다
// 링 부분은 R·B 채널을 방사 방향으로 반대로 어긋나게 샘플해 색수차(chromatic aberration)를 낸다 (왜곡이 잘 보이게)
// 불빛 링보다 먼저 그려서(Queue Transparent-10) 불빛 링은 가리지 않는다. Opaque Texture에는 불투명 물체만 있으므로 투명 이펙트는 왜곡되지 않는다
// Opaque Texture가 꺼진 파이프라인(Mobile)에서는 LandingHeatHazeGuard가 이 오브젝트를 꺼 둔다
// 링이 퍼지는 반경은 파티클 Size over Lifetime이 담당하고, 이 셰이더는 링 두께와 세기 감쇠만 계산한다
//
// 파티클 렌더러 Custom Vertex Streams 필요 : Position, Color, UV(TEXCOORD0.xy), StableRandom.x(TEXCOORD0.z), AgePercent(TEXCOORD0.w)
Shader "Explosion/ShockwaveDistortion"
{
    Properties
    {
        [NoScaleOffset] _NoiseTex("Noise Texture", 2D) = "gray" {}
        _RingRadius("Ring Radius", Range(0, 1)) = 0.8
        _RingWidth("Ring Width", Range(0.01, 1)) = 0.25
        _WidthEnd("Ring Width Multiplier At End", Range(0, 1)) = 0.4
        _RadialStrength("Radial Push (screen height ratio)", Range(0, 0.1)) = 0.02
        _NoiseStrength("Noise Wobble (screen height ratio)", Range(0, 0.05)) = 0.006
        _NoiseScale("Noise Scale", Float) = 2.5
        _NoiseSpeed("Noise Scroll Speed", Float) = 0.6
        _FadePower("Fade Power", Range(0.1, 8)) = 1.5
        _ChromaticStrength("Chromatic Aberration (screen height ratio)", Range(0, 0.03)) = 0.006
        // 깊이 테스트를 하면 링 쿼드가 바닥·주변 물체에 잘려(빌보드 아래 절반이 땅에 묻힘) 왜곡이 끊겨 보인다
        // Always면 화면상 링 위치의 모든 것을 일렁이게 한다 (앞에 있는 물체도 같이 일렁임)
        // 숄더뷰 카메라는 낮은 각도로 보므로 바닥에 누운 링은 납작해져 거의 안 보인다. 프리팹에서는 카메라를 향한 빌보드로 쓴다
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest("Depth Test (Always면 서 있는 물체도 왜곡)", Float) = 8
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Pass
        {
            Name "ShockwaveDistortion"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest [_ZTest]
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);

            CBUFFER_START(UnityPerMaterial)
            float _RingRadius, _RingWidth, _WidthEnd;
            float _RadialStrength, _NoiseStrength, _NoiseScale, _NoiseSpeed, _FadePower, _ChromaticStrength, _ZTest;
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
                float2 uv = i.uv.xy;
                float seed = i.uv.z * 17.0;
                float age = i.uv.w;

                float2 centered = uv - 0.5;
                float r = length(centered) * 2.0;

                // 링 마스크 : 수명이 지날수록 두께가 얇아지고 세기가 줄어든다
                float width = _RingWidth * lerp(1.0, _WidthEnd, age);
                float band = saturate(1.0 - abs(r - _RingRadius) / width);
                float mask = smoothstep(0.0, 1.0, band);
                mask *= pow(saturate(1.0 - age), _FadePower) * i.color.a;

                // 파티클 UV의 방사 방향을 화면 픽셀 방향으로 바꾼다 (UV 미분의 역행렬 사용)
                // 수평 링을 비스듬히 봐도 화면에서 링 바깥쪽으로 밀리도록 하기 위함
                float2 uvDir = centered / max(length(centered), 1e-4);
                float2 dUVdx = ddx(uv);
                float2 dUVdy = ddy(uv);
                float det = dUVdx.x * dUVdy.y - dUVdy.x * dUVdx.y;
                float2 pixelDir = float2(dUVdy.y * uvDir.x - dUVdy.x * uvDir.y,
                                         -dUVdx.y * uvDir.x + dUVdx.x * uvDir.y) * (det < 0.0 ? -1.0 : 1.0);
                pixelDir /= max(length(pixelDir), 1e-4);

                // 노이즈 일렁임 (두 번 샘플해서 x, y 오프셋을 따로 만든다)
                float2 noiseUV = uv * _NoiseScale + seed;
                float scroll = _Time.y * _NoiseSpeed;
                float nx = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, noiseUV + float2(scroll, 0.0)).r * 2.0 - 1.0;
                float ny = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, noiseUV * 1.37 + float2(0.0, -scroll) + 0.5).r * 2.0 - 1.0;

                float2 offsetPixels = (pixelDir * _RadialStrength + float2(nx, ny) * _NoiseStrength) * _ScreenParams.y * mask;

                // 픽셀 단위 오프셋을 화면 UV 단위로 바꾼다
                float2 suv = i.screenPos.xy / i.screenPos.w;
                float2 offset = ddx(suv) * offsetPixels.x + ddy(suv) * offsetPixels.y;

                // 색수차 : R은 바깥쪽, B는 안쪽으로 어긋나게 샘플한다. 링 마스크만큼만 벌어진다
                float2 chromaPixels = pixelDir * _ChromaticStrength * _ScreenParams.y * mask;
                float2 chroma = ddx(suv) * chromaPixels.x + ddy(suv) * chromaPixels.y;

                float3 scene;
                scene.r = SampleSceneColor(suv + offset + chroma).r;
                scene.g = SampleSceneColor(suv + offset).g;
                scene.b = SampleSceneColor(suv + offset - chroma).b;

                // 경계가 보이지 않도록 마스크 바깥은 원래 화면과 같은 색을 낸다 (알파로 페이드)
                return half4(scene, saturate(mask * 4.0));
            }
            ENDHLSL
        }
    }
}
