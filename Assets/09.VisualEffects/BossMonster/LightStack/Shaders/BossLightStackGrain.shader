// 보스 몸에 박히는 빛 스택 알갱이. 텍스처 없이 셰이더만으로 그리는 카메라 정면 빌보드다.
// 은은한 빛무리 + 밝은 코어 + 가로로 긴 섬광으로 이루어지고, 전체가 부드럽게 깜빡이며 섬광은 가끔 번쩍인다.
// 쿼드의 UV로 모서리를 계산하므로 어떤 쿼드 메시(예: MonsterLightMark_Billboard)를 써도 된다.
// BossMonsterLightMark가 알갱이마다 _Size, _CameraOffset, _Opacity, _Phase, _AppearTime, _DisappearTime을 MaterialPropertyBlock으로 덮어쓴다.
// 알갱이별 값은 GPU 인스턴싱 속성이라, 재질에서 Enable GPU Instancing을 켜면 여러 알갱이를 한 번에 그린다.
// 그 외 색·은은함·깜빡임·섬광·등장/퇴장 값은 이 재질에서 조절한다.
// 등장: 0에서 튀어나오듯 커지며(오버슈트) 번쩍이고, 가로 섬광이 중심에서 양옆으로 뻗어 나간다.
// 퇴장: 한 번 번쩍인 뒤 코어가 작아지고, 가로 섬광은 더 길게 퍼지며 사라진다.
Shader "BossMonster/LightStackGrain"
{
    Properties
    {
        [Header(Color)]
        [HDR] _Color("Glow Color", Color) = (1.0, 0.72, 0.28, 1)
        [HDR] _CoreColor("Core Color", Color) = (1.0, 0.96, 0.85, 1)
        _Intensity("Intensity", Range(0, 8)) = 1.4
        _Opacity("Opacity", Range(0, 1)) = 1

        [Header(Soft Glow)]
        _CoreSize("Core Size", Range(0.02, 0.6)) = 0.16
        _GlowAmount("Glow Amount (은은함)", Range(0, 2)) = 0.55
        _GlowFalloff("Glow Falloff (클수록 좁게)", Range(0.5, 12)) = 3.5

        [Header(Horizontal Flare)]
        _FlareLength("Flare Length (지름 배수)", Range(1, 8)) = 3.5
        _FlareWidth("Flare Width", Range(0.005, 0.3)) = 0.05
        _FlareAmount("Flare Brightness", Range(0, 4)) = 1.2
        _FlareTaper("Flare Taper (클수록 끝이 빨리 흐려짐)", Range(0.5, 8)) = 2.2
        _CrossAmount("Vertical Flare Brightness", Range(0, 2)) = 0.15

        [Header(Flicker)]
        _FlickerSpeed("Flicker Speed", Range(0, 10)) = 2.2
        _FlickerAmount("Flicker Amount", Range(0, 1)) = 0.35
        _FlashInterval("Flare Flash Interval (s)", Range(0.2, 10)) = 2.4
        _FlashSharpness("Flare Flash Sharpness", Range(1, 64)) = 18
        _FlashAmount("Flare Flash Boost", Range(0, 4)) = 1.5

        [Header(Appear and Disappear)]
        _AppearDuration("Appear Duration (s)", Range(0.01, 2)) = 0.35
        _AppearOvershoot("Appear Pop (튀어나오는 정도)", Range(0, 4)) = 1.8
        _AppearFlash("Appear Flash Boost", Range(0, 6)) = 2.5
        _DisappearDuration("Disappear Duration (s)", Range(0.01, 2)) = 0.3
        _DisappearFlash("Disappear Flash Boost", Range(0, 6)) = 1.2
        _DisappearFlareSpread("Disappear Flare Spread (퇴장 시 섬광이 더 뻗는 비율)", Range(0, 3)) = 0.8
        [HideInInspector] _AppearTime("Appear Time", Float) = -1000
        [HideInInspector] _DisappearTime("Disappear Time", Float) = -1

        [Header(Billboard)]
        _Size("Diameter (World Units)", Range(0.05, 3)) = 0.35
        _CameraOffset("Offset Toward Camera (World Units)", Range(0, 10)) = 0.15
        _Phase("Animation Phase", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest("Depth Test (Always면 몸에 가려지지 않음)", Float) = 4
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent+10"
            "RenderType" = "Transparent"
            "DisableBatching" = "True"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
        }

        Pass
        {
            Name "LightStackGrain"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend One One
            ZWrite Off
            ZTest [_ZTest]
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // 재질 공통 값 (색·은은함·섬광·깜빡임·등장/퇴장 길이)
            CBUFFER_START(UnityPerMaterial)
                float4 _Color, _CoreColor;
                float _Intensity;
                float _CoreSize, _GlowAmount, _GlowFalloff;
                float _FlareLength, _FlareWidth, _FlareAmount, _FlareTaper, _CrossAmount;
                float _FlickerSpeed, _FlickerAmount, _FlashInterval, _FlashSharpness, _FlashAmount;
                float _AppearDuration, _AppearOvershoot, _AppearFlash;
                float _DisappearDuration, _DisappearFlash, _DisappearFlareSpread;
                float _ZTest;
            CBUFFER_END

            // 알갱이마다 다른 값. MaterialPropertyBlock으로 넣으며, GPU 인스턴싱으로 여러 알갱이를 한 번에 그린다
            UNITY_INSTANCING_BUFFER_START(GrainProps)
                UNITY_DEFINE_INSTANCED_PROP(float, _Size)
                UNITY_DEFINE_INSTANCED_PROP(float, _CameraOffset)
                UNITY_DEFINE_INSTANCED_PROP(float, _Opacity)
                UNITY_DEFINE_INSTANCED_PROP(float, _Phase)
                UNITY_DEFINE_INSTANCED_PROP(float, _AppearTime)
                UNITY_DEFINE_INSTANCED_PROP(float, _DisappearTime)
            UNITY_INSTANCING_BUFFER_END(GrainProps)

            #define GRAIN_PROP(name) UNITY_ACCESS_INSTANCED_PROP(GrainProps, name)

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 p : TEXCOORD0;   // 알갱이 반지름을 1로 둔 좌표. x는 섬광 길이만큼 늘어난다
                float2 uv : TEXCOORD1;
                float2 anim : TEXCOORD2;  // x = 지금 섬광 길이(지름 배수), y = 등장·퇴장 밝기 배율
                float2 grain : TEXCOORD3; // x = 맥동 위상(_Phase), y = 불투명도(_Opacity)
            };

            // 등장·퇴장 진행에 따른 크기·섬광 길이·밝기 배율. UNITY_SETUP_INSTANCE_ID 뒤에 호출한다
            void EvaluateTransition(out float sizeScale, out float flareLength, out float brightness)
            {
                float appearTime = GRAIN_PROP(_AppearTime);
                float disappearTime = GRAIN_PROP(_DisappearTime);
                float appearT = saturate((_Time.y - appearTime) / max(_AppearDuration, 0.001));
                float disappearT = disappearTime >= 0 ? saturate((_Time.y - disappearTime) / max(_DisappearDuration, 0.001)) : 0;

                // easeOutBack: 0에서 시작해 1을 살짝 넘었다가 1로 돌아온다
                float a = appearT - 1;
                float pop = appearT >= 1 ? 1 : max(0, 1 + (_AppearOvershoot + 1) * a * a * a + _AppearOvershoot * a * a);

                sizeScale = pop * lerp(1, 0.35, disappearT);
                flareLength = _FlareLength * smoothstep(0.1, 1, appearT) * (1 + _DisappearFlareSpread * disappearT);

                float appearFlash = 1 + _AppearFlash * (1 - appearT) * (1 - appearT);
                float disappearFlash = disappearT > 0 ? (1 + _DisappearFlash * (1 - disappearT)) : 1;
                float fade = (1 - disappearT) * (1 - disappearT);
                brightness = appearFlash * disappearFlash * fade;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);

                float sizeScale, flareLength, brightness;
                EvaluateTransition(sizeScale, flareLength, brightness);
                float size = GRAIN_PROP(_Size);
                float cameraOffset = GRAIN_PROP(_CameraOffset);

                float3 center = TransformObjectToWorld(float3(0, 0, 0));
                float scale = min(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21));
                float3 right = UNITY_MATRIX_I_V._m00_m10_m20;
                float3 up = UNITY_MATRIX_I_V._m01_m11_m21;
                float3 towardCamera = lerp(SafeNormalize(_WorldSpaceCameraPos - center), UNITY_MATRIX_I_V._m02_m12_m22, unity_OrthoParams.w);

                // 쿼드를 가로는 지금 섬광 길이만큼, 세로는 빛무리가 잘리지 않게 2배로 늘린다
                float2 stretch = float2(max(flareLength, 2), 2);
                float2 corner = input.uv - 0.5;
                float2 extent = stretch * size * scale * sizeScale;
                float3 positionWS = center + towardCamera * cameraOffset * scale;
                positionWS += right * corner.x * extent.x + up * corner.y * extent.y;

                output.positionCS = TransformWorldToHClip(positionWS);
                output.p = corner * 2 * stretch;
                output.uv = input.uv;
                output.anim = float2(flareLength, brightness);
                output.grain = float2(GRAIN_PROP(_Phase), GRAIN_PROP(_Opacity));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.p;
                float r2 = dot(p, p);

                // 부드러운 깜빡임: 주기가 다른 사인 셋을 섞어 규칙적으로 보이지 않게 한다
                float t = _Time.y * _FlickerSpeed + input.grain.x;
                float wave = sin(t) * 0.55 + sin(t * 2.37 + 1.3) * 0.3 + sin(t * 5.71 + 0.7) * 0.15;
                float flicker = 1 + _FlickerAmount * wave;

                // 섬광 번쩍임: _FlashInterval초마다 짧게 솟는다 (알갱이마다 _Phase로 어긋남)
                float flashT = frac((_Time.y + input.grain.x * 0.37) / max(_FlashInterval, 0.01));
                float flash = pow(saturate(1 - abs(flashT - 0.5) * 2), _FlashSharpness);
                float flareBoost = 1 + _FlashAmount * flash;

                // 밝은 코어와 은은한 빛무리
                float core = exp2(-r2 / max(_CoreSize * _CoreSize, 0.0001) * 1.4427);
                float glow = exp2(-r2 * _GlowFalloff) * _GlowAmount;

                // 가로로 긴 섬광: 세로는 가늘게, 가로는 끝으로 갈수록 흐려진다. 보조로 짧은 세로 섬광을 더한다
                float flareX = p.x / max(input.anim.x, 0.05);
                float horizontal = exp2(-(p.y * p.y) / (_FlareWidth * _FlareWidth)) * exp2(-flareX * flareX * _FlareTaper * 4);
                float vertical = exp2(-(p.x * p.x) / (_FlareWidth * _FlareWidth)) * exp2(-p.y * p.y * _FlareTaper * 2);
                float flare = (horizontal + vertical * _CrossAmount) * _FlareAmount * flareBoost;

                half3 color = _CoreColor.rgb * core + _Color.rgb * (glow + flare);

                // 쿼드 가장자리가 보이지 않게 부드럽게 지운다
                float2 edge = abs(input.uv - 0.5) * 2;
                float edgeFade = (1 - smoothstep(0.85, 1.0, edge.x)) * (1 - smoothstep(0.85, 1.0, edge.y));

                float alpha = _Intensity * flicker * input.grain.y * _Color.a * edgeFade * input.anim.y;
                return half4(color * max(alpha, 0), 0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
