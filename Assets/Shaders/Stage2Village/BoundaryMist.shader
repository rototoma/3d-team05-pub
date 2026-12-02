// 2구역 바운더리 바깥에 깔리는 안개.
// 수평 링(바닥 안개)과 세로 링(안개 장막) 두 형태에 함께 쓴다.
// - 경계 마스크: 플레이 구역(_InnerRadius 안)에서는 보이지 않고 바깥으로 갈수록 짙어진다.
// - 깊이 페이드: 지형·나무와 만나는 곳이 딱딱하게 잘리지 않도록 장면 깊이와 비교해 부드럽게 사라진다.
// - 노이즈: 월드 좌표 기반 값 노이즈 두 겹을 서로 다른 방향으로 흘려 뭉게뭉게 움직이게 한다.
Shader "Team05/Stage2Village/BoundaryMist"
{
    Properties
    {
        _Color("Mist Color (A = 최대 불투명도)", Color) = (0.55,0.58,0.45,0.6)
        _NoiseScale("Noise Scale", Float) = 0.035
        _NoiseContrast("Noise Contrast", Range(0,1)) = 0.55
        _ScrollA("Scroll A (xy)", Vector) = (0.6,0.25,0,0)
        _ScrollB("Scroll B (xy)", Vector) = (-0.35,0.45,0,0)
        _Center("Center (xz)", Vector) = (0,0,0,0)
        _InnerRadius("Inner Distance (팔각 경계 기준)", Float) = 48
        _DiagonalScale("Diagonal Face Scale (축 면/대각 면 거리비)", Float) = 0.815
        _FadeWidth("Radial Fade Width", Float) = 10
        _SoftDepth("Soft Depth (m)", Float) = 4
        _CameraFade("Camera Near Fade (m)", Float) = 6
        _VerticalFade("Vertical Fade (장막 1, 수평층 0)", Range(0,1)) = 0
        _GrazingFade("Grazing Fade (스치는 각도에서 흐려짐 0~1)", Range(0,1)) = 1
        _LightInfluence("Main Light Influence", Range(0,1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-10" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "Mist"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _NoiseScale, _NoiseContrast;
                float4 _ScrollA, _ScrollB, _Center;
                float _InnerRadius, _DiagonalScale, _FadeWidth, _SoftDepth, _CameraFade, _VerticalFade, _GrazingFade, _LightInfluence;
            CBUFFER_END

            struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS:SV_POSITION;
                float3 positionWS:TEXCOORD0;
                float2 uv:TEXCOORD1;
                float4 screenPos:TEXCOORD2;
                half fog:TEXCOORD3;
                float3 normalWS:TEXCOORD4;
            };

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = Hash(i);
                float b = Hash(i + float2(1, 0));
                float c = Hash(i + float2(0, 1));
                float d = Hash(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float Fbm(float2 p)
            {
                float v = 0.0;
                float amp = 0.5;
                for (int k = 0; k < 3; k++)
                {
                    v += ValueNoise(p) * amp;
                    p = p * 2.03 + 17.1;
                    amp *= 0.5;
                }
                return v / 0.875;
            }

            Varyings Vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.uv = input.uv;
                o.screenPos = ComputeScreenPos(pos.positionCS);
                o.fog = ComputeFogFactor(pos.positionCS.z);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 p = input.positionWS;
                float t = _Time.y;

                // 수평면은 xz, 장막은 둘레 방향+높이로 노이즈가 이어지도록 y를 섞는다
                float2 q = float2(p.x + p.y * 0.6, p.z - p.y * 0.4) * _NoiseScale;
                float n1 = Fbm(q + _ScrollA.xy * t * _NoiseScale);
                // 두 번째 겹은 한 옥타브만(여러 겹 장막이 화면을 덮어 픽셀 비용이 겹친다)
                float n2 = ValueNoise(q * 1.7 + 31.7 + _ScrollB.xy * t * _NoiseScale);
                float n = n1 * 0.6 + n2 * 0.4;
                float lo = 0.5 * _NoiseContrast;
                n = smoothstep(lo, 1.0 - lo * 0.4, n);

                // 플레이 경계가 팔각형(축 방향 면 46.5m, 대각 면 57m)이라 원형 대신 팔각 거리로 잰다
                float2 a = abs(p.xz - _Center.xz);
                float r = max(max(a.x, a.y), (a.x + a.y) * 0.70711 * _DiagonalScale);
                float radial = smoothstep(_InnerRadius, _InnerRadius + _FadeWidth, r);

                float2 screenUV = input.screenPos.xy / input.screenPos.w;
                float sceneEye = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
                float fragEye = input.screenPos.w;
                float soft = saturate((sceneEye - fragEye) / max(_SoftDepth, 0.01));
                float nearFade = saturate((fragEye - _CameraFade * 0.3) / max(_CameraFade, 0.01));

                // 장막: uv.y가 높이(아래·위로 흐려짐) / 수평층: uv.y가 바깥 반경 비율(가장 바깥 테두리에서 흐려짐)
                float vertical = smoothstep(0.0, 0.12, input.uv.y) * (1.0 - smoothstep(0.35, 1.0, input.uv.y));
                float outer = 1.0 - smoothstep(0.55, 1.0, input.uv.y);
                float shape = lerp(outer, vertical, _VerticalFade);

                // 면을 옆에서(스치듯) 보면 얇은 직선 띠로 보이므로 시선이 면과 나란할수록 흐리게 한다
                float3 viewDir = normalize(p - _WorldSpaceCameraPos);
                float grazing = smoothstep(0.04, 0.3, abs(dot(viewDir, normalize(input.normalWS))));
                grazing = lerp(1.0, grazing, _GrazingFade);

                float alpha = _Color.a * n * radial * soft * nearFade * shape * grazing;

                Light mainLight = GetMainLight();
                half3 col = _Color.rgb * lerp(half3(1, 1, 1), mainLight.color, _LightInfluence);
                col = MixFog(col, input.fog);
                return half4(col, saturate(alpha));
            }
            ENDHLSL
        }
    }
}
