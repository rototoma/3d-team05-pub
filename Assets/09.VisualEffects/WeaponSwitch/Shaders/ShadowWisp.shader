// 검은 그림자 덩어리 파티클용 알파 블렌드 셰이더. 가운데가 짙고 가장자리가 부드럽게 사라지는 원형이며,
// 파티클 색(알파 포함)으로 페이드한다. _Rim은 가장자리에 보랏빛 윤곽을 더해 어두운 배경에서도 형태가 읽히게 한다.
Shader "WeaponSwitch/ShadowWisp"
{
    Properties
    {
        [HDR] _Tint("Tint", Color) = (0.02, 0.0, 0.05, 1)
        [HDR] _RimColor("Rim Color", Color) = (0.45, 0.15, 0.9, 1)
        _Rim("Rim Amount", Range(0, 2)) = 0.6
        _Sharpness("Edge Softness", Range(0.5, 8)) = 2.2
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }

        Pass
        {
            Name "ShadowWisp"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float4 _RimColor;
                float _Rim, _Sharpness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                float r = saturate(length(p));
                float body = pow(saturate(1.0 - r * r), _Sharpness);
                float rim = pow(r, 2.0) * body;

                float3 col = _Tint.rgb * input.color.rgb + _RimColor.rgb * rim * _Rim;
                return half4(col, body * input.color.a * _Tint.a);
            }
            ENDHLSL
        }
    }
}
