// 불꽃 오브 꼬리(파티클 Ribbon 트레일)용 가산 셰이더 (텍스처 없음)
// uv.x = 트레일 길이 방향, uv.y = 폭 방향. 길이 방향 페이드/색은 파티클 Color over Lifetime(버텍스 컬러)이 담당한다.
Shader "FireOrb/Trail"
{
    Properties
    {
        [HDR]_TintColor("Edge Tint", Color) = (2.2, 0.55, 0.12, 1)
        [HDR]_CoreColor("Core Color", Color) = (2.6, 1.5, 0.6, 1)
        _Softness("Edge Softness", Range(0.05, 1)) = 0.55
        _StreakScale("Streak Scale (along)", Range(0.5, 16)) = 6
        _StreakSpeed("Streak Scroll Speed", Range(0, 12)) = 5
        _Ragged("Ragged Edge", Range(0, 1)) = 0.45
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+1" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Pass
        {
            Name "FireOrbTrail"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "FireOrbNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _TintColor, _CoreColor;
            float _Softness, _StreakScale, _StreakSpeed, _Ragged;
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
                float along = i.uv.x;
                float across = abs(i.uv.y - 0.5) * 2.0; // 0 = 중심, 1 = 가장자리

                // 길이 방향으로 흘러가는 불꽃 결
                float n = FO_Fbm(float3(along * _StreakScale - _Time.y * _StreakSpeed, i.uv.y * 3.0, _Time.y * 0.7));
                // 가장자리를 노이즈로 갉아 먹어 너덜너덜한 불꽃 실루엣
                float edge = across + (n - 0.45) * _Ragged;
                float a = saturate(1.0 - edge);
                a = pow(a, 1.0 / max(_Softness, 0.05) * 0.5 + 0.5);
                a *= 0.55 + 0.75 * n;

                float3 col = lerp(_CoreColor.rgb, _TintColor.rgb, smoothstep(0.0, 0.8, across));
                col *= i.color.rgb * a * i.color.a;
                return half4(col, 0);
            }
            ENDHLSL
        }
    }
}
