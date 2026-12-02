// Dedicated graphic adapter. Source: Assets/09.VisualEffects/LightBeam/Shaders/LightBeamParticle.shader
// 광선 주변 전기·불꽃 파티클용 가산 셰이더. 텍스처 없이 가장자리가 부드러운 빛을 그린다.
// _Radial = 0: 폭 방향(uv.y)만 부드럽게(트레일용), 1: 중심에서 사방으로 부드럽게(불꽃·스트레치 빌보드용).
Shader "Team05/VFX/Graphic/BeamParticle"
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
        [HDR] _Tint("Tint", Color) = (1, 1, 1, 1)
        _Intensity("Intensity", Range(0, 12)) = 3
        _Sharpness("Sharpness", Range(0.5, 12)) = 3
        [Toggle] _Radial("Radial (billboard)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }

        Pass
        {
            Name "Particle"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Intensity, _Sharpness, _Radial;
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
                float2 c = input.uv * 2.0 - 1.0;
                float across = exp(-c.y * c.y * _Sharpness);
                float radial = exp(-dot(c, c) * _Sharpness);
                float shape = lerp(across, radial, _Radial);

                float3 col = _Tint.rgb * input.color.rgb * input.color.a * shape * _Intensity;
                return half4(VfxGraphicRGB(col), 1);
            }
            ENDHLSL
        }
    }
}
