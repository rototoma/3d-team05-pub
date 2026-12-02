// 쪼개진 검 조각용 셰이더. 파티클 색의 알파(남은 수명)가 줄어들수록 노이즈 경계를 따라 녹아 사라지고,
// 사라지는 가장자리와 조각 테두리는 보랏빛으로 빛난다. 파티클의 시작 색 RGB는 조각마다 다른 노이즈 시드로 쓴다.
Shader "WeaponSwitch/SwordShard"
{
    Properties
    {
        [HDR] _CoreColor("Core Color", Color) = (0.1, 0.02, 0.22, 1)
        [HDR] _EdgeColor("Edge Color", Color) = (0.8, 0.4, 1.8, 1)
        _RimPower("Rim Power", Range(0.5, 6)) = 2.2
        _NoiseScale("Noise Scale", Float) = 18
        _EdgeWidth("Dissolve Edge Width", Range(0.01, 0.4)) = 0.14
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" }

        Pass
        {
            Name "Shard"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _CoreColor;
                float4 _EdgeColor;
                float _RimPower, _NoiseScale, _EdgeWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 viewDirWS : TEXCOORD2;
                float4 color : COLOR;
            };

            float Hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            float ValueNoise(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float n000 = Hash31(i);
                float n100 = Hash31(i + float3(1, 0, 0));
                float n010 = Hash31(i + float3(0, 1, 0));
                float n110 = Hash31(i + float3(1, 1, 0));
                float n001 = Hash31(i + float3(0, 0, 1));
                float n101 = Hash31(i + float3(1, 0, 1));
                float n011 = Hash31(i + float3(0, 1, 1));
                float n111 = Hash31(i + float3(1, 1, 1));
                return lerp(lerp(lerp(n000, n100, f.x), lerp(n010, n110, f.x), f.y),
                            lerp(lerp(n001, n101, f.x), lerp(n011, n111, f.x), f.y), f.z);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.positionOS = input.positionOS.xyz;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewDirWS = GetWorldSpaceNormalizeViewDir(positionWS);
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float seed = (input.color.r + input.color.g * 0.37 + input.color.b * 0.11) * 41.0;
                float noise = ValueNoise(input.positionOS * _NoiseScale + seed);

                float dissolve = 1.0 - saturate(input.color.a);
                float threshold = dissolve * (1.0 + _EdgeWidth);
                clip(noise - threshold);

                float edge = 1.0 - saturate((noise - threshold) / _EdgeWidth);
                float rim = pow(1.0 - saturate(abs(dot(normalize(input.normalWS), normalize(input.viewDirWS)))), _RimPower);

                float3 col = lerp(_CoreColor.rgb, _EdgeColor.rgb, rim);
                col += _EdgeColor.rgb * edge * 1.5 * step(0.001, dissolve);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
