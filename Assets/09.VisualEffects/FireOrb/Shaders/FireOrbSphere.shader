// 불꽃 오브 본체: 반투명 유리 구체 + 내부 불꽃 흐름 + 프레넬 테두리 + 내부 소용돌이 호
Shader "FireOrb/Sphere"
{
    Properties
    {
        [HDR]_DeepColor("Deep Color", Color) = (0.45, 0.02, 0.015, 1)
        [HDR]_MidColor("Flow Color", Color) = (0.95, 0.16, 0.05, 1)
        [HDR]_HotColor("Hot Side Color", Color) = (1.5, 0.6, 0.2, 1)
        [HDR]_RimColor("Rim Color", Color) = (1.5, 0.5, 0.18, 1)
        [HDR]_ArcColor("Swirl Arc Color", Color) = (1.1, 0.45, 0.28, 1)
        _HotDir("Hot Side Dir (view xy)", Vector) = (-0.55, -0.75, 0, 0)
        _HotStrength("Hot Side Strength", Range(0, 4)) = 1.4
        _RimPower("Rim Power", Range(0.5, 8)) = 2.6
        _RimStrength("Rim Strength", Range(0, 4)) = 1.3
        _BaseAlpha("Base Alpha", Range(0, 1)) = 0.35
        _FlowScale("Flow Scale", Range(0.5, 6)) = 2.4
        _FlowSpeed("Flow Speed", Range(0, 4)) = 1.1
        _Intensity("Intensity", Range(0, 4)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "FireOrbSphere"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "FireOrbNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _DeepColor, _MidColor, _HotColor, _RimColor, _ArcColor, _HotDir;
            float _HotStrength, _RimPower, _RimStrength, _BaseAlpha, _FlowScale, _FlowSpeed, _Intensity;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.positionOS = v.positionOS.xyz;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                float3 n = normalize(i.normalWS);
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                float ndv = saturate(dot(n, v));
                float fres = 1.0 - ndv;

                // 화면에 투영된 원판 좌표 (-1~1, y 위)
                float2 p = mul((float3x3)UNITY_MATRIX_V, n).xy;

                // 내부 불꽃 흐름: 오브젝트 공간에서 위로 흐르는 노이즈 + 화면 기준 회전 노이즈
                float3 op = i.positionOS * 2.0;
                float n1 = FO_Fbm(op * _FlowScale + float3(0, -t * _FlowSpeed, t * 0.35));
                float n2 = FO_Fbm(float3(FO_Rot(p, t * 0.45) * 2.6, t * 0.5 + 7.0));
                float flow = saturate((n1 * 0.65 + n2 * 0.55) * 1.6 - 0.55);
                float wisp = pow(saturate(1.0 - abs(n2 - 0.5) * 6.0), 3.0);   // 가는 불꽃 줄기

                // 한쪽(기본 왼쪽 아래)이 더 뜨겁게 빛남
                float hot = saturate(dot(p, normalize(_HotDir.xy)));
                hot = hot * hot * (0.6 + 0.8 * flow);

                // 내부 소용돌이 호 (비스듬한 타원의 일부)
                float2 q = FO_Rot(p, 0.5 + t * 0.7);
                q.y *= 2.4;
                float qr = length(q);
                float arcAng = atan2(q.y, q.x);
                float arc = exp(-pow((qr - 0.5) / 0.035, 2.0)) * saturate(sin(arcAng) * 1.4);
                arc *= 0.6 + 0.4 * sin(t * 2.3);

                // 왼쪽 위 반사광
                float2 sp = p - float2(-0.32, 0.42);
                float spec = exp(-dot(sp, sp) / 0.012) * 0.6;

                float rim = pow(fres, _RimPower) * _RimStrength;

                float3 inner = lerp(_DeepColor.rgb, _MidColor.rgb, flow);
                float3 col = inner * (0.45 + flow)
                           + _MidColor.rgb * wisp * 0.5
                           + _HotColor.rgb * hot * _HotStrength
                           + _RimColor.rgb * rim
                           + _ArcColor.rgb * arc
                           + float3(1.0, 0.85, 0.7) * spec;

                float alpha = saturate(_BaseAlpha + fres * 0.45 + flow * 0.25 + hot * 0.2);
                return half4(col * _Intensity, alpha);
            }
            ENDHLSL
        }
    }
}
