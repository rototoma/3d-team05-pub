Shader "Team05/Stage/MonsterLightMark"
{
    Properties
    {
        [HDR] _Color("Glow Gold", Color) = (1, 0.58, 0.12, 1)
        [HDR] _CoreColor("Cross Light", Color) = (1, 0.93, 0.72, 1)
        _Stack("Current Light Stacks", Range(0, 6)) = 1
        _MaxStacks("Maximum Light Stacks", Float) = 6
        _StackGrowth("Size Increase at Full Stacks", Range(0, 0.4)) = 0.18
        _Intensity("Brightness", Range(0, 5)) = 1.1
        _GlowStrength("Glow Strength", Range(0, 2)) = 0.65
        _Opacity("Visibility", Range(0, 1)) = 1
        _Size("Base Diameter (World Units)", Range(0.1, 3)) = 0.75
        _CameraOffset("Offset Toward Camera (World Units)", Range(0, 10)) = 0.55
        _PulseAmount("Pulse Amount", Range(0, 0.3)) = 0.025
        _AnimationSpeed("Animation Speed", Range(0, 3)) = 1
        _Phase("Animation Phase", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent+10"
            "RenderType" = "Transparent"
            "DisableBatching" = "True"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
        }

        Pass
        {
            Name "CrossLight"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color, _CoreColor;
                float _Stack, _MaxStacks, _StackGrowth, _Intensity, _GlowStrength;
                float _Opacity, _Size, _CameraOffset;
                float _PulseAmount, _AnimationSpeed, _Phase;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            float StackFill()
            {
                return saturate((_Stack - 1) / max(_MaxStacks - 1, 1));
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 center = TransformObjectToWorld(float3(0, 0, 0));
                float scale = min(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21));
                float3 right = UNITY_MATRIX_I_V._m00_m10_m20;
                float3 up = UNITY_MATRIX_I_V._m01_m11_m21;
                float3 towardCamera = lerp(SafeNormalize(_WorldSpaceCameraPos - center), UNITY_MATRIX_I_V._m02_m12_m22, unity_OrthoParams.w);
                float growth = 1 + _StackGrowth * StackFill();
                float3 positionWS = center + towardCamera * _CameraOffset * scale;
                positionWS += (right * input.positionOS.x + up * input.positionOS.y) * _Size * scale * growth;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float fill = StackFill();
                float t = _Time.y * _AnimationSpeed + _Phase;
                float pulse = 1 + _PulseAmount * sin(t * 2.6);
                float2 p = (input.uv - 0.5) * 2;
                float2 q = abs(p);
                // A single concave four-point light shape: no ring, seals, or numerals.
                float crossDistance = sqrt(max(q.x / 0.62, 0.00001)) + sqrt(max(q.y / 0.83, 0.00001));
                float aa = max(fwidth(crossDistance), 0.005);
                float core = 1 - smoothstep(0.92 - aa, 1 + aa, crossDistance);
                float verticalRay = exp2(-p.x * p.x * 800 - p.y * p.y * 10);
                float horizontalRay = exp2(-p.y * p.y * 800 - p.x * p.x * 15);
                float halo = exp2(-dot(p, p) * lerp(17, 10, fill));
                float softRays = max(verticalRay, horizontalRay);
                // Analytic falloff supplies visible glow even when post-process Bloom is off.
                float glow = (halo * lerp(0.18, 0.36, fill) + softRays * 0.3) * _GlowStrength;
                float energy = lerp(0.8, 2.35, fill) * _Intensity * pulse;
                half3 coreTint = lerp(_CoreColor.rgb, half3(1, 0.99, 0.92), fill * 0.8);
                half3 color = (coreTint * core + _Color.rgb * glow) * energy;
                float edgeFade = 1 - smoothstep(0.82, 0.99, length(p));
                float visibility = step(0.0001, _Stack) * _Opacity * _Color.a;
                return half4(color * edgeFade * visibility, 0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
