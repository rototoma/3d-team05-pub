Shader "Team05/VFX/Monster Spawn Ground"
{
    Properties
    {
        [HDR] _RingColor("Ring Color", Color) = (0.55, 0.10, 1.65, 1)
        _ShadowColor("Shadow Color", Color) = (0.025, 0.008, 0.045, 0.65)
        _Age("Age Seconds", Float) = 0.25
        _RevealTime("Reveal Time", Float) = 0.5
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass
        {
            Name "SpawnGround"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Front
            ZTest Always
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D_X(_MonsterSpawnReceiverMask);
            CBUFFER_START(UnityPerMaterial)
                half4 _RingColor;
                half4 _ShadowColor;
                float _Age;
                float _RevealTime;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float receiver = SAMPLE_TEXTURE2D_X(_MonsterSpawnReceiverMask, sampler_PointClamp, screenUV).r;
                clip(receiver - 0.5);
                float depth = SampleSceneDepth(screenUV);
                #if !UNITY_REVERSED_Z
                    depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);
                #endif
                float3 positionWS = ComputeWorldSpacePosition(screenUV, depth, UNITY_MATRIX_I_VP);
                float3 surfaceNormal = normalize(cross(ddy(positionWS), ddx(positionWS)));
                float angleFade = smoothstep(0.258819, 0.707107, abs(surfaceNormal.y));
                float3 positionOS = TransformWorldToObject(positionWS);
                clip(0.5 - max(abs(positionOS.x), max(abs(positionOS.y), abs(positionOS.z))));
                float2 p = positionOS.xz * 2;
                float r = length(p);
                float anticipation = saturate(_Age / max(0.01, _RevealTime));
                float radius = lerp(0.50, 0.82, smoothstep(0, 1, anticipation));
                float fade = smoothstep(0, 0.08, _Age) * (1 - smoothstep(_RevealTime + 0.04, _RevealTime + 0.35, _Age));
                float distanceToRing = abs(r - radius);
                float edge = max(fwidth(r), 0.002);
                float ring = 1 - smoothstep(0.003, 0.008 + edge, distanceToRing);
                float glow = exp(-distanceToRing * 32) * 0.34;
                float disk = 1 - smoothstep(radius * 0.60, radius, r);
                float angle = atan2(p.y, p.x);
                float swirl = 0.6 + 0.4 * sin(angle * 3 + r * 18 - _Age * 9);
                float flicker = 0.85 + 0.15 * sin(angle * 5 + _Age * 13);
                half3 color = lerp(_ShadowColor.rgb, _RingColor.rgb * flicker, saturate(ring + glow));
                float alpha = saturate(disk * _ShadowColor.a * (0.8 + swirl * 0.2) + ring * 0.95 + glow) * fade;
                return half4(color, alpha * angleFade);
            }
            ENDHLSL
        }
    }
}
