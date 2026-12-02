// Dedicated graphic adapter. Source: Assets/09.VisualEffects/LightBeam/Shaders/LightBeamLine.shader
// 광선 한가운데의 뚜렷한 레이저 선. LineRenderer(정렬 View, 텍스처 모드 Stretch)에 입힌다.
// 항상 카메라를 향하기 때문에 광선 방향에서 봐도(플레이어 시점) 가운데 밝은 선이 보인다.
// uv.x = 길이 방향(0 = 오브 쪽, 1 = 끝), uv.y = 폭 방향(0.5가 중심). 일직선이고 흔들리지 않는다.
Shader "Team05/VFX/Graphic/BeamLine"
{
    Properties
    {
        _VfxStyleTint("Style Tint", Color) = (1,1,1,1)
        _VfxStyleBrightness("Style Brightness", Range(0,3)) = 1.25
        _VfxStyleSaturation("Style Saturation", Range(0,2)) = 0.9
        _VfxStyleStrength("Graphic Style Strength", Range(0,1)) = 1
        _VfxBands("Value Bands", Range(2,6)) = 3
        _VfxEdgeThreshold("Contour Threshold", Range(0.01,0.6)) = 0.16
        _VfxEdgeSoftness("Contour Softness", Range(0.005,0.15)) = 0.025
        _VfxGlow("Soft Glow", Range(0,0.5)) = 0.08
        _VfxRingWidth("Orb Ring Width", Range(0.01,0.1)) = 0.035
        _VfxPulse("Orb Pulse", Range(0,0.4)) = 0.16
        [HDR] _CoreColor("Core color", Color) = (1.0, 0.97, 0.88, 1)
        [HDR] _EdgeColor("Edge color", Color) = (1.0, 0.7, 0.2, 1)
        _Intensity("Intensity", Range(0, 12)) = 4
        _CoreWidth("Core width (0-1)", Range(0.02, 1)) = 0.22
        _EdgeFalloff("Edge falloff", Range(1, 30)) = 8
        _EdgeAmount("Edge brightness", Range(0, 2)) = 0.6
        _Length("Beam length (m)", Float) = 16.2
        _ScrollSpeed("Streak scroll speed", Range(0, 40)) = 18
        _StreakAmount("Streak amount", Range(0, 1)) = 0.25
        _FadeIn("Fade in (0-1)", Range(0, 0.3)) = 0.01
        _FadeOut("Fade out start (0-1)", Range(0.3, 1)) = 0.9
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }

        Pass
        {
            Name "Line"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _CoreColor;
                float4 _EdgeColor;
                float _Intensity, _CoreWidth, _EdgeFalloff, _EdgeAmount, _Length, _ScrollSpeed, _StreakAmount;
                float _FadeIn, _FadeOut;
                float4 _VfxStyleTint;
    float _VfxStyleBrightness, _VfxStyleSaturation, _VfxStyleStrength, _VfxBands;
    float _VfxEdgeThreshold, _VfxEdgeSoftness, _VfxGlow, _VfxRingWidth, _VfxPulse;
CBUFFER_END
#include "VfxGraphic.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float VNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float u = input.uv.x;
                float d = abs(input.uv.y * 2.0 - 1.0);     // 0 = 중심, 1 = 가장자리
                float x = u * _Length;
                float t = _Time.y * _ScrollSpeed;

                // 가운데 뚜렷한 흰 선과 그 둘레의 얇은 금빛 번짐. 길이 방향으로 아주 약한 빛줄기만 흐른다.
                float streak = lerp(1.0, 0.7 + 0.6 * VNoise(float2(x * 0.6 - t, 1.7)), _StreakAmount);
                float core = exp(-pow(d / _CoreWidth, 2.0) * 2.0);
                float edge = exp(-d * _EdgeFalloff) * saturate(1.0 - d);

                float3 col = (_CoreColor.rgb * core + _EdgeColor.rgb * edge * _EdgeAmount) * streak;

                float ends = smoothstep(0.0, max(_FadeIn, 0.0001), u) * (1.0 - smoothstep(_FadeOut, 1.0, u));
                col *= ends * _Intensity * input.color.rgb * input.color.a;
                return half4(VfxGraphicRGB(col), 1);
            }
            ENDHLSL
        }
    }
}
