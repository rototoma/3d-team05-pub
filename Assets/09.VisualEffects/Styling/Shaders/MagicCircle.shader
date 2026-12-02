// Dedicated graphic adapter. Source: Assets/09.VisualEffects/LightBeam/Shaders/LightBeamCircle.shader
// 레이저 발사 직전·중에 정면에 떠 있는 원형 마법진. 쿼드(Quad)에 입히고, 텍스처 없이 셰이더만으로 그린다.
// 굵은 고리(끊어진 호), 가는 안쪽 고리, 바깥 호, 눈금, 은은한 안쪽 빛으로 이루어지고 모두 서서히 회전한다.
Shader "Team05/VFX/Graphic/MagicCircle"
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
        [HDR] _Color("Color", Color) = (1.0, 0.85, 0.45, 1)
        _Intensity("Intensity", Range(0, 8)) = 2.5
        _Radius("Main ring radius (0-1)", Range(0.3, 0.98)) = 0.86
        _RingWidth("Ring width", Range(0.002, 0.05)) = 0.012
        _RotateSpeed("Rotate speed (rad/s)", Float) = 0.35
        _ArcCount("Main arc segments", Range(1, 12)) = 3
        _ArcFill("Main arc fill (0-1)", Range(0.1, 1)) = 0.82
        _OuterArcCount("Outer arc segments", Range(1, 12)) = 2
        _TickCount("Tick count", Range(0, 96)) = 36
        _TickWidth("Tick width (0-1)", Range(0.02, 0.6)) = 0.12
        _TickBrightness("Tick brightness", Range(0, 1.5)) = 0.4
        _HaloAmount("Ring halo", Range(0, 1)) = 0.1
        _InnerGlow("Inner glow", Range(0, 1)) = 0.12
        _PulseAmount("Pulse amount", Range(0, 1)) = 0.15
        _PulseSpeed("Pulse speed", Range(0, 10)) = 2.5
        _Opacity("Opacity", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }

        Pass
        {
            Name "Circle"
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
                float _Intensity, _Radius, _RingWidth, _RotateSpeed, _ArcCount, _ArcFill, _OuterArcCount;
                float _TickCount, _TickWidth, _TickBrightness, _InnerGlow, _HaloAmount, _PulseAmount, _PulseSpeed, _Opacity;
                float4 _VfxStyleTint;
    float _VfxStyleBrightness, _VfxStyleSaturation, _VfxStyleStrength, _VfxBands;
    float _VfxEdgeThreshold, _VfxEdgeSoftness, _VfxGlow, _VfxRingWidth, _VfxPulse;
CBUFFER_END
#include "VfxGraphic.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            // 반지름 r에서 R 위치의 가는 선(가우시안)
            float Ring(float r, float R, float w)
            {
                float d = (r - R) / w;
                return exp(-d * d);
            }

            // 각도 a를 count등분했을 때 앞쪽 fill 비율만 켜지는 호 마스크
            float ArcMask(float a, float count, float fill)
            {
                float s = frac(a / TWO_PI * count);
                return smoothstep(0.0, 0.02, s) * (1.0 - smoothstep(fill, fill + 0.02, s));
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                float r = length(p);
                float ang = atan2(p.y, p.x);
                float t = _Time.y;

                float rot = t * _RotateSpeed;
                float pulse = 1.0 + _PulseAmount * sin(t * _PulseSpeed);
                float R = _Radius;
                float w = _RingWidth;

                // 굵은 고리: 끊어진 호들이 한 방향으로 돈다.
                float mainRing = Ring(r, R, w) * ArcMask(ang + rot, _ArcCount, _ArcFill);
                // 가는 안쪽 고리: 끊김 없이 이어진다.
                float innerRing = Ring(r, R * 0.9, w * 0.45) * 0.7;
                // 바깥 호: 반대로 돈다.
                float outerArc = Ring(r, R * 1.07, w * 0.7) * ArcMask(ang - rot * 1.6, _OuterArcCount, 0.45) * 0.8;
                // 눈금: 두 고리 사이에서 돌아가는 짧은 선들
                float tickBand = smoothstep(R * 0.74, R * 0.76, r) * (1.0 - smoothstep(R * 0.83, R * 0.85, r));
                float tickMask = _TickCount > 0.5 ? smoothstep(_TickWidth + 0.06, _TickWidth, abs(frac((ang - rot * 0.6) / TWO_PI * _TickCount) - 0.5) * 2.0) : 0.0;
                float ticks = tickBand * tickMask * _TickBrightness;
                // 고리 둘레의 은은한 번짐과 안쪽 빛
                float halo = exp(-abs(r - R) * 9.0) * _HaloAmount;
                float fill = exp(-pow(r / R, 2.0) * 2.0) * _InnerGlow;

                float shape = (mainRing + innerRing + outerArc + ticks + halo + fill) * pulse;
                float edge = smoothstep(1.0, 0.9, r);

                float3 col = _Color.rgb * shape * edge * _Intensity * _Opacity;
                return half4(VfxGraphicRGB(col), 1);
            }
            ENDHLSL
        }
    }
}
