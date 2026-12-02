Shader "Team05/Stage/ExperienceOrbTrail"
{
    Properties
    {
        [HDR] _Tint("Tint", Color) = (0.12,0.95,1.7,1)
        _Round("Round Spark", Range(0,1)) = 0
        _Intensity("Intensity", Range(0,4)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+9" "RenderType"="Transparent" }
        Pass
        {
            Name "Trail"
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
            float _Round, _Intensity;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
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
                float2 p = input.uv * 2 - 1;
                float ribbon = pow(saturate(1 - abs(p.y)), 1.5);
                float spark = saturate(1 - dot(p,p));
                float mask = lerp(ribbon, spark * spark, _Round);
                return half4(_Tint.rgb * input.color.rgb * input.color.a * mask * _Intensity * _Tint.a, 0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
