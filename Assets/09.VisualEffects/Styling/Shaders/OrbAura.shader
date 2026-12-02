// Dedicated graphic adapter. Source: Assets/09.VisualEffects/FireOrb/Shaders/FireOrbAura.shader
// 불꽃 오브 아우라: 카메라를 향하는 쿼드에 그려지는 가장자리 화염 링
// 구체 실루엣(반지름 1) 바깥으로 위쪽이 더 긴 불꽃 혀가 피어오르고, 안쪽 가장자리는 타오르는 테두리로 빛난다.
Shader "Team05/VFX/Graphic/OrbAura"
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
        [HDR]_OuterColor("Outer Color (red)", Color) = (0.9, 0.04, 0.02, 1)
        [HDR]_MidColor("Mid Color (orange)", Color) = (1.5, 0.32, 0.07, 1)
        [HDR]_CoreColor("Core Color (yellow)", Color) = (1.9, 1.1, 0.45, 1)
        _QuadSize("Quad Size (world, scale 1)", Float) = 2.6
        _Radius("Orb Radius (world, scale 1)", Float) = 0.5
        _FlameLength("Flame Length (x radius)", Range(0.1, 2)) = 0.75
        _UpBias("Upward Flame Bias", Range(0, 2)) = 0.9
        _FlameSpeed("Flame Speed", Range(0, 6)) = 2.4
        _FlameScale("Flame Noise Scale", Range(0.5, 6)) = 2.4
        _InnerEdge("Inner Edge Glow", Range(0, 3)) = 0.9
        _Halo("Soft Halo", Range(0, 1)) = 0.15
        _Intensity("Intensity", Range(0, 4)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+1" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Pass
        {
            Name "FireOrbAura"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/09.VisualEffects/FireOrb/Shaders/FireOrbNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _OuterColor, _MidColor, _CoreColor;
            float _QuadSize, _Radius, _FlameLength, _UpBias, _FlameSpeed, _FlameScale, _InnerEdge, _Halo, _Intensity;
                float4 _VfxStyleTint;
    float _VfxStyleBrightness, _VfxStyleSaturation, _VfxStyleStrength, _VfxBands;
    float _VfxEdgeThreshold, _VfxEdgeSoftness, _VfxGlow, _VfxRingWidth, _VfxPulse;
CBUFFER_END
#include "VfxGraphic.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 p : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 center = TransformObjectToWorld(float3(0, 0, 0));
                float scale = length(unity_ObjectToWorld._m00_m10_m20);
                // 카메라 정면 빌보드 (부모가 회전해도 항상 화면을 향함)
                float3 right = UNITY_MATRIX_I_V._m00_m10_m20;
                float3 up = UNITY_MATRIX_I_V._m01_m11_m21;
                float2 local = (v.uv - 0.5) * _QuadSize;
                float3 pos = center + (right * local.x + up * local.y) * scale;
                o.positionCS = TransformWorldToHClip(pos);
                o.p = local / _Radius; // 구체 가장자리 = 1
                return o;
            }

            float3 Ramp(float x)
            {
                float3 c = lerp(_OuterColor.rgb, _MidColor.rgb, smoothstep(0.08, 0.5, x));
                return lerp(c, _CoreColor.rgb, smoothstep(0.55, 1.0, x));
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y * _FlameSpeed;
                float2 p = i.p;
                float r = length(p);
                float2 dir = p / max(r, 1e-4);
                float edge = r - 1.0;

                // 위로 피어오르는 노이즈 + 바깥으로 뻗는 노이즈
                float nRise = FO_Fbm(float3(p.x * _FlameScale, p.y * _FlameScale * 0.7 - t, _Time.y * 0.4));
                float nRad  = FO_Fbm(float3(dir * (_FlameScale * 1.3), r * 1.8 - t * 0.8));
                float n = nRise * 0.55 + nRad * 0.6;

                // 위쪽 불꽃이 더 길다
                float upness = saturate(dir.y * 0.5 + 0.5);
                float len = _FlameLength * (0.45 + _UpBias * upness * upness);

                float I = 0;
                if (edge > 0)
                {
                    // 노이즈가 높은 곳만 길게 뻗어 띄엄띄엄한 불꽃 혀가 된다
                    float reach = len * saturate((n - 0.38) * 2.6);
                    float flame = saturate(1.0 - edge / max(reach, 1e-3));
                    flame = pow(flame, 1.8);
                    float tongue = smoothstep(0.5, 0.78, n + (1.0 - saturate(edge / len)) * 0.25);
                    float halo = exp(-(edge * edge) / 0.025) * _Halo * lerp(1.0, _VfxGlow, _VfxStyleStrength);
                    I = flame * tongue + halo;
                }
                else
                {
                    // 실루엣 안쪽 가장자리를 따라 타오르는 테두리
                    float inner = pow(saturate((r - 0.78) / 0.22), 3.0);
                    I = inner * saturate(n * 1.6 - 0.35) * _InnerEdge;
                }

                // 쿼드 끝에서 잘리지 않도록
                float limit = _QuadSize * 0.5 / _Radius;
                I *= smoothstep(limit, limit * 0.8, r);

                float3 col = Ramp(saturate(I)) * I * _Intensity;
                return half4(lerp(col, VfxAura(I * _Intensity, _OuterColor.rgb), _VfxStyleStrength), 0);
            }
            ENDHLSL
        }
    }
}
