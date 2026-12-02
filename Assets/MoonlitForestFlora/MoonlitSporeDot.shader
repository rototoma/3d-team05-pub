Shader "Forest Flora/Spore Dot"
{
    Properties
    {
        [HDR] _EmissionColor ("Spore Light", Color) = (0.2, 9.2, 14, 1)
        _Intensity ("Intensity", Range(0, 4)) = 0.54
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend One One
            ColorMask RGB
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _EmissionColor;
                float _Intensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float radius = length(2.0 * input.uv - 1.0);
                float core = 1.0 - smoothstep(0.08, 0.50, radius);
                float halo = 1.0 - smoothstep(0.0, 1.0, radius);
                float mask = (0.85 * core + 0.15 * halo * halo) * input.color.a;
                return half4(_EmissionColor.rgb * input.color.rgb * (_Intensity * mask), 0.0);
            }
            ENDHLSL
        }
    }
}