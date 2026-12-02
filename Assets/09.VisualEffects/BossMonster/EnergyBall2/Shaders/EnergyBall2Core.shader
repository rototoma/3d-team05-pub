// 보스 Energy Ball 2 본체: EnergyBallCore(블랙홀)를 뒤집은 빛나는 구체. 파티클 빌보드 한 장에 그린다
// 가운데는 하얗게 타는 핵이 가장 밝고, 바깥으로 갈수록 색이 짙어지며 옅어진다.
// 몸통에는 원을 따라 도는 빛줄기가 흐르는데, 핵 쪽은 매끈하고 가장자리로 갈수록 결이 뚜렷해진다.
// 검은 구멍·어두운 후광은 없고, 알파도 밝기를 따라 줄어 가장자리가 배경으로 자연스럽게 녹아든다.
// 색은 파티클 정점 색(Start Color)에서 받으므로 ParticleHueTint로 속성 색조를 바꿀 수 있다.
Shader "BossMonster/EnergyBall2Core"
{
    Properties
    {
        _Intensity("Emission Intensity", Range(0, 4)) = 1
        _Opacity("Opacity (behind darkening)", Range(0, 1)) = 0.35

        [Header(Core)]
        _CoreRadius("Core Radius (quad edge = 1)", Range(0.02, 0.6)) = 0.2
        _CoreIntensity("Core Intensity", Range(0, 10)) = 4
        _CoreWhite("Core Whiteness", Range(0, 1)) = 1
        _CoreFlicker("Core Flicker", Range(0, 1)) = 0.12

        [Header(Body)]
        _BodyRadius("Body Radius", Range(0.1, 1)) = 0.72
        _BodyFalloff("Body Falloff Power", Range(0.3, 6)) = 1.6
        _BodyIntensity("Body Intensity", Range(0, 8)) = 2.6
        _WhiteHot("Inner White Hot", Range(0, 1)) = 0.55

        [Header(Swirl Streaks)]
        _SwirlSpeed("Swirl Speed (rad/s)", Range(-6, 6)) = 1.4
        _StreakRadial("Streak Radial Frequency", Range(1, 40)) = 22
        _StreakAngular("Streak Angular Scale", Range(0.5, 8)) = 1.3
        _StreakContrast("Streak Contrast", Range(0, 2)) = 1.4
        _StreakAmount("Streak Amount (outer)", Range(0, 1)) = 0.75

        [Header(Glow)]
        _GlowStrength("Outer Glow Strength", Range(0, 2)) = 0.35
        _GlowFalloff("Outer Glow Falloff", Range(1, 30)) = 4.5
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Pass
        {
            Name "EnergyBall2Core"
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
            float _Intensity, _Opacity;
            float _CoreRadius, _CoreIntensity, _CoreWhite, _CoreFlicker;
            float _BodyRadius, _BodyFalloff, _BodyIntensity, _WhiteHot;
            float _SwirlSpeed, _StreakRadial, _StreakAngular, _StreakContrast, _StreakAmount;
            float _GlowStrength, _GlowFalloff;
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
                float3 baseCol = i.color.rgb;
                float3 white = float3(1, 1, 1);

                // 하얗게 타는 핵: 가운데일수록 희고 밝으며, 노이즈로 살짝 일렁임
                float flicker = 1.0 + (FO_Noise(float3(_Time.y * 6.0, 0.0, 0.0)) - 0.5) * 2.0 * _CoreFlicker;
                float core = exp(-pow(r / max(_CoreRadius, 1e-3), 2.0) * 2.0) * flicker;

                // 몸통: 가운데가 가장 밝고 BodyRadius까지 부드럽게 옅어짐
                float w = saturate(r / max(_BodyRadius, 1e-3));
                float body = pow(1.0 - w, _BodyFalloff);

                // 서로 다른 속도로 도는 두 겹의 빛줄기. 핵 근처는 매끈하게, 바깥으로 갈수록 결을 세게
                float n1 = Streak(ang, r, _SwirlSpeed, 0.0);
                float n2 = Streak(ang, r * 1.7, _SwirlSpeed * 0.63, 5.3);
                float streak = saturate(0.45 + (n1 * 0.6 + n2 * 0.5 - 0.52) * 3.0 * _StreakContrast);
                float streakMix = lerp(1.0, streak, smoothstep(0.0, 0.7, w) * _StreakAmount);

                // 안쪽은 흰빛에 가깝고 바깥으로 갈수록 본래 색
                float3 bodyCol = lerp(baseCol, white, pow(1.0 - w, 3.0) * _WhiteHot);

                // 몸통 밖까지 은은하게 번지는 광채
                float glow = exp(-r * _GlowFalloff) * _GlowStrength;

                // 쿼드 가장자리에서 잘리지 않게
                float edgeFade = 1.0 - smoothstep(0.82, 1.0, r);

                float3 col = 0;
                col += lerp(baseCol, white, saturate(core * _CoreWhite)) * core * _CoreIntensity;
                col += bodyCol * body * streakMix * _BodyIntensity;
                col += baseCol * glow;
                col *= _Intensity;

                // 밝은 곳만 뒤를 살짝 가려 밝은 배경에서도 형태가 보이게 한다. 바깥으로 갈수록 0으로 사라짐
                float alpha = saturate((core + body * streakMix) * _Opacity);

                float fade = edgeFade * i.color.a;
                return half4(col * fade, saturate(alpha * fade));
            }
            ENDHLSL
        }
    }
}
