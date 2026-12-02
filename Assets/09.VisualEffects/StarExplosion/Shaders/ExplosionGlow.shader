// 폭발 중심의 섬광·코어 파티클 셰이더 (Additive)
// 텍스처 밝기 × 알파 × HDR _Color × 파티클 색. 기존 Team05 ParticlesUnlit은 만화풍 단계 표현이 들어가 있어 부드러운 섬광용으로 따로 둔다
//
// 파티클 렌더러 기본 Vertex Streams(Position, Color, UV)로 동작한다
Shader "Explosion/ExplosionGlow"
{
    Properties
    {
        [HDR] _Color("Color", Color) = (4.0, 2.6, 0.9, 1)
        _MainTex("Texture", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Pass
        {
            Name "ExplosionGlow"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float4 _MainTex_ST;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                float3 col = tex.rgb * tex.a * _Color.rgb * i.color.rgb * i.color.a;
                return half4(col, 0.0);
            }
            ENDHLSL
        }
    }
}
