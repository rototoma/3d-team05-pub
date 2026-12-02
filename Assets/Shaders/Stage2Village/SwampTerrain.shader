Shader "Team05/Stage2Village/SwampTerrain"
{
    Properties
    {
        _BaseMap("Existing Swamp Ground Pattern", 2D) = "white" {}
        _MudColor("Mud", Color) = (0.30,0.245,0.17,1)
        _MossColor("Moss", Color) = (0.43,0.45,0.25,1)
        _BankColor("Banks", Color) = (0.24,0.22,0.16,1)
        _Scale("World Texture Scale", Float) = 0.045
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            // Decal Layers가 켜져 있으면 URP가 이 패스에서 렌더링 레이어를 함께 기록하게 한다(MSAA 끔일 때).
            // 기록하지 않으면 렌더링 레이어가 0이 되어 Decal Receiver 레이어를 요구하는 데칼(AoE 경고 등)이 바닥에 그려지지 않는다
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _MudColor, _MossColor, _BankColor;
                float _Scale;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; };
            struct Varyings { float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0; half3 normalWS:TEXCOORD1; half fog:TEXCOORD2; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs pos=GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS=pos.positionCS; output.positionWS=pos.positionWS;
                output.normalWS=TransformObjectToWorldNormal(input.normalOS);
                output.fog=ComputeFogFactor(pos.positionCS.z); return output;
            }
            void Frag(Varyings input
                , out half4 outColor : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = EncodeMeshRenderingLayer();
            #endif
                half3 normal=normalize(input.normalWS);
                half mask=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,input.positionWS.xz*_Scale).g;
                mask=smoothstep(0.23,0.61,mask);
                float clearing=smoothstep(8,16,length(input.positionWS.xz))*smoothstep(6,10,length(input.positionWS.xz-float2(0,-30)));
                half3 albedo=lerp(_MudColor.rgb,_MossColor.rgb,mask*clearing);
                albedo=lerp(albedo,_BankColor.rgb,saturate((1-normal.y)*1.8));
                Light mainLight=GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half3 illumination=SampleSH(normal)+mainLight.color*saturate(dot(normal,mainLight.direction))*mainLight.shadowAttenuation;
                #ifdef _ADDITIONAL_LIGHTS
                uint count=GetAdditionalLightsCount();
                for(uint i=0;i<count;i++)
                {
                    Light light=GetAdditionalLight(i,input.positionWS);
                    illumination+=light.color*saturate(dot(normal,light.direction))*light.distanceAttenuation*light.shadowAttenuation;
                }
                #endif
                outColor = half4(MixFog(albedo*max(illumination,half3(.22,.22,.22)),input.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
