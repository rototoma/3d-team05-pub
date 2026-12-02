// 폭발 충격파의 색 불빛 링 파티클 셰이더 (Additive)
// 절차적 링 + 지나간 자리의 은은한 안쪽 잔광을 그린다. 노이즈 없이 매끄럽다
// 수명이 지날수록 링이 넓고 부드럽게 퍼지면서 은은하게 사라진다. 색은 HDR _Color × 파티클 색이므로 Bloom으로 빛난다
//
// 파티클 렌더러 Custom Vertex Streams 필요 : Position, Color, UV(TEXCOORD0.xy), StableRandom.x(TEXCOORD0.z), AgePercent(TEXCOORD0.w)
Shader "Explosion/ShockwaveGlowRing"
{
    Properties
    {
        [HDR] _Color("Color", Color) = (4.0, 2.6, 0.9, 1)
        _RingRadius("Ring Radius", Range(0, 1)) = 0.8
        _RingWidth("Ring Width", Range(0.01, 1)) = 0.1
        _WidthGrow("Ring Width Multiplier At End (부드럽게 퍼짐)", Range(1, 4)) = 2
        _InnerFill("Inner Afterglow", Range(0, 1)) = 0.12
        _InnerFillPower("Inner Afterglow Falloff", Range(0.5, 8)) = 3
        _CoreWhite("Ring Core Whiteness", Range(0, 2)) = 0.6
        _FadePower("Fade Power (클수록 일찍 사라짐)", Range(0.1, 8)) = 1.5
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Pass
        {
            Name "ShockwaveGlowRing"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float _RingRadius, _RingWidth, _WidthGrow, _InnerFill, _InnerFillPower, _CoreWhite, _FadePower;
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
            };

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
                float age = i.uv.w;
                float r = length(i.uv.xy - 0.5) * 2.0;

                // 링 본체 : 수명이 지날수록 넓고 부드러워진다
                float width = _RingWidth * lerp(1.0, _WidthGrow, age);
                float ring = smoothstep(0.0, 1.0, saturate(1.0 - abs(r - _RingRadius) / width));

                // 링 안쪽 잔광 : 중심은 비고 링에 가까울수록 밝다
                float inside = step(r, _RingRadius);
                float fill = pow(saturate(r / max(_RingRadius, 1e-4)), _InnerFillPower) * _InnerFill * inside;

                float shape = max(ring, fill);
                float fade = pow(saturate(1.0 - age), _FadePower);

                // 링 중심선은 흰빛을 더해 뜨겁게 (사라질수록 흰빛도 줄어든다)
                float3 col = _Color.rgb * i.color.rgb + pow(ring, 4.0) * _CoreWhite * fade * max(_Color.rgb, 1.0);
                col *= shape * fade * i.color.a;

                return half4(col, 0.0);
            }
            ENDHLSL
        }
    }
}
