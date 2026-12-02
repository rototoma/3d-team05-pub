// 불꽃 오브 파티클용 가산 셰이더 (텍스처 없음)
// _Shape 0 = 둥근 불씨, 1 = 위로 가늘어지는 불꽃 혀
Shader "FireOrb/Particle"
{
    Properties
    {
        [HDR]_TintColor("Tint", Color) = (2, 0.7, 0.25, 1)
        [Enum(Ember,0,Flame,1)]_Shape("Shape", Float) = 0
        _Softness("Softness", Range(0.01, 1)) = 0.5
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+2" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Pass
        {
            Name "FireOrbParticle"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "FireOrbNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _TintColor;
            float _Shape, _Softness;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float seed : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
                o.color = v.color;
                o.uv = v.uv;
                o.seed = frac(dot(floor(ws * 7.0), float3(0.13, 0.71, 0.37)));
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 c = i.uv - 0.5;
                float a;
                if (_Shape < 0.5)
                {
                    float d = length(c) * 2.0;
                    a = pow(saturate(1.0 - d), 1.0 / max(_Softness, 0.01) * 0.5 + 0.5);
                }
                else
                {
                    // 아래는 둥글고 위로 갈수록 가늘어지는 불꽃 + 흔들림
                    float y = i.uv.y;
                    float wob = (FO_Noise(float3(y * 4.0 - _Time.y * 5.0, i.seed * 13.0, 0)) - 0.5) * 0.25 * y;
                    float width = 0.42 * pow(saturate(1.0 - y), 0.65) * smoothstep(0.0, 0.25, y + 0.05);
                    float dx = abs(c.x - wob);
                    a = saturate(1.0 - dx / max(width, 1e-3));
                    a = pow(a, 1.0 / max(_Softness, 0.01) * 0.4 + 0.4) * smoothstep(0.0, 0.2, y) * smoothstep(1.0, 0.6, y);
                    a *= 0.6 + 0.6 * FO_Noise(float3(c * 6.0 + float2(0, -_Time.y * 4.0), i.seed * 5.0));
                }
                float3 col = _TintColor.rgb * i.color.rgb * a * i.color.a;
                return half4(col, 0);
            }
            ENDHLSL
        }
    }
}
