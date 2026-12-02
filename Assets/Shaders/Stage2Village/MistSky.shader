// 2구역 스카이박스. 지평선 색을 안개 색과 맞춰 먼 지형이 하늘로 자연스럽게 녹아들게 한다.
// 천정·지평선·지면 3색 그라데이션 + 해 주변 번짐(원반 없이 흐린 광원) + 지평선 근처 흐린 구름 띠.
Shader "Team05/Stage2Village/MistSky"
{
    Properties
    {
        _ZenithColor("Zenith", Color) = (0.20,0.25,0.22,1)
        _HorizonColor("Horizon (안개 색과 맞춤)", Color) = (0.45,0.47,0.36,1)
        _GroundColor("Below Horizon", Color) = (0.30,0.31,0.24,1)
        _HorizonExponent("Horizon Exponent", Range(0.1,4)) = 0.55
        _SunColor("Sun Glow Color", Color) = (1.0,0.72,0.40,1)
        _SunGlowPower("Sun Glow Tightness", Range(1,256)) = 10
        _SunGlowIntensity("Sun Glow Intensity", Range(0,4)) = 0.8
        _SunCorePower("Sun Core Tightness", Range(16,4096)) = 600
        _SunCoreIntensity("Sun Core Intensity", Range(0,8)) = 1.2
        _CloudColor("Cloud Color", Color) = (0.32,0.33,0.26,1)
        _CloudOpacity("Cloud Opacity", Range(0,1)) = 0.45
        _CloudScale("Cloud Scale", Float) = 1.6
        _CloudSpeed("Cloud Speed", Float) = 0.004
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor, _HorizonColor, _GroundColor, _SunColor, _CloudColor;
                float _HorizonExponent, _SunGlowPower, _SunGlowIntensity, _SunCorePower, _SunCoreIntensity;
                float _CloudOpacity, _CloudScale, _CloudSpeed;
            CBUFFER_END

            struct Attributes { float4 positionOS:POSITION; };
            struct Varyings { float4 positionCS:SV_POSITION; float3 dir:TEXCOORD0; };

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), u.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), u.x), u.y);
            }

            float Fbm(float2 p)
            {
                float v = 0.0;
                float amp = 0.5;
                for (int k = 0; k < 4; k++)
                {
                    v += ValueNoise(p) * amp;
                    p = p * 2.07 + 9.3;
                    amp *= 0.5;
                }
                return v / 0.9375;
            }

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.dir = input.positionOS.xyz;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 dir = normalize(input.dir);
                float y = dir.y;

                half3 col = lerp(_HorizonColor.rgb, _ZenithColor.rgb, pow(saturate(y), _HorizonExponent));
                col = lerp(col, _GroundColor.rgb, saturate(-y * 4.0));

                // 지평선 위 낮은 구름 띠: 평면 투영 좌표에 흐르는 fbm
                float2 cuv = dir.xz / (max(y, 0.0) + 0.18) * _CloudScale + _Time.y * _CloudSpeed * float2(1, 0.3);
                float c = Fbm(cuv);
                c = smoothstep(0.42, 0.85, c);
                float band = smoothstep(-0.02, 0.08, y) * (1.0 - smoothstep(0.25, 0.7, y));
                col = lerp(col, _CloudColor.rgb, c * band * _CloudOpacity);

                float3 L = normalize(_MainLightPosition.xyz);
                float s = saturate(dot(dir, L));
                float glow = pow(s, _SunGlowPower) * _SunGlowIntensity;
                float core = pow(s, _SunCorePower) * _SunCoreIntensity;
                // 구름이 해를 가릴수록 원반은 약해지고 번짐만 남는다
                core *= 1.0 - c * band * _CloudOpacity;
                col += _SunColor.rgb * (glow + core) * smoothstep(-0.1, 0.05, y);

                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
