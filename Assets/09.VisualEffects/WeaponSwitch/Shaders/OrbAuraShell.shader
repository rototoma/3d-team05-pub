// 오브를 감싸는 오라 껍질용 가산 셰이더. 구 메시에 입혀 가장자리(프레넬)가 밝게 빛나고,
// 위아래로 흐르는 밝은 띠가 천천히 올라간다. 파티클 색(알파 포함)으로 페이드한다.
Shader "WeaponSwitch/OrbAuraShell"
{
    Properties
    {
        [HDR] _Tint("Tint", Color) = (1, 0.72, 0.25, 1)
        _Intensity("Intensity", Range(0, 12)) = 3
        _FresnelPower("Fresnel Power", Range(0.5, 8)) = 2.4
        _CoreGlow("Face Glow", Range(0, 1)) = 0.08
        _BandFrequency("Band Frequency", Float) = 14
        _BandSpeed("Band Speed", Float) = 3
        _BandAmount("Band Amount", Range(0, 1)) = 0.45
        // 0이면 가장자리가 밝은 기존 모양, 1이면 중앙이 밝고 가장자리가 흐려지는 모양
        _CenterBias("Center Bias", Range(0, 1)) = 0
        _CenterPower("Center Power", Range(0.5, 8)) = 1.5
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }

        Pass
        {
            Name "AuraShell"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Intensity, _FresnelPower, _CoreGlow, _BandFrequency, _BandSpeed, _BandAmount, _CenterBias, _CenterPower;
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
                float facing = saturate(abs(dot(normalize(input.normalWS), normalize(input.viewDirWS))));
                float fresnel = pow(1.0 - facing, _FresnelPower);
                float band = 1.0 - _BandAmount + _BandAmount * (0.5 + 0.5 * sin(input.positionOS.y * _BandFrequency - _Time.y * _BandSpeed));
                float center = pow(facing, _CenterPower);
                float shape = lerp(fresnel * band + _CoreGlow * facing, center * band, _CenterBias);

                float3 col = _Tint.rgb * input.color.rgb * input.color.a * shape * _Intensity;
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
