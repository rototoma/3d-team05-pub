Shader "Team05/Stage/ExperienceOrb"
{
    Properties
    {
        [HDR] _CoreColor("Core", Color) = (2.6,3.2,3.3,1)
        [HDR] _GlowColor("Cyan Glow", Color) = (0.03,0.8,1.4,1)
        _GlowStrength("Glow Strength", Range(0,2)) = 0.38
        _HoverAmplitude("Hover Height", Range(0,0.15)) = 0.025
        _PulseAmount("Pulse Amount", Range(0,0.4)) = 0.1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass
        {
            Name "Orb"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _CoreColor, _GlowColor;
            float _GlowStrength, _HoverAmplitude, _PulseAmount;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float phase : TEXCOORD1; };
            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 center = TransformObjectToWorld(float3(0,0,0));
                float phase = dot(center, float3(1.37,0.7,2.13));
                center.y += sin(_Time.y * 2.4 + phase) * _HoverAmplitude;
                float2 scale = float2(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21));
                float3 right = UNITY_MATRIX_I_V._m00_m10_m20;
                float3 up = UNITY_MATRIX_I_V._m01_m11_m21;
                float3 world = center + right * input.positionOS.x * scale.x + up * input.positionOS.y * scale.y;
                output.positionCS = TransformWorldToHClip(world);
                output.uv = input.uv;
                output.phase = phase;
                return output;
            }
            half4 frag(Varyings input) : SV_Target
            {
                float2 p = (input.uv - 0.5) * 2;
                float r = length(p);
                float aa = max(fwidth(r), 0.008);
                float pulse = 1 + sin(_Time.y * 4.1 + input.phase) * _PulseAmount;
                float core = 1 - smoothstep(0.23 - aa, 0.23 + aa, r);
                float inner = 1 - smoothstep(0.34, 0.46, r);
                float glow = exp2(-r * r * 8) * (1 - smoothstep(0.82, 1, r));
                float3 color = _CoreColor.rgb * core + _GlowColor.rgb * (inner * 0.85 + glow * _GlowStrength);
                return half4(color * pulse, 0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
