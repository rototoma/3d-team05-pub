Shader "Team05/StageMap/AtmosphereSky"
{
    Properties
    {
        _Zenith("Zenith", Color) = (0.05,0.22,0.34,1)
        _Horizon("Horizon", Color) = (0.52,0.75,0.72,1)
        _Ground("Below Horizon", Color) = (0.18,0.36,0.39,1)
        _SunColor("Sun Glow", Color) = (0.9,0.88,0.58,1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Zenith, _Horizon, _Ground, _SunColor;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 direction : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 direction = normalize(input.direction);
                half3 sky = lerp(_Horizon.rgb, _Zenith.rgb, pow(saturate(direction.y), 0.6));
                sky = lerp(sky, _Ground.rgb, 1.0 - smoothstep(-0.45, 0, direction.y));
                float glow = pow(saturate(dot(direction, normalize(float3(-0.45,0.45,-0.7)))), 32);
                sky += glow * _SunColor.rgb * 0.2;
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
