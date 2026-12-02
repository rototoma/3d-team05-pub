// 굵은 레이저 빔 본체. 원통 메시 파티클(Render Mode = Mesh)에 쓴다.
// 시선 방향을 빔 축에 수직인 평면으로 투영해서 밝기를 정하므로, 빔을 옆에서 보든 뒤에서 비스듬히 보든
// 가운데 선이 가장 밝고 가장자리로 갈수록 부드럽게 사라지는 입체 관(tube)처럼 보인다.
// 파티클 렌더러의 Custom Vertex Streams에 Position, Normal, Color, UV, Tangent가 있어야 한다.
// 메시 UV는 x = 둘레 방향, y = 길이 방향(0 = 시작, 1 = 끝)이고, 탄젠트는 둘레 방향이어야 한다.
Shader "Lumen/Particles/LaserBody"
{
    Properties
    {
        [HDR] _CoreColor ("Core Color", Color) = (6, 5.6, 4.2, 1)
        [HDR] _GlowColor ("Glow Color", Color) = (3.2, 1.9, 0.45, 1)
        _CorePower ("Core Power (클수록 심이 가늘어짐)", Range(1, 64)) = 14
        _GlowPower ("Glow Power (클수록 테두리가 빨리 사라짐)", Range(0.1, 8)) = 1.4
        _Intensity ("Intensity", Range(0, 10)) = 1

        _BandFrequency ("Band Frequency (길이 방향 물결 개수)", Float) = 7
        _BandSpeed ("Band Speed", Float) = 6
        _BandTwist ("Band Twist (둘레 방향 비틀림 횟수)", Float) = 1
        _BandAmount ("Band Amount", Range(0, 1)) = 0.25

        _StartFade ("Start Fade (길이 비율)", Range(0.001, 0.5)) = 0.02
        _EndFade ("End Fade (길이 비율)", Range(0.001, 0.5)) = 0.12
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
        }

        Pass
        {
            Name "LaserBody"
            Tags { "LightMode" = "UniversalForward" }

            Blend One One
            ZWrite Off
            // BeamParticleCylinder는 면이 안쪽으로 감겨 있어 양면을 그리고, 카메라 반대쪽 벽은 아래 saturate로 0이 된다.
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half4 _GlowColor;
                half _CorePower;
                half _GlowPower;
                half _Intensity;
                float _BandFrequency;
                float _BandSpeed;
                float _BandTwist;
                half _BandAmount;
                half _StartFade;
                half _EndFade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 axisWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
                half4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float3 tangentWS = TransformObjectToWorldDir(input.tangentOS.xyz);

                output.positionCS = positionInputs.positionCS;
                output.positionWS = positionInputs.positionWS;
                output.normalWS = normalWS;
                // 둘레 방향 탄젠트와 법선의 외적이 빔 축 방향이다. 부호는 쓰지 않으므로 신경 쓰지 않는다.
                output.axisWS = cross(normalWS, tangentWS);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 normalWS = normalize(input.normalWS);
                float3 axisWS = normalize(input.axisWS);
                float3 viewWS = normalize(GetWorldSpaceViewDir(input.positionWS));

                // 시선에서 빔 축 성분을 빼고 남은 방향과 법선이 얼마나 나란한지 = 관의 가운데에서 얼마나 가까운지
                float3 viewAcross = viewWS - axisWS * dot(viewWS, axisWS);
                float centerness = saturate(dot(normalWS, viewAcross * rsqrt(max(dot(viewAcross, viewAcross), 1e-5))));

                half core = pow(centerness, _CorePower);
                half glow = pow(centerness, _GlowPower);

                // 길이 방향으로 흘러가는 밝기 물결. 둘레 방향으로 살짝 비틀어 나선처럼 돈다.
                float phase = (input.uv.y * _BandFrequency - _Time.y * _BandSpeed + input.uv.x * _BandTwist) * TWO_PI;
                half band = 1.0h - _BandAmount + _BandAmount * (0.5h + 0.5h * sin(phase));

                // 시작·끝 부분을 부드럽게 줄인다.
                half lengthFade = smoothstep(0.0h, _StartFade, input.uv.y) * smoothstep(1.0h, 1.0h - _EndFade, input.uv.y);

                half3 color = _CoreColor.rgb * core + _GlowColor.rgb * glow * band;
                color *= input.color.rgb * input.color.a * lengthFade * _Intensity;
                return half4(color, 1.0h);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
