// 보스 Energy Ball 유리 구슬: 블랙홀 본체를 감싸는 반투명 구체 껍질 (파티클 Mesh 렌더 모드용)
// 가운데는 거의 투명하게 둬 검은 구멍을 가리지 않고, 반사광 없이 프레넬 테두리만으로 둥근 입체감을 낸다.
// 표면은 겹친 사인파로 법선 방향으로 부풀었다 꺼지며 일렁이고, 테두리 밝기도 같은 값으로 함께 흔들린다.
// 테두리 색은 파티클 정점 색(Start Color)에서 받으므로 ParticleHueTint로 속성 색조를 바꿀 수 있다.
Shader "BossMonster/EnergyBallGlass"
{
    Properties
    {
        _WobbleAmp("Wobble Amount (world)", Range(0, 0.15)) = 0.018
        _WobbleScale("Wobble Scale", Range(0.5, 8)) = 2.5
        _WobbleSpeed("Wobble Speed", Range(0, 6)) = 1.2
        _RimShimmer("Rim Shimmer", Range(0, 1)) = 0.35
        _BaseAlpha("Center Alpha", Range(0, 0.3)) = 0.03
        _RimPower("Rim Power", Range(0.5, 16)) = 3.2
        _RimStrength("Rim Strength", Range(0, 4)) = 1.1
        _RimWhite("Rim Whiteness", Range(0, 1)) = 0.35
        _InnerRimWidth("Inner Rim Width", Range(0.01, 0.4)) = 0.08
        _InnerRimStrength("Inner Rim Strength", Range(0, 2)) = 0.35
        _Intensity("Intensity", Range(0, 4)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "EnergyBallGlass"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float _WobbleAmp, _WobbleScale, _WobbleSpeed, _RimShimmer;
            float _BaseAlpha, _RimPower, _RimStrength, _RimWhite, _InnerRimWidth, _InnerRimStrength, _Intensity;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color      : COLOR;
                float3 normalVS   : TEXCOORD0;
                float  wobble     : TEXCOORD1;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                // 정점 위치 기준은 시뮬레이션 공간마다 달라서, 일렁임은 위치 대신 법선 방향으로 계산한다
                float3 nDir = normalize(v.normalOS);
                float t = _Time.y * _WobbleSpeed;
                // 윤곽이 각지지 않게 서로 다른 방향·속도의 사인파 세 겹을 겹친다 (대략 -0.5 ~ 0.5)
                float w = sin(dot(nDir, float3(1.0, 0.3, 0.6)) * _WobbleScale * 1.6 + t * 1.3) * 0.25
                        + sin(dot(nDir, float3(-0.4, 1.0, 0.2)) * _WobbleScale * 2.1 - t * 1.1) * 0.15
                        + sin(dot(nDir, float3(0.3, -0.5, 1.0)) * _WobbleScale * 2.7 + t * 1.7) * 0.1;
                float3 pos = v.positionOS.xyz + nDir * (w * 2.0 * _WobbleAmp);

                o.positionCS = TransformObjectToHClip(pos);
                o.normalVS = TransformWorldToViewDir(TransformObjectToWorldNormal(v.normalOS));
                o.color = v.color;
                o.wobble = w;
                return o;
            }

            // 파티클 Mesh는 시뮬레이션 공간에 따라 정점 위치 기준이 달라 월드 위치로 시선 방향을 구하면 어긋난다.
            // 구체 하나만 그리므로 뷰 공간 법선의 z(카메라 쪽 성분)만으로 테두리를 계산한다
            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalVS);
                float fres = 1.0 - saturate(n.z);

                // 바깥 프레넬 테두리 + 실루엣 바로 안쪽의 얇은 유리 두께감
                float rim = pow(fres, _RimPower) * _RimStrength;
                float innerRim = exp(-pow((fres - (1.0 - _InnerRimWidth)) / (_InnerRimWidth * 0.5), 2.0)) * _InnerRimStrength;

                // 부푼 곳은 테두리가 조금 더 밝고, 꺼진 곳은 조금 어둡게 흔들린다
                float shimmer = saturate(1.0 + i.wobble * 2.0 * _RimShimmer);
                rim *= shimmer;
                innerRim *= shimmer;

                float3 rimCol = lerp(i.color.rgb, float3(1, 1, 1), _RimWhite);
                float3 col = rimCol * (rim + innerRim);

                float alpha = saturate(_BaseAlpha + rim * 0.3 + innerRim * 0.2);
                float fade = i.color.a;
                return half4(col * _Intensity * fade, alpha * fade);
            }
            ENDHLSL
        }
    }
}
