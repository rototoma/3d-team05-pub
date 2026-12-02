// Dedicated graphic adapter. Source: Assets/09.VisualEffects/LightBeam/Shaders/LightBeam.shader
// 빛 모드 우클릭 광선의 몸통. 원통(BeamTube 메시, +Z 방향 길이 1, 지름 1)에 입히고, 오브젝트 스케일로 굵기와 길이를 정한다.
// 원통의 법선과 시선이 이루는 각으로 "중심은 밝고 가장자리로 갈수록 흐려지는" 단면을 만들기 때문에 어느 방향에서 봐도 입체로 보인다.
// 위쪽 끝(uv.x = 0, 오브 쪽)은 가늘게 모이고, 안쪽 빛줄기가 길이 방향으로 흐른다. 텍스처 없이 셰이더만으로 그린다.
Shader "Team05/VFX/Graphic/Beam"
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
        [HDR] _CoreColor("Core color", Color) = (1.0, 0.95, 0.8, 1)
        [HDR] _GlowColor("Glow color", Color) = (1.0, 0.45, 0.08, 1)
        _Intensity("Intensity", Range(0, 8)) = 2.5
        _Length("Beam length (m)", Float) = 16.2
        _ScrollSpeed("Scroll speed", Range(0, 30)) = 9
        _NoiseScale("Edge noise scale", Range(0.05, 3)) = 0.55
        _Wobble("Edge wobble", Range(0, 1)) = 0.55
        _CoreWidth("Core width", Range(0.02, 1)) = 0.28
        _CoreBoost("Core brightness", Range(0, 4)) = 1.6
        _GlowBoost("Glow brightness", Range(0, 4)) = 0.9
        _HaloFalloff("Halo falloff", Range(0.3, 12)) = 2.2
        _StreakAmount("Streak amount", Range(0, 1)) = 0.6
        _StartScale("Start width scale (0-1)", Range(0.1, 1)) = 0.8
        _CapBrightness("End cap brightness (0-1)", Range(0, 1)) = 0.3
        _Seed("Seed", Float) = 0
        _TaperLength("Start taper length (0-1)", Range(0.001, 0.4)) = 0.08
        _FadeIn("Fade in (0-1)", Range(0, 0.3)) = 0.02
        _FadeOut("Fade out start (0-1)", Range(0.3, 1)) = 0.85
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }

        Pass
        {
            Name "Beam"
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
                float4 _GlowColor;
                float _Intensity, _Length, _ScrollSpeed, _NoiseScale, _Wobble, _CoreWidth;
                float _CoreBoost, _GlowBoost, _HaloFalloff, _StreakAmount, _Seed;
                float _TaperLength, _StartScale, _FadeIn, _FadeOut, _CapBrightness;
                float4 _VfxStyleTint;
    float _VfxStyleBrightness, _VfxStyleSaturation, _VfxStyleStrength, _VfxBands;
    float _VfxEdgeThreshold, _VfxEdgeSoftness, _VfxGlow, _VfxRingWidth, _VfxPulse;
CBUFFER_END
#include "VfxGraphic.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewDirWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float3 positionWS : TEXCOORD3;
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            // 값 노이즈. 0~1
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
                float u = input.uv.x;

                // 오브 쪽 끝은 가늘게 모은다.
                float taper = lerp(_StartScale, 1.0, smoothstep(0.0, _TaperLength, u));
                float3 positionOS = input.positionOS.xyz;
                positionOS.xy *= taper;

                float3 positionWS = TransformObjectToWorld(positionOS);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewDirWS = GetWorldSpaceViewDir(positionWS);
                output.positionWS = positionWS;
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float u = input.uv.x;
                float x = u * _Length;
                float t = _Time.y * _ScrollSpeed;

                float3 n = normalize(input.normalWS);
                float3 v = normalize(input.viewDirWS);

                // 이 화소를 지나는 시선이 광선 중심축에서 얼마나 떨어져 지나가는지(최단 거리)를 반지름으로 나눈 값. 0 = 중심선, 1 = 가장자리
                // 옆에서 보면 화면상 가로 위치와 같고, 광선 방향에서 보면 시선이 축에 가까울수록 밝은 부드러운 빛무리가 된다.
                // 원통 벽면이 아니라 시선과 축의 거리로 정하므로 뒤에서 봐도 터널이나 윤곽선이 아닌 빛무리로 보인다.
                float3 axisWS = normalize(float3(UNITY_MATRIX_M._m02, UNITY_MATRIX_M._m12, UNITY_MATRIX_M._m22));
                float3 originWS = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
                float3 rayDir = -v;
                float3 toCam = _WorldSpaceCameraPos - originWS;
                float3 rayCross = cross(rayDir, axisWS);
                float rayCrossLen = length(rayCross);
                float impact = rayCrossLen > 0.001 ? abs(dot(toCam, rayCross)) / rayCrossLen : length(cross(toCam, axisWS));
                float taper = lerp(_StartScale, 1.0, smoothstep(0.0, _TaperLength, u));
                float radius = length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20)) * 0.5 * taper;
                float d = saturate(impact / max(radius, 0.0001));
                // 화면 가로 방향의 부호 있는 위치(빛줄기 무늬용). 카메라의 오른쪽 축과 법선의 내적이다.
                float lateral = dot(n, UNITY_MATRIX_V[0].xyz) * 0.5 + 0.5;

                // 가장자리 일렁임: 굵기가 길이 방향으로 흐르는 노이즈에 따라 늘었다 줄었다 한다.
                float n1 = VNoise(float2(x * _NoiseScale - t, _Seed));
                float n2 = VNoise(float2(x * _NoiseScale * 2.7 - t * 1.8, _Seed + 5.3));
                float wob = lerp(1.0 - _Wobble, 1.0 + _Wobble * 0.7, n1 * 0.65 + n2 * 0.35);
                float dd = d / max(wob, 0.15);

                // 안쪽 빛줄기: 길이 방향으로 길고 폭 방향으로 촘촘한 노이즈가 빠르게 흐른다.
                float streak = VNoise(float2(x * 0.32 - t * 2.2, lateral * 9.0 + _Seed));
                streak = lerp(1.0, 0.45 + 1.1 * streak, _StreakAmount);

                float core = exp(-pow(dd / _CoreWidth, 2.0) * 2.0);
                float mid = exp(-dd * dd * 3.5);
                float halo = exp(-dd * dd * _HaloFalloff) * saturate(1.0 - d);

                float3 col = _CoreColor.rgb * core * _CoreBoost * streak
                           + _GlowColor.rgb * (mid * 0.9 + halo * 0.5) * _GlowBoost * (0.7 + 0.5 * streak);
                float edge = smoothstep(1.0, 0.55, d);
                col *= edge;

                // 양 끝 뚜껑(uv.y < 0)은 일반 벽면처럼 끝에서 사라지면 닫은 의미가 없으므로 페이드가 끝나는 지점의 값으로 그린다.
                float uFade = u;
                float capScale = 1.0;
                if (input.uv.y < -0.5)
                {
                    uFade = u < 0.5 ? _FadeIn : _FadeOut;
                    capScale = _CapBrightness;
                }

                float fadeIn = smoothstep(0.0, max(_FadeIn, 0.0001), uFade);
                float fadeOut = 1.0 - smoothstep(_FadeOut, 1.0, uFade);
                col *= fadeIn * fadeOut * capScale;

                // 앞면과 뒷면이 같은 자리에 겹쳐 그려지므로 절반씩 낸다.
                col *= 0.5 * _Intensity;
                return half4(VfxGraphicRGB(col), 1);
            }
            ENDHLSL
        }
    }
}
