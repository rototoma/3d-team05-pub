// 폭발 중심 섬광 파티클 셰이더 (Additive). 텍스처 없이 셰이더만으로 그린다
// BossMonster/LightStackGrain(빛 스택 알갱이)의 빛무리 + 밝은 코어 + 가로 섬광 룩을 파티클용으로 옮긴 것
// 원본은 MaterialPropertyBlock의 _AppearTime으로 등장·퇴장하지만, 여기서는 파티클 수명(AgePercent)으로 한 번 터지고 사라진다
// 등장: 코어가 튀어나오듯 커지며(오버슈트) 번쩍이고 가로 섬광이 양옆으로 뻗는다
// 퇴장: 한 번 더 번쩍인 뒤 코어가 작아지고 가로 섬광은 더 길게 퍼지며 사라진다
//
// 파티클은 가로로 긴 빌보드로 쓴다 : Start Size 3D의 X/Y 비율을 _Aspect와 맞춘다 (기본 X = 4 × Y)
// 파티클 렌더러 Custom Vertex Streams 필요 : Position, Color, UV(TEXCOORD0.xy), StableRandom.x(TEXCOORD0.z), AgePercent(TEXCOORD0.w)
Shader "Explosion/ExplosionFlare"
{
    Properties
    {
        [Header(Color)]
        [HDR] _Color("Glow Color", Color) = (1.0, 0.72, 0.28, 1)
        [HDR] _CoreColor("Core Color", Color) = (1.0, 0.96, 0.85, 1)
        _Intensity("Intensity", Range(0, 16)) = 4
        // 1이면 코어까지 파티클 색으로 물든다(기존 동작). 0이면 코어는 Core Color 그대로 두고 빛무리·섬광만 파티클 색을 따른다
        _CoreTint("Core Tinted By Particle Color", Range(0, 1)) = 1

        [Header(Quad)]
        _Aspect("Quad Aspect (Start Size X / Y)", Range(1, 8)) = 4

        [Header(Soft Glow)]
        _CoreSize("Core Size", Range(0.02, 0.8)) = 0.22
        _GlowAmount("Glow Amount", Range(0, 2)) = 0.7
        _GlowFalloff("Glow Falloff (클수록 좁게)", Range(0.5, 12)) = 2.5
        _RoundFadeStart("Round Fade Start (쿼드 세로 반지름 비율)", Range(0, 0.99)) = 0.45

        [Header(Horizontal Flare)]
        _FlareLength("Flare Length (반지름 배수)", Range(0.5, 8)) = 2.6
        _FlareWidth("Flare Width", Range(0.005, 0.3)) = 0.06
        _FlareAmount("Flare Brightness", Range(0, 4)) = 1.4
        _FlareTaper("Flare Taper (클수록 끝이 빨리 흐려짐)", Range(0.5, 8)) = 2.2
        _CrossAmount("Vertical Flare Brightness", Range(0, 2)) = 0.25

        [Header(Appear and Disappear by Life Ratio)]
        _AppearPortion("Appear Portion Of Life", Range(0.01, 1)) = 0.25
        _AppearOvershoot("Appear Pop (튀어나오는 정도)", Range(0, 4)) = 1.8
        _AppearFlash("Appear Flash Boost", Range(0, 6)) = 2.5
        _DisappearPortion("Disappear Portion Of Life", Range(0.01, 1)) = 0.6
        _DisappearFlash("Disappear Flash Boost", Range(0, 6)) = 1.0
        _DisappearFlareSpread("Disappear Flare Spread", Range(0, 3)) = 0.6

        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest("Depth Test (Always면 바닥에 가려지지 않음)", Float) = 4
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Pass
        {
            Name "ExplosionFlare"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One One
            ZWrite Off
            ZTest [_ZTest]
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _Color, _CoreColor;
            float _Intensity, _CoreTint, _Aspect;
            float _CoreSize, _GlowAmount, _GlowFalloff, _RoundFadeStart;
            float _FlareLength, _FlareWidth, _FlareAmount, _FlareTaper, _CrossAmount;
            float _AppearPortion, _AppearOvershoot, _AppearFlash;
            float _DisappearPortion, _DisappearFlash, _DisappearFlareSpread;
            float _ZTest;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float4 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 anim : TEXCOORD1; // x = 코어 크기 배율, y = 지금 섬광 길이, z = 등장·퇴장 밝기 배율
            };

            // 수명 진행에 따른 크기·섬광 길이·밝기 배율 (원본 EvaluateTransition과 같은 곡선)
            float3 EvaluateTransition(float age)
            {
                float appearT = saturate(age / _AppearPortion);
                float disappearT = saturate((age - (1.0 - _DisappearPortion)) / _DisappearPortion);

                // easeOutBack: 0에서 시작해 1을 살짝 넘었다가 1로 돌아온다
                float a = appearT - 1.0;
                float pop = appearT >= 1.0 ? 1.0 : max(0.0, 1.0 + (_AppearOvershoot + 1.0) * a * a * a + _AppearOvershoot * a * a);

                float sizeScale = pop * lerp(1.0, 0.35, disappearT);
                float flareLength = _FlareLength * smoothstep(0.1, 1.0, appearT) * (1.0 + _DisappearFlareSpread * disappearT);

                float appearFlash = 1.0 + _AppearFlash * (1.0 - appearT) * (1.0 - appearT);
                float disappearFlash = disappearT > 0.0 ? (1.0 + _DisappearFlash * (1.0 - disappearT)) : 1.0;
                float fade = (1.0 - disappearT) * (1.0 - disappearT);
                return float3(sizeScale, flareLength, appearFlash * disappearFlash * fade);
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv.xy;
                o.anim = EvaluateTransition(v.uv.w);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                // 쿼드 세로 반지름을 1로 둔 좌표. 가로는 _Aspect만큼 길다
                float2 corner = i.uv - 0.5;
                float2 p = corner * 2.0 * float2(_Aspect, 1.0);

                // 코어·빛무리는 등장/퇴장 크기 배율로 키우고 줄인다
                float2 pc = p / max(i.anim.x, 0.001);
                float r2 = dot(pc, pc);
                float core = exp2(-r2 / max(_CoreSize * _CoreSize, 0.0001) * 1.4427);
                float glow = exp2(-r2 * _GlowFalloff) * _GlowAmount;

                // 가로로 긴 섬광 + 보조 세로 섬광
                float flareX = p.x / max(i.anim.y, 0.05);
                float horizontal = exp2(-(p.y * p.y) / (_FlareWidth * _FlareWidth)) * exp2(-flareX * flareX * _FlareTaper * 4.0);
                float vertical = exp2(-(p.x * p.x) / (_FlareWidth * _FlareWidth)) * exp2(-p.y * p.y * _FlareTaper * 2.0);

                // 둥근 부분(코어·빛무리·세로 섬광)은 쿼드 세로 반지름(=1) 안에서 원형으로 0이 되게 지운다
                // 쿼드가 가로로 길어 세로 여유가 없으므로, 사각형 가장자리로 지우면 위아래가 평평하게 잘려 보인다
                float roundWindow = 1.0 - smoothstep(_RoundFadeStart, 1.0, length(p));
                core *= roundWindow;
                glow *= roundWindow;
                vertical *= roundWindow;

                // 가로 섬광은 좌우 끝에서만 지운다
                float edgeX = 1.0 - smoothstep(0.85, 1.0, abs(corner.x) * 2.0);
                horizontal *= edgeX;

                float flare = (horizontal + vertical * _CrossAmount) * _FlareAmount;

                // 파티클 색은 빛무리·섬광에 곱하고, 코어에는 _CoreTint만큼만 곱한다
                half3 coreTint = lerp(half3(1.0, 1.0, 1.0), i.color.rgb, _CoreTint);
                half3 color = _CoreColor.rgb * coreTint * core + _Color.rgb * i.color.rgb * (glow + flare);

                float alpha = _Intensity * i.anim.z * i.color.a;
                return half4(color * max(alpha, 0.0), 0.0);
            }
            ENDHLSL
        }
    }
}
