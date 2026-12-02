// 기절한 몬스터 몸 위에 한 겹 더 그리는 반투명 흰색. 몸이 굳은 듯한 느낌을 준다.
// MonsterFeedback이 기절하는 동안 몸 메시를 복제한 렌더러에 이 머티리얼을 씌워 켠다.
// 가장자리(림)는 조금 더 진하게 칠해 실루엣이 하얗게 떠 보이게 한다.
// 프로젝트가 Linear 색 공간이라 흰색을 조금만 섞어도 크게 밝아 보인다. 전체 불투명도는 낮게, 림으로 강조한다.
Shader "Team05/Monster/StunOverlay"
{
    Properties
    {
        _Color("Tint (A = Opacity)", Color) = (1, 1, 1, 0.04)
        _RimColor("Rim (A = Extra Opacity)", Color) = (1, 1, 1, 0.4)
        _RimPower("Rim Sharpness", Range(0.5, 8)) = 2
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "StunOverlay"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _RimColor;
                half _RimPower;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                // 몸 머티리얼(URP Lit)과 같은 함수로 위치를 계산해 깊이가 정확히 겹치게 한다
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalWS);
                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half rim = pow(1.0h - saturate(dot(normal, view)), _RimPower);

                half3 color = lerp(_Color.rgb, _RimColor.rgb, rim);
                half alpha = saturate(_Color.a + _RimColor.a * rim);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
