Shader "Team05/Stage3Graveyard/CemeteryGround"
{
    Properties
    {
        _BaseMap("Existing Cemetery Ground Atlas",2D)="white" {}
        _Tint("Moonlit Stone",Color)=(0.80,0.88,1,1)
        [Toggle(_CLEAN_STONE)] _CleanStone("Clean Stone Tiling",Float)=0
        // 아틀라스의 471px 한 칸 대신, 같은 칸을 벡터로 다시 그린 2048px 전용 타일을 쓴다(사각형 가장자리 선명)
        _TileMap("Sharp Tile (Clean Stone 전용)",2D)="white" {}
        [Toggle(_SHARP_TILE)] _SharpTile("Use Sharp Tile",Float)=0

        // 1·2구역과 같은 RoR2 방식 조명: 2단 램프(밝은 면/중간톤/그림자) + 차가운 그림자색 + 약한 림
        [Header(RoR2 Style Lighting)]
        [Toggle(_TOON_RAMP)] _ToonRamp("Use Toon Ramp",Float)=0
        _ShadowColor("Cool Shadow",Color)=(0.20,0.25,0.36,1)
        _LightColor("Lit Face",Color)=(0.95,0.97,1,1)
        _ShadeThreshold("Shade Threshold",Range(-1,1))=0.2
        _ShadeSoftness("Shade Softness",Range(0.01,0.8))=0.1
        _Midtone("Middle Tone",Range(0,1))=0.55
        _AmbientStrength("Ambient Fill",Range(0,1))=0.4
        _RimColor("Edge Color",Color)=(0.62,0.76,1,1)
        _RimStrength("Edge Strength",Range(0,1))=0.04
        _RimPower("Edge Tightness",Range(1,10))=4
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
        Pass
        {
            Tags {"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fog
            #pragma shader_feature_local_fragment _ _CLEAN_STONE
            #pragma shader_feature_local_fragment _ _SHARP_TILE
            #pragma shader_feature_local_fragment _ _TOON_RAMP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            // Decal Layers가 켜져 있으면 URP가 이 패스에서 렌더링 레이어를 함께 기록하게 한다(MSAA 끔일 때).
            // 기록하지 않으면 렌더링 레이어가 0이 되어 Decal Receiver 레이어를 요구하는 데칼(AoE 경고 등)이 바닥에 그려지지 않는다
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
            TEXTURE2D(_TileMap);SAMPLER(sampler_TileMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _CleanStone;
                float _SharpTile;
                float _ToonRamp;
                half4 _ShadowColor;
                half4 _LightColor;
                half _ShadeThreshold;
                half _ShadeSoftness;
                half _Midtone;
                half _AmbientStrength;
                half4 _RimColor;
                half _RimStrength;
                half _RimPower;
            CBUFFER_END
            struct A{float4 positionOS:POSITION;float3 normalOS:NORMAL;};
            struct V{float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;half fog:TEXCOORD2;};
            V Vert(A input){V o;VertexPositionInputs p=GetVertexPositionInputs(input.positionOS.xyz);o.positionCS=p.positionCS;o.positionWS=p.positionWS;o.normalWS=TransformObjectToWorldNormal(input.normalOS);o.fog=ComputeFogFactor(p.positionCS.z);return o;}

            half3 SampleStone(float2 worldXZ)
            {
                const float atlasTileSize = .23;
                const float2 atlasTileOffset = float2(.015,.755);
                float2 repeatUV = worldXZ * .12;
                #if defined(_CLEAN_STONE)
                // Mirror the tile and calculate mip gradients before folding the UVs.
                float2 foldedUV = 2.0 * frac(repeatUV * .5);
                float2 direction = 1.0 - 2.0 * step(1.0, foldedUV);
                #if defined(_SHARP_TILE)
                // 전용 타일은 아틀라스의 창과 같은 영역이라 접은 UV를 그대로 쓰고, 십자 마커도 이미 지워져 있다
                float2 tileUV = 1.0 - abs(foldedUV - 1.0);
                return SAMPLE_TEXTURE2D_GRAD(_TileMap, sampler_TileMap, tileUV,
                    ddx(repeatUV) * direction, ddy(repeatUV) * direction).rgb;
                #else
                float2 atlasUV = (1.0 - abs(foldedUV - 1.0)) * atlasTileSize + atlasTileOffset;
                float2 gradientScale = direction * atlasTileSize;
                half3 stone = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, atlasUV,
                    ddx(repeatUV) * gradientScale, ddy(repeatUV) * gradientScale).rgb;

                // Cover the crosshair baked into the atlas with the nearby background color.
                const float atlasSize = 2048.0;
                const float2 markerCenter = float2(250.5,1784.5);
                const float2 cleanBackgroundUV = float2(250.5,1818.5) / atlasSize;
                float markerDistance = distance(atlasUV * atlasSize, markerCenter);
                half3 background = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, cleanBackgroundUV, 0).rgb;
                return lerp(background, stone, smoothstep(15.0,20.0,markerDistance));
                #endif
                #else
                float2 atlasUV = frac(repeatUV) * atlasTileSize + atlasTileOffset;
                half3 stone = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, atlasUV).rgb;
                float avenue = 1.0 - smoothstep(8.0,12.0,min(abs(worldXZ.x),abs(worldXZ.y)));
                return stone * lerp(.80,1.15,avenue);
                #endif
            }

            void Frag(V i
                , out half4 outColor : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = EncodeMeshRenderingLayer();
            #endif
                half3 stone = SampleStone(i.positionWS.xz) * _Tint.rgb;
                half3 n=normalize(i.normalWS);stone=lerp(stone,half3(.25,.29,.34),saturate((1-n.y)*1.7));
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                #if defined(_TOON_RAMP)
                // ReadabilityStylized(소품)와 같은 램프: 그림자 → 중간톤 → 밝은 면, 경계만 살짝 부드럽게
                half diffuse=dot(n,sun.direction);
                half edge=max(_ShadeSoftness,fwidth(diffuse));
                half mid=smoothstep(-0.25-edge,-0.25+edge,diffuse);
                half bright=smoothstep(_ShadeThreshold-edge,_ShadeThreshold+edge,diffuse);
                half ramp=lerp(lerp(0.0h,_Midtone,mid),1.0h,bright)*sun.shadowAttenuation;
                half3 lit=lerp(_ShadowColor.rgb,_LightColor.rgb*sun.color,ramp)+max(0,SampleSH(n))*_AmbientStrength;
                #else
                half3 lit=max(SampleSH(n),half3(.30,.33,.38))+sun.color*saturate(dot(n,sun.direction))*sun.shadowAttenuation;
                #endif
                #ifdef _ADDITIONAL_LIGHTS
                for(uint l=0;l<GetAdditionalLightsCount();l++){Light light=GetAdditionalLight(l,i.positionWS);lit+=light.color*saturate(dot(n,light.direction))*light.distanceAttenuation;}
                #endif
                half3 color=stone*lit;
                #if defined(_TOON_RAMP)
                half3 view=GetWorldSpaceNormalizeViewDir(i.positionWS);
                color+=_RimColor.rgb*pow(1.0h-saturate(dot(n,view)),_RimPower)*_RimStrength*lerp(0.35h,1.0h,saturate(diffuse));
                #endif
                outColor = half4(MixFog(color,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
