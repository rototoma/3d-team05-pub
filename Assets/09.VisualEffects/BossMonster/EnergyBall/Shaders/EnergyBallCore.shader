// 보스 Energy Ball 본체: 파티클 빌보드 한 장에 그리는 블랙홀 모양 구체
// 가운데는 뒤를 가리는 검은 구멍, 그 둘레를 고른 두께로 감싸는 금빛 강착 고리가 원을 따라 돌고,
// 고리 밖으로 옅은 금빛 광채와 주변을 살짝 어둡게 누르는 후광이 퍼진다.
// 고리 색은 파티클 정점 색(Start Color)에서 받으므로 ParticleHueTint로 속성 색조를 바꿀 수 있다.
Shader "BossMonster/EnergyBallCore"
{
    Properties
    {
        [HDR]_VoidColor("Void Color", Color) = (0.004, 0.008, 0.02, 1)
        _VoidAlpha("Void Alpha", Range(0, 1)) = 0.97
        _HoleRadius("Hole Radius (quad edge = 1)", Range(0.05, 0.9)) = 0.38
        _RingInner("Ring Inner Radius", Range(0.05, 0.9)) = 0.4
        _RingOuter("Ring Outer Radius", Range(0.1, 1)) = 0.72
        _RingIntensity("Ring Intensity", Range(0, 8)) = 3.2
        _WhiteHot("Inner White Hot", Range(0, 1)) = 0.65
        _RingFalloff("Ring Falloff", Range(0.5, 8)) = 2.2
        _SwirlSpeed("Swirl Speed (rad/s)", Range(-6, 6)) = 1.4
        _StreakRadial("Streak Radial Frequency", Range(1, 40)) = 30
        _StreakAngular("Streak Angular Scale", Range(0.5, 8)) = 1.3
        _StreakContrast("Streak Contrast", Range(0, 2)) = 1.8
        _GlowStrength("Outer Glow Strength", Range(0, 2)) = 0.22
        _GlowFalloff("Outer Glow Falloff", Range(1, 30)) = 12
        _DarkHalo("Dark Halo Alpha", Range(0, 1)) = 0.45
        _Intensity("Emission Intensity (ring/glow only)", Range(0, 4)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Pass
        {
            Name "EnergyBallCore"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../../../FireOrb/Shaders/FireOrbNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _VoidColor;
            float _VoidAlpha, _HoleRadius, _RingInner, _RingOuter, _RingIntensity, _WhiteHot, _RingFalloff;
            float _SwirlSpeed, _StreakRadial, _StreakAngular, _StreakContrast, _GlowStrength, _GlowFalloff, _DarkHalo, _Intensity;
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

            // 원을 따라 도는 빛줄기. 각도 대신 단위원 좌표로 노이즈를 읽어 atan2 이음매가 생기지 않게 한다
            float Streak(float ang, float r, float speed, float seed)
            {
                float a = ang + _Time.y * speed;
                float2 d = float2(cos(a), sin(a));
                return FO_Fbm(float3(d * _StreakAngular + seed, r * _StreakRadial + seed));
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * 2.0;
                float r = length(p);
                float ang = atan2(p.y, p.x);

                float outer = _RingOuter;
                float w = saturate((r - _RingInner) / max(outer - _RingInner, 1e-3));

                // 고리 단면: 안쪽 가장자리가 가장 밝고 바깥으로 갈수록 옅어짐
                float innerEdge = smoothstep(_HoleRadius, _RingInner + 0.015, r);
                float outerEdge = 1.0 - smoothstep(outer - 0.12, outer + 0.04, r);
                float profile = innerEdge * outerEdge * exp(-w * _RingFalloff);

                // 서로 다른 속도로 도는 두 겹의 빛줄기
                float n1 = Streak(ang, r, _SwirlSpeed, 0.0);
                float n2 = Streak(ang, r * 1.7, _SwirlSpeed * 0.63, 5.3);
                float streak = saturate(0.45 + (n1 * 0.6 + n2 * 0.5 - 0.52) * 3.0 * _StreakContrast);

                float ring = profile * streak;
                float hot = exp(-w * 5.0) * innerEdge;

                float3 baseCol = i.color.rgb;
                float3 ringCol = lerp(baseCol, float3(1, 1, 1), hot * _WhiteHot);

                // 고리 밖 광채
                float outside = max(r - outer, 0.0);
                float glow = exp(-outside * _GlowFalloff) * innerEdge * _GlowStrength;

                // 쿼드 가장자리에서 잘리지 않게
                float edgeFade = 1.0 - smoothstep(0.82, 1.0, r);

                // Intensity는 빛나는 부분(고리·광채)에만 곱해 검은 구멍은 밝기와 상관없이 같은 어둡기를 유지한다
                float3 emission = (ringCol * ring * _RingIntensity + baseCol * glow) * _Intensity;

                // 검은 구멍이 뒤를 가리고, 바깥으로 갈수록 옅어지는 어두운 후광
                float voidMask = 1.0 - smoothstep(_HoleRadius - 0.03, _RingInner + 0.02, r);
                float halo = _DarkHalo * (1.0 - smoothstep(_RingInner, 1.0, r));
                float alpha = max(voidMask * _VoidAlpha, halo);
                float3 col = emission + _VoidColor.rgb * voidMask * _VoidAlpha;

                float fade = edgeFade * i.color.a;
                return half4(col * fade, saturate(alpha * fade));
            }
            ENDHLSL
        }
    }
}
