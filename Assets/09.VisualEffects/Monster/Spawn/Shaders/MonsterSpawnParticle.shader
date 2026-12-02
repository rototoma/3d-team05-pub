Shader "Team05/VFX/Monster Spawn Particle"
{
    Properties
    {
        [HDR] _Tint("Tint", Color) = (0.5, 0.22, 0.75, 1)
        [ToggleUI] _Smoke("Smoke Shape", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "PreviewType"="Plane" }
        Pass
        {
            Name "SpawnParticles"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Smoke;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color * _Tint;
                return output;
            }
            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }
            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x),
                    lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = (input.uv - 0.5) * 2;
                float noise = Noise(input.uv * 5.1) * 0.65 + Noise(input.uv * 11.3) * 0.35;
                float smoke = (1 - smoothstep(0.12, 0.92, length(p) + (noise - 0.5) * 0.35)) * (0.45 + noise * 0.55);
                float diamond = 1 - smoothstep(0.40, 0.68, abs(p.x) + abs(p.y));
                float shape = lerp(diamond, smoke, _Smoke);
                half3 color = input.color.rgb * lerp(1, 0.72 + noise * 0.48, _Smoke);
                return half4(color, input.color.a * shape);
            }
            ENDHLSL
        }
    }
}
