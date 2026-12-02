// 메시 아웃라인(Inverted Hull). 앞면을 버리고 뒷면을 법선 방향으로 밀어내 외곽선을 그린다.
// 몬스터·보스·플레이어 등 MeshRenderer / SkinnedMeshRenderer 어디에나 쓸 수 있다.
// 법선을 클립 공간에서 밀어내므로 카메라 거리와 관계없이 화면에서 두께(_OutlineWidth, 픽셀 기준)가 일정하다.
// 색과 두께는 MeshOutlineVFX가 MaterialPropertyBlock으로 넣는다. 알파로 페이드한다.
Shader "VFX/MeshOutline"
{
    Properties
    {
        [HDR] _OutlineColor ("Outline Color", Color) = (1, 1, 1, 1)
        _OutlineWidth ("Outline Width (px)", Float) = 4
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "UniversalForward" }

            Cull Front
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float4 positionCS = TransformObjectToHClip(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float2 normalCS = mul((float3x3)UNITY_MATRIX_VP, normalWS).xy;

                // 법선이 화면과 거의 수직이면 방향이 없으므로 0으로 둔다
                float normalLength = length(normalCS);
                float2 direction = normalLength > 1e-5 ? normalCS / normalLength : float2(0, 0);

                // 픽셀 → NDC(-1~1) 변환 후, 원근 나눗셈을 상쇄하도록 w를 곱한다
                float2 offset = direction * (_OutlineWidth * 2.0 / _ScreenParams.y);
                offset.x *= _ScreenParams.y / _ScreenParams.x;
                positionCS.xy += offset * positionCS.w;

                output.positionCS = positionCS;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return _OutlineColor;
            }
            ENDHLSL
        }
    }
}
