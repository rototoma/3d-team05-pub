Shader "Team05/StageMap/BossStarSky"
{
    // 절차적 별 하늘 스카이박스. 그라데이션 + 반짝이는 별(HDR, Bloom 연동) + 저해상도 구름 띠 텍스처.
    Properties
    {
        [Header(Gradient)]
        _Zenith("Zenith", Color) = (0.012,0.02,0.06,1)
        _Horizon("Horizon", Color) = (0.06,0.09,0.18,1)
        _Ground("Below Horizon", Color) = (0.02,0.03,0.06,1)

        [Header(Small Stars)]
        _SmallDensity("Small Star Density", Range(40, 400)) = 160
        _SmallChance("Small Star Chance", Range(0, 1)) = 0.07
        _SmallSize("Small Star Size", Range(0.02, 0.4)) = 0.08
        _SmallBrightness("Small Star Brightness", Range(0, 4)) = 0.7

        [Header(Bright Stars)]
        _BrightDensity("Bright Star Density", Range(10, 120)) = 45
        _BrightChance("Bright Star Chance", Range(0, 1)) = 0.07
        _BrightSize("Bright Star Core Size", Range(0.02, 0.3)) = 0.08
        [HDR] _BrightColor("Bright Star Tint", Color) = (1,1,1,1)
        _BrightIntensity("Bright Star Intensity (HDR)", Range(0, 10)) = 3.2
        _GlowSize("Glow Size", Range(0.05, 0.65)) = 0.22
        _GlowStrength("Glow Strength", Range(0, 2)) = 0.3

        [Header(Twinkle)]
        _TwinkleSpeed("Twinkle Speed", Range(0, 10)) = 2.2
        _TwinkleAmount("Twinkle Amount", Range(0, 1)) = 1

        [Header(Horizon Fade)]
        _StarFadeStart("Star Fade Start (dir.y)", Range(-0.2, 0.5)) = -0.02
        _StarFadeEnd("Star Fade End (dir.y)", Range(-0.1, 0.6)) = 0.15

        [Header(Clouds)]
        [NoScaleOffset] _CloudTex("Cloud Band (RGBA)", 2D) = "black" {}
        _CloudLatMin("Cloud Band Min Latitude (deg)", Float) = -18
        _CloudLatMax("Cloud Band Max Latitude (deg)", Float) = 31
        _CloudTint("Cloud Tint", Color) = (1,1,1,1)
        _CloudOpacity("Cloud Opacity", Range(0, 1)) = 1
        _CloudSpeed("Cloud Drift Speed", Range(-0.02, 0.02)) = 0.002
        _Rotation("Rotation (deg)", Range(0, 360)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_CloudTex);
            SAMPLER(sampler_CloudTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Zenith, _Horizon, _Ground;
                float _SmallDensity, _SmallChance, _SmallSize, _SmallBrightness;
                float _BrightDensity, _BrightChance, _BrightSize;
                half4 _BrightColor;
                float _BrightIntensity, _GlowSize, _GlowStrength;
                float _TwinkleSpeed, _TwinkleAmount;
                float _StarFadeStart, _StarFadeEnd;
                float _CloudLatMin, _CloudLatMax;
                half4 _CloudTint;
                float _CloudOpacity, _CloudSpeed, _Rotation;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 direction : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }

            float3 Hash33(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            float3 StarColor(float t)
            {
                // 대부분 흰색, 일부 푸른빛/노란빛/주황빛.
                float3 white = float3(0.95, 0.97, 1.0);
                float3 blue = float3(0.72, 0.84, 1.0);
                float3 warm = float3(1.0, 0.9, 0.72);
                float3 orange = float3(1.0, 0.74, 0.58);
                return t < 0.55 ? white : (t < 0.8 ? blue : (t < 0.95 ? warm : orange));
            }

            // 3D 격자 셀마다 별 하나. 셀 안쪽 [0.2, 0.8]에 두고 가까운 8셀만 검사하면
            // 거리 0.7 셀 이내의 별은 빠짐없이 그려진다(글로우 반경 상한 0.65).
            float3 StarLayer(float3 dir, float density, float chance, float coreSize, float glowSize, float glowStrength, float intensity, bool twinkle)
            {
                float3 p = dir * density;
                float pixel = length(fwidth(p));
                float core = max(coreSize, pixel * 0.9);
                float3 baseCell = floor(p - 0.5);
                float3 result = 0;

                [unroll]
                for (int i = 0; i < 8; i++)
                {
                    float3 cell = baseCell + float3(i & 1, (i >> 1) & 1, (i >> 2) & 1);
                    float3 h = Hash33(cell);
                    if (h.x > chance)
                    {
                        continue;
                    }

                    float3 starPos = cell + 0.2 + 0.6 * Hash33(cell + 17.13);
                    float d = length(p - starPos);
                    float3 h2 = Hash33(cell + 41.7);
                    float brightness = intensity * lerp(0.35, 1.0, h2.x * h2.x);

                    if (twinkle)
                    {
                        float wave = sin(_Time.y * _TwinkleSpeed * lerp(0.6, 1.4, h2.y) + h2.z * 6.2832);
                        brightness *= lerp(1.0, 0.5 + 0.5 * wave, _TwinkleAmount);
                    }

                    // 픽셀보다 작은 별은 밝기를 면적 비율로 줄여 깜빡임(에일리어싱)을 막는다.
                    float sizeFade = saturate(coreSize / core);
                    float star = exp(-(d * d) / (core * core) * 2.0) * sizeFade;
                    float glow = exp(-(d * d) / (glowSize * glowSize) * 3.0) * glowStrength;
                    result += StarColor(h.y) * brightness * (star + glow);
                }
                return result;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 dir = normalize(input.direction);

                float rot = radians(_Rotation);
                float s = sin(rot), c = cos(rot);
                dir.xz = float2(c * dir.x - s * dir.z, s * dir.x + c * dir.z);

                // 기존 AtmosphereSky와 같은 그라데이션.
                half3 sky = lerp(_Horizon.rgb, _Zenith.rgb, pow(saturate(dir.y), 0.6));
                sky = lerp(sky, _Ground.rgb, 1.0 - smoothstep(-0.45, 0, dir.y));

                float starFade = smoothstep(_StarFadeStart, _StarFadeEnd, dir.y);
                if (starFade > 0)
                {
                    float3 stars = StarLayer(dir, _SmallDensity, _SmallChance, _SmallSize, 0.3, 0, _SmallBrightness, false);
                    stars += StarLayer(dir, _BrightDensity, _BrightChance, _BrightSize, _GlowSize, _GlowStrength, _BrightIntensity, true) * _BrightColor.rgb;
                    sky += stars * starFade;
                }

                // 구름 띠: u = 경도, v = 위도 범위 안의 비율.
                float lat = degrees(asin(clamp(dir.y, -1, 1)));
                float v = (lat - _CloudLatMin) / (_CloudLatMax - _CloudLatMin);
                if (v > 0 && v < 1)
                {
                    float u = atan2(dir.z, dir.x) / (2 * PI) + _Time.y * _CloudSpeed;
                    half4 cloud = SAMPLE_TEXTURE2D_LOD(_CloudTex, sampler_CloudTex, float2(u, v), 0);
                    sky = lerp(sky, cloud.rgb * _CloudTint.rgb, cloud.a * _CloudOpacity);
                }

                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
