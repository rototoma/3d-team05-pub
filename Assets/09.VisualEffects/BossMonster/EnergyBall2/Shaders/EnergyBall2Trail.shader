// 보스 Energy Ball 2 꼬리: EnergyBallTrail과 같은 일렁이는 반투명 꼬리를, 가운데가 밝은 본체에 맞춰 가운데 줄기를 더 하얗게 태운 버전
// 노이즈가 꼬리 쪽으로 흘러가며 가장자리를 일렁이게 하고, 가운데 줄기는 밝게, 꼬리 끝과 본체에 겹치는 머리 부분은 옅게 한다.
// 색은 Trail 정점 색(파티클 Start Color 상속)에서 받으므로 ParticleHueTint로 속성 색조를 바꿀 수 있다.
// Trail Texture Mode는 Stretch를 기준으로 한다(uv.x: 0 = 머리, 1 = 꼬리 끝).
Shader "BossMonster/EnergyBall2Trail"
{
    Properties
    {
        _Opacity("Opacity", Range(0, 1)) = 0.25
        _Intensity("Intensity", Range(0, 6)) = 1.4
        _HotWhite("Core Whiteness", Range(0, 1)) = 0.6
        _HeadFade("Head Fade Length (0~1)", Range(0, 0.5)) = 0.3
        _TailPower("Tail Fade Power", Range(0.2, 4)) = 1.3
        _TailWidth("Tail Width (head = 1)", Range(0, 1)) = 0.25
        _NoiseScaleU("Noise Scale (length)", Range(0.5, 20)) = 5
        _NoiseScaleV("Noise Scale (width)", Range(0.5, 10)) = 2
        _FlowSpeed("Flow Speed", Range(0, 10)) = 2
        _EdgeNoise("Edge Waviness", Range(0, 1.5)) = 0.35
        _Tongues("Flame Tongues", Range(0, 2)) = 0.3
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "EnergyBall2Trail"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../../../FireOrb/Shaders/FireOrbNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float _Opacity, _Intensity, _HotWhite, _HeadFade, _TailPower, _TailWidth;
            float _NoiseScaleU, _NoiseScaleV, _FlowSpeed, _EdgeNoise, _Tongues;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float u = saturate(i.uv.x);          // 0 = 머리, 1 = 꼬리 끝
                float v = i.uv.y * 2.0 - 1.0;        // -1 ~ 1, 가운데 0
                float t = _Time.y;

                // 꼬리 쪽으로 흘러가는 두 겹 노이즈
                float n1 = FO_Fbm(float3(u * _NoiseScaleU - t * _FlowSpeed, v * _NoiseScaleV, t * 0.6));
                float n2 = FO_Fbm(float3(u * _NoiseScaleU * 2.1 - t * _FlowSpeed * 1.4, v * _NoiseScaleV * 1.8 + 3.7, t * 0.9));
                float n = n1 * 0.65 + n2 * 0.45;

                // 꼬리로 갈수록 가늘어지는 폭, 가장자리는 노이즈로 일렁임
                float halfW = lerp(1.0, _TailWidth, u);
                float d = abs(v) + (n - 0.5) * _EdgeNoise * halfW;
                float body = 1.0 - smoothstep(halfW * 0.45, halfW, d);
                float core = 1.0 - smoothstep(0.0, halfW * 0.45, abs(v) + (n2 - 0.5) * 0.25 * halfW);

                // 바깥쪽은 노이즈가 높은 곳만 남아 불꽃 혀가 되고, 가운데 줄기는 끊기지 않게 유지한다
                float tongue = saturate(0.5 + (n - 0.45) * 2.5 * _Tongues);
                tongue = lerp(tongue, 1.0, core * 0.85);

                // 머리(본체와 겹치는 부분)와 꼬리 끝 페이드
                float lenFade = pow(1.0 - u, _TailPower) * smoothstep(0.0, max(_HeadFade, 1e-3), u);

                float I = body * tongue * lenFade;
                float3 baseCol = i.color.rgb;
                float3 col = lerp(baseCol, float3(1, 1, 1), core * _HotWhite) * I * _Intensity;
                float alpha = saturate(I * _Opacity) * i.color.a;
                return half4(col * i.color.a, alpha);
            }
            ENDHLSL
        }
    }
}
