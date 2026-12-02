// Generated from Assets/NamuFX/_CommonAssets/Shader/MasterShader/SH_Base_Alp.shadergraph; only fragment BaseColor styling added.
Shader "Team05/VFX/Graphic/ArrowMask"
{
Properties
{
        _VfxStyleTint("Style Tint", Color) = (1,1,1,1)
        _VfxStyleBrightness("Style Brightness", Range(0,3)) = 1.25
        _VfxStyleSaturation("Style Saturation", Range(0,2)) = 0.9
        _VfxStyleStrength("Graphic Style Strength", Range(0,1)) = 1
        _VfxBands("Value Bands", Range(2,6)) = 3
        _VfxEdgeThreshold("Contour Threshold", Range(0.01,0.6)) = 0.16
        _VfxEdgeSoftness("Contour Softness", Range(0.005,0.15)) = 0.025
        _VfxGlow("Soft Glow", Range(0,0.5)) = 0.08
        _VfxRingWidth("Orb Ring Width", Range(0.01,0.1)) = 0.035
        _VfxPulse("Orb Pulse", Range(0,0.4)) = 0.16
_Emission("Emission", Float) = 0
_Opacity("Opacity", Float) = 1
[ToggleUI]_UseCustomdata_Color("UseCustomdata Color", Float) = 0
[KeywordEnum(UseAlphaFade, UseDissolve, UseBoth)]_ALPHA("Alpha", Float) = 0
[ToggleUI]_Toon("Toon", Float) = 0
_Toonstep("Toonstep", Float) = 2
[ToggleUI]_UseSoftParticle("UseSoftParticle", Float) = 0
_SoftParticlePow("SoftParticlePow", Float) = 1
[ToggleUI]_UseAlphaChannel("UseAlphaChannel?", Float) = 0
[NoScaleOffset]Texture2D_3df04dddeab4420c8fa2aaeef72bcb87("Tex", 2D) = "white" {}
_Scroll("Scroll", Vector, 2) = (0, 0, 0, 0)
_MainTexOffset("MainTexOffset", Vector, 2) = (0, 0, 0, 0)
_MainTexTiling("MainTexTiling", Vector, 2) = (1, 1, 0, 0)
_MainTexRotation("MainTexRotation", Float) = 0
_MaskPower("MaskPower", Float) = 0
[KeywordEnum(Multiply, Add, Subtract)]_BLENDBETWEENMASK("BlendBetweenMask", Float) = 0
[NoScaleOffset]_MaskTex("MaskTex", 2D) = "white" {}
_MaskScroll("MaskScroll", Vector, 2) = (0, 0, 0, 0)
_Offset("Offset", Vector, 2) = (0, 0, 0, 0)
_MaskTexRot("MaskTexRot", Float) = 0
[NoScaleOffset]_SubmaskTex("SubmaskTex", 2D) = "white" {}
_SubmaskScroll("SubmaskScroll", Vector, 2) = (0, 0, 0, 0)
_SubmaskOffset("SubmaskOffset", Vector, 2) = (0, 0, 0, 0)
_SubmaskRot("SubmaskRot", Float) = 0
[ToggleUI]_UseCustomdataOffset("UseCustomdataOffset", Float) = 0
[ToggleUI]_Use_Dissolve_Tex("Use Dissolve Tex", Float) = 1
_Simple_Noise_Scale("Simple Noise Scale", Float) = 30
_Dissolve_Falloff("Dissolve Falloff'", Float) = 0
_DissolveStr("DissolveStr", Float) = 1
[NoScaleOffset]_DissolveTex("DissolveTex", 2D) = "white" {}
_Dissolve_Scroll("Dissolve Scroll", Vector, 2) = (0, 0, 0, 0)
_Dissolve_Tiling("Dissolve Tiling", Vector, 2) = (1, 1, 0, 0)
[ToggleUI]_Dissolve_Tex_Oneminus("Dissolve Tex Oneminus", Float) = 0
_DissovleTexRot("DissovleTexRot", Float) = 0
_EdgeWidth("EdgeWidth", Float) = 0
[HDR]_EdgeCol("EdgeCol", Color) = (1, 1, 1, 0)
[ToggleUI]_Use_Gradient_Mask("Use Gradient Mask", Float) = 0
[ToggleUI]_OneMinus("OneMinus", Float) = 0
_GradientMaskPower("GradientMaskPower", Float) = 0
[NoScaleOffset]_GradientTex("GradientTex", 2D) = "white" {}
_Gradient_Offset("Gradient Offset", Vector, 2) = (0, 0, 0, 0)
_Gradient_tiling("Gradient tiling", Vector, 2) = (1, 1, 0, 0)
_Rotation("Rotation", Float) = 0
[HideInInspector]_QueueOffset("_QueueOffset", Float) = 0
[HideInInspector]_QueueControl("_QueueControl", Float) = -1
[HideInInspector][NoScaleOffset]unity_Lightmaps("unity_Lightmaps", 2DArray) = "" {}
[HideInInspector][NoScaleOffset]unity_LightmapsInd("unity_LightmapsInd", 2DArray) = "" {}
[HideInInspector][NoScaleOffset]unity_ShadowMasks("unity_ShadowMasks", 2DArray) = "" {}
[HideInInspector]_BUILTIN_QueueOffset("Float", Float) = 0
[HideInInspector]_BUILTIN_QueueControl("Float", Float) = -1
}
SubShader
{
Tags
{
"RenderPipeline"="UniversalPipeline"
"RenderType"="Transparent"
"UniversalMaterialType" = "Unlit"
"Queue"="Transparent"
"DisableBatching"="False"
"ShaderGraphShader"="true"
"ShaderGraphTargetId"="UniversalUnlitSubTarget"
}
Pass
{
    Name "Universal Forward"
    Tags
    {
        // LightMode: <None>
    }

// Render State
Cull Off
Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
ZTest LEqual
ZWrite Off

// Debug
// <None>

// --------------------------------------------------
// Pass

HLSLPROGRAM

// Pragmas
#pragma target 2.0
#pragma multi_compile_instancing
#pragma instancing_options renderinglayer
#pragma vertex vert
#pragma fragment frag

// Keywords
#pragma multi_compile _ LIGHTMAP_ON
#pragma multi_compile _ DIRLIGHTMAP_COMBINED
#pragma multi_compile _ USE_LEGACY_LIGHTMAPS
#pragma multi_compile _ LIGHTMAP_BICUBIC_SAMPLING
#pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3
#pragma multi_compile_fragment _ DEBUG_DISPLAY
#pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
#pragma shader_feature_local _ALPHA_USEALPHAFADE _ALPHA_USEDISSOLVE _ALPHA_USEBOTH
#pragma shader_feature_local _BLENDBETWEENMASK_MULTIPLY _BLENDBETWEENMASK_ADD _BLENDBETWEENMASK_SUBTRACT

#if defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_0
#elif defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_1
#elif defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_SUBTRACT)
#define KEYWORD_PERMUTATION_2
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_3
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_4
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_SUBTRACT)
#define KEYWORD_PERMUTATION_5
#elif defined(_ALPHA_USEBOTH) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_6
#elif defined(_ALPHA_USEBOTH) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_7
#else
#define KEYWORD_PERMUTATION_8
#endif


// Defines

#define ATTRIBUTES_NEED_NORMAL
#define ATTRIBUTES_NEED_TANGENT
#define ATTRIBUTES_NEED_TEXCOORD0
#define ATTRIBUTES_NEED_TEXCOORD1
#define ATTRIBUTES_NEED_TEXCOORD2
#define ATTRIBUTES_NEED_COLOR
#define FEATURES_GRAPH_VERTEX_NORMAL_OUTPUT
#define FEATURES_GRAPH_VERTEX_TANGENT_OUTPUT
#define VARYINGS_NEED_POSITION_WS
#define VARYINGS_NEED_NORMAL_WS
#define VARYINGS_NEED_TEXCOORD0
#define VARYINGS_NEED_TEXCOORD1
#define VARYINGS_NEED_TEXCOORD2
#define VARYINGS_NEED_COLOR
#define FEATURES_GRAPH_VERTEX
/* WARNING: $splice Could not find named fragment 'PassInstancing' */
#define SHADERPASS SHADERPASS_UNLIT
#define _FOG_FRAGMENT 1
#define _SURFACE_TYPE_TRANSPARENT 1
#define _ALPHATEST_ON 1
#define UNLIT_DEFAULT_DECAL_BLENDING 1
#define UNLIT_DEFAULT_SSAO 1
#define REQUIRE_DEPTH_TEXTURE


// custom interpolator pre-include
/* WARNING: $splice Could not find named fragment 'sgci_CustomInterpolatorPreInclude' */

// Includes
#include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
#include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
#include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Texture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include_with_pragmas "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRenderingKeywords.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRendering.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Input.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/TextureStack.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/DebugMipmapStreamingMacros.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ShaderGraphFunctions.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DBuffer.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/ShaderPass.hlsl"

// --------------------------------------------------
// Structs and Packing

// custom interpolators pre packing
/* WARNING: $splice Could not find named fragment 'CustomInterpolatorPrePacking' */

struct Attributes
{
 float3 positionOS : POSITION;
 float3 normalOS : NORMAL;
 float4 tangentOS : TANGENT;
 float4 uv0 : TEXCOORD0;
 float4 uv1 : TEXCOORD1;
 float4 uv2 : TEXCOORD2;
 float4 color : COLOR;
#if UNITY_ANY_INSTANCING_ENABLED || defined(ATTRIBUTES_NEED_INSTANCEID)
 uint instanceID : INSTANCEID_SEMANTIC;
#endif
};
struct Varyings
{
 float4 positionCS : SV_POSITION;
 float3 positionWS;
 float3 normalWS;
 float4 texCoord0;
 float4 texCoord1;
 float4 texCoord2;
 float4 color;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
 uint instanceID : CUSTOM_INSTANCE_ID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
 uint stereoTargetEyeIndexAsBlendIdx0 : BLENDINDICES0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
 uint stereoTargetEyeIndexAsRTArrayIdx : SV_RenderTargetArrayIndex;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
 FRONT_FACE_TYPE cullFace : FRONT_FACE_SEMANTIC;
#endif
};
struct SurfaceDescriptionInputs
{
 float3 WorldSpacePosition;
 float4 ScreenPosition;
 float2 NDCPosition;
 float2 PixelPosition;
 float4 uv0;
 float4 uv1;
 float4 uv2;
 float4 VertexColor;
 float3 TimeParameters;
};
struct VertexDescriptionInputs
{
 float3 ObjectSpaceNormal;
 float3 ObjectSpaceTangent;
 float3 ObjectSpacePosition;
};
struct PackedVaryings
{
 float4 positionCS : SV_POSITION;
 float4 texCoord0 : INTERP0;
 float4 texCoord1 : INTERP1;
 float4 texCoord2 : INTERP2;
 float4 color : INTERP3;
 float3 positionWS : INTERP4;
 float3 normalWS : INTERP5;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
 uint instanceID : CUSTOM_INSTANCE_ID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
 uint stereoTargetEyeIndexAsBlendIdx0 : BLENDINDICES0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
 uint stereoTargetEyeIndexAsRTArrayIdx : SV_RenderTargetArrayIndex;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
 FRONT_FACE_TYPE cullFace : FRONT_FACE_SEMANTIC;
#endif
};

PackedVaryings PackVaryings (Varyings input)
{
PackedVaryings output;
ZERO_INITIALIZE(PackedVaryings, output);
output.positionCS = input.positionCS;
output.texCoord0.xyzw = input.texCoord0;
output.texCoord1.xyzw = input.texCoord1;
output.texCoord2.xyzw = input.texCoord2;
output.color.xyzw = input.color;
output.positionWS.xyz = input.positionWS;
output.normalWS.xyz = input.normalWS;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
output.instanceID = input.instanceID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
output.stereoTargetEyeIndexAsBlendIdx0 = input.stereoTargetEyeIndexAsBlendIdx0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
output.stereoTargetEyeIndexAsRTArrayIdx = input.stereoTargetEyeIndexAsRTArrayIdx;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
output.cullFace = input.cullFace;
#endif
return output;
}

Varyings UnpackVaryings (PackedVaryings input)
{
Varyings output;
output.positionCS = input.positionCS;
output.texCoord0 = input.texCoord0.xyzw;
output.texCoord1 = input.texCoord1.xyzw;
output.texCoord2 = input.texCoord2.xyzw;
output.color = input.color.xyzw;
output.positionWS = input.positionWS.xyz;
output.normalWS = input.normalWS.xyz;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
output.instanceID = input.instanceID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
output.stereoTargetEyeIndexAsBlendIdx0 = input.stereoTargetEyeIndexAsBlendIdx0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
output.stereoTargetEyeIndexAsRTArrayIdx = input.stereoTargetEyeIndexAsRTArrayIdx;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
output.cullFace = input.cullFace;
#endif
return output;
}


// --------------------------------------------------
// Graph

// Graph Properties
CBUFFER_START(UnityPerMaterial)
float4 Texture2D_3df04dddeab4420c8fa2aaeef72bcb87_TexelSize;
float _Emission;
float2 _MainTexTiling;
float2 _SubmaskScroll;
float _Dissolve_Falloff;
float2 _SubmaskOffset;
float4 _DissolveTex_TexelSize;
float2 _Dissolve_Scroll;
float2 _Dissolve_Tiling;
float _Use_Gradient_Mask;
float4 _GradientTex_TexelSize;
float2 _Gradient_Offset;
float2 _Gradient_tiling;
float _Rotation;
float _Use_Dissolve_Tex;
float _Simple_Noise_Scale;
float2 _Scroll;
float4 _MaskTex_TexelSize;
float2 _Offset;
float _OneMinus;
float _MainTexRotation;
float _Dissolve_Tex_Oneminus;
float2 _MainTexOffset;
float _MaskTexRot;
float _UseCustomdata_Color;
float _GradientMaskPower;
float _MaskPower;
float _Opacity;
float _UseSoftParticle;
float _SoftParticlePow;
float _DissovleTexRot;
float _DissolveStr;
float _Toon;
float _Toonstep;
float2 _MaskScroll;
float4 _SubmaskTex_TexelSize;
float _SubmaskRot;
float _UseCustomdataOffset;
float _EdgeWidth;
float4 _EdgeCol;
float _UseAlphaChannel;
UNITY_TEXTURE_STREAMING_DEBUG_VARS;
       float4 _VfxStyleTint;
    float _VfxStyleBrightness, _VfxStyleSaturation, _VfxStyleStrength, _VfxBands;
    float _VfxEdgeThreshold, _VfxEdgeSoftness, _VfxGlow, _VfxRingWidth, _VfxPulse;
CBUFFER_END
#include "Assets/09.VisualEffects/Styling/Shaders/VfxGraphic.hlsl"


// Object and Global properties
SAMPLER(SamplerState_Linear_Repeat);
TEXTURE2D(Texture2D_3df04dddeab4420c8fa2aaeef72bcb87);
SAMPLER(samplerTexture2D_3df04dddeab4420c8fa2aaeef72bcb87);
TEXTURE2D(_DissolveTex);
SAMPLER(sampler_DissolveTex);
TEXTURE2D(_GradientTex);
SAMPLER(sampler_GradientTex);
TEXTURE2D(_MaskTex);
SAMPLER(sampler_MaskTex);
TEXTURE2D(_SubmaskTex);
SAMPLER(sampler_SubmaskTex);

// Graph Includes
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Hashes.hlsl"

// -- Property used by ScenePickingPass
#ifdef SCENEPICKINGPASS
float4 _SelectionID;
#endif

// -- Properties used by SceneSelectionPass
#ifdef SCENESELECTIONPASS
int _ObjectId;
int _PassValue;
#endif

// Graph Functions

void Unity_Branch_float4(float Predicate, float4 True, float4 False, out float4 Out)
{
    Out = Predicate ? True : False;
}

void Unity_Rotate_Degrees_float(float2 UV, float2 Center, float Rotation, out float2 Out)
{
    Rotation = Rotation * (3.1415926f/180.0f);
    UV -= Center;
    float s, c;
    sincos(Rotation, s, c);
    float3 r3 = float3(-s, c, s);
    float2 r1;
    r1.y = dot(UV, r3.xy);
    r1.x = dot(UV, r3.yz);
    Out = r1 + Center;
}

void Unity_Multiply_float2_float2(float2 A, float2 B, out float2 Out)
{
Out = A * B;
}

void Unity_TilingAndOffset_float(float2 UV, float2 Tiling, float2 Offset, out float2 Out)
{
    Out = UV * Tiling + Offset;
}

void Unity_Branch_float2(float Predicate, float2 True, float2 False, out float2 Out)
{
    Out = Predicate ? True : False;
}

void Unity_Add_float2(float2 A, float2 B, out float2 Out)
{
    Out = A + B;
}

void Unity_Multiply_float4_float4(float4 A, float4 B, out float4 Out)
{
Out = A * B;
}

void Unity_Add_float4(float4 A, float4 B, out float4 Out)
{
    Out = A + B;
}

void Unity_Subtract_float4(float4 A, float4 B, out float4 Out)
{
    Out = A - B;
}

void Unity_Saturate_float4(float4 In, out float4 Out)
{
    Out = saturate(In);
}

void Unity_Add_float(float A, float B, out float Out)
{
    Out = A + B;
}

void Unity_Power_float4(float4 A, float4 B, out float4 Out)
{
    Out = pow(A, B);
}

void Unity_Posterize_float(float In, float Steps, out float Out)
{
    Out = floor(In * Steps) / Steps;
}

void Unity_ColorspaceConversion_Linear_RGB_float(float3 In, out float3 Out)
{
    float3 sRGBLo = In * 12.92;
    float3 sRGBHi = (pow(max(abs(In), 1.192092896e-07), float3(1.0 / 2.4, 1.0 / 2.4, 1.0 / 2.4)) * 1.055) - 0.055;
    Out = float3(In <= 0.0031308) ? sRGBLo : sRGBHi;
}

void Unity_Branch_float3(float Predicate, float3 True, float3 False, out float3 Out)
{
    Out = Predicate ? True : False;
}

void Unity_Multiply_float3_float3(float3 A, float3 B, out float3 Out)
{
Out = A * B;
}

void Unity_OneMinus_float4(float4 In, out float4 Out)
{
    Out = 1 - In;
}

float Unity_SimpleNoise_ValueNoise_LegacySine_float (float2 uv)
{
float2 i = floor(uv);
float2 f = frac(uv);
f = f * f * (3.0 - 2.0 * f);
uv = abs(frac(uv) - 0.5);
float2 c0 = i + float2(0.0, 0.0);
float2 c1 = i + float2(1.0, 0.0);
float2 c2 = i + float2(0.0, 1.0);
float2 c3 = i + float2(1.0, 1.0);
float r0; Hash_LegacySine_2_1_float(c0, r0);
float r1; Hash_LegacySine_2_1_float(c1, r1);
float r2; Hash_LegacySine_2_1_float(c2, r2);
float r3; Hash_LegacySine_2_1_float(c3, r3);
float bottomOfGrid = lerp(r0, r1, f.x);
float topOfGrid = lerp(r2, r3, f.x);
float t = lerp(bottomOfGrid, topOfGrid, f.y);
return t;
}

void Unity_SimpleNoise_LegacySine_float(float2 UV, float Scale, out float Out)
{
float freq, amp;
Out = 0.0f;
freq = pow(2.0, float(0));
amp = pow(0.5, float(3-0));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
freq = pow(2.0, float(1));
amp = pow(0.5, float(3-1));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
freq = pow(2.0, float(2));
amp = pow(0.5, float(3-2));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
}

void Unity_Remap_float4(float4 In, float2 InMinMax, float2 OutMinMax, out float4 Out)
{
    Out = OutMinMax.x + (In - InMinMax.x) * (OutMinMax.y - OutMinMax.x) / (InMinMax.y - InMinMax.x);
}

void Unity_OneMinus_float(float In, out float Out)
{
    Out = 1 - In;
}

void Unity_Subtract_float(float A, float B, out float Out)
{
    Out = A - B;
}

void Unity_Remap_float(float In, float2 InMinMax, float2 OutMinMax, out float Out)
{
    Out = OutMinMax.x + (In - InMinMax.x) * (OutMinMax.y - OutMinMax.x) / (InMinMax.y - InMinMax.x);
}

void Unity_Smoothstep_float(float Edge1, float Edge2, float In, out float Out)
{
    Out = smoothstep(Edge1, Edge2, In);
}

struct Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float
{
};

void SG_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float(float _In, float _Falloff, float _Dissolve_Amount, Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float IN, out float Out_1)
{
float _Property_eeee8a2874344100a20b0b4ea6f4baf7_Out_0_Float = _Dissolve_Amount;
float _Property_717f2d0a8b7548eba2a5c2d0682014a1_Out_0_Float = _Falloff;
float _Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float;
Unity_Subtract_float(float(0), _Property_717f2d0a8b7548eba2a5c2d0682014a1_Out_0_Float, _Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float);
float2 _Vector2_c594585d26104f1ebe2f74b30c3ddb15_Out_0_Vector2 = float2(_Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float, float(1));
float _Remap_b80cca194eed47779f695ee884a85873_Out_3_Float;
Unity_Remap_float(_Property_eeee8a2874344100a20b0b4ea6f4baf7_Out_0_Float, float2 (0, 1), _Vector2_c594585d26104f1ebe2f74b30c3ddb15_Out_0_Vector2, _Remap_b80cca194eed47779f695ee884a85873_Out_3_Float);
float _Property_5b830bd97ed34d2e88f77a80085ac278_Out_0_Float = _Falloff;
float _Add_482a802368b0454faa11641076ab77d1_Out_2_Float;
Unity_Add_float(_Remap_b80cca194eed47779f695ee884a85873_Out_3_Float, _Property_5b830bd97ed34d2e88f77a80085ac278_Out_0_Float, _Add_482a802368b0454faa11641076ab77d1_Out_2_Float);
float _Property_e26c36e394fc4b46b5ea2114eb5a6ec7_Out_0_Float = _In;
float _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float;
Unity_Smoothstep_float(_Remap_b80cca194eed47779f695ee884a85873_Out_3_Float, _Add_482a802368b0454faa11641076ab77d1_Out_2_Float, _Property_e26c36e394fc4b46b5ea2114eb5a6ec7_Out_0_Float, _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float);
Out_1 = _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float;
}

void Unity_Add_float3(float3 A, float3 B, out float3 Out)
{
    Out = A + B;
}

void Unity_SceneDepth_Linear01_float(float4 UV, out float Out)
{
    Out = Linear01Depth(SHADERGRAPH_SAMPLE_SCENE_DEPTH(UV.xy), _ZBufferParams);
}

void Unity_Multiply_float_float(float A, float B, out float Out)
{
Out = A * B;
}

void Unity_Saturate_float(float In, out float Out)
{
    Out = saturate(In);
}

// Custom interpolators pre vertex
/* WARNING: $splice Could not find named fragment 'CustomInterpolatorPreVertex' */

// Graph Vertex
struct VertexDescription
{
float3 Position;
float3 Normal;
float3 Tangent;
};

VertexDescription VertexDescriptionFunction(VertexDescriptionInputs IN)
{
VertexDescription description = (VertexDescription)0;
description.Position = IN.ObjectSpacePosition;
description.Normal = IN.ObjectSpaceNormal;
description.Tangent = IN.ObjectSpaceTangent;
return description;
}

// Custom interpolators, pre surface
#ifdef FEATURES_GRAPH_VERTEX
Varyings CustomInterpolatorPassThroughFunc(inout Varyings output, VertexDescription input)
{
return output;
}
#define CUSTOMINTERPOLATOR_VARYPASSTHROUGH_FUNC
#endif

// Graph Pixel
struct SurfaceDescription
{
float3 BaseColor;
float Alpha;
float AlphaClipThreshold;
};

SurfaceDescription SurfaceDescriptionFunction(SurfaceDescriptionInputs IN)
{
SurfaceDescription surface = (SurfaceDescription)0;
float Boolean_675cbb4c03e34d9995b41ee5774a70cf = 0;
float _Property_21d826a222d74a1a955da1f10c9ee4dc_Out_0_Boolean = _UseCustomdata_Color;
float4 _UV_002ecb90ef904b5bb2b09e93640a43f0_Out_0_Vector4 = IN.uv1;
float4 _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4;
Unity_Branch_float4(_Property_21d826a222d74a1a955da1f10c9ee4dc_Out_0_Boolean, _UV_002ecb90ef904b5bb2b09e93640a43f0_Out_0_Vector4, IN.VertexColor, _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4);
float _Property_c377ab22cf2f48c8abf31b2672a1acc4_Out_0_Boolean = _Toon;
UnityTexture2D _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_MaskTex, sampler_MaskTex, _MaskTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_d017a47dbf4e47e3aabb8221f86e5f24_Out_0_Float = _MaskTexRot;
float2 _Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_d017a47dbf4e47e3aabb8221f86e5f24_Out_0_Float, _Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2);
float2 _Property_2588eefa81294092a6174b97eda30aa0_Out_0_Vector2 = _MaskScroll;
float2 _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_2588eefa81294092a6174b97eda30aa0_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2);
float2 _TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2, float2 (1, 1), _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2, _TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2);
float _Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean = _UseCustomdataOffset;
float4 _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4 = IN.uv2;
float _Split_1b9ffeef96544725af034fe0699fffc5_R_1_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[0];
float _Split_1b9ffeef96544725af034fe0699fffc5_G_2_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[1];
float _Split_1b9ffeef96544725af034fe0699fffc5_B_3_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[2];
float _Split_1b9ffeef96544725af034fe0699fffc5_A_4_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[3];
float2 _Vector2_f4e0efdb2d6c4bd280661b52bf21530a_Out_0_Vector2 = float2(_Split_1b9ffeef96544725af034fe0699fffc5_R_1_Float, _Split_1b9ffeef96544725af034fe0699fffc5_G_2_Float);
float2 _Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2;
Unity_Branch_float2(_Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean, _Vector2_f4e0efdb2d6c4bd280661b52bf21530a_Out_0_Vector2, float2(0, 0), _Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2);
float2 _Property_02b1275544464aa081b810145f8d9590_Out_0_Vector2 = _Offset;
float2 _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2;
Unity_Add_float2(_Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2, _Property_02b1275544464aa081b810145f8d9590_Out_0_Vector2, _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2);
float2 _TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2;
Unity_TilingAndOffset_float(_TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2, float2 (1, 1), _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2, _TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2);
float4 _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.tex, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.samplerstate, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2) );
if (_Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_R_4_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.r;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_G_5_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.g;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_B_6_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.b;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_A_7_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.a;
UnityTexture2D _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_SubmaskTex, sampler_SubmaskTex, _SubmaskTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_378014711c614e6ba1a5b59df6bf6657_Out_0_Float = _SubmaskRot;
float2 _Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_378014711c614e6ba1a5b59df6bf6657_Out_0_Float, _Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2);
float2 _Property_836b556b993247a998702deac2e7c531_Out_0_Vector2 = _SubmaskScroll;
float2 _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_836b556b993247a998702deac2e7c531_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2);
float2 _TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2, float2 (1, 1), _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2, _TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2);
float2 _Property_1ea177c0f63942b88e51f81212bc5bb6_Out_0_Vector2 = _SubmaskOffset;
float2 _Vector2_cb72f534165e4b70b2b89d8954e2ec05_Out_0_Vector2 = float2(_Split_1b9ffeef96544725af034fe0699fffc5_B_3_Float, _Split_1b9ffeef96544725af034fe0699fffc5_A_4_Float);
float2 _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2;
Unity_Branch_float2(_Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean, _Vector2_cb72f534165e4b70b2b89d8954e2ec05_Out_0_Vector2, float2(0, 0), _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2);
float2 _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2;
Unity_Add_float2(_Property_1ea177c0f63942b88e51f81212bc5bb6_Out_0_Vector2, _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2, _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2);
float2 _TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2;
Unity_TilingAndOffset_float(_TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2, float2 (1, 1), _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2, _TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2);
float4 _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.tex, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.samplerstate, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2) );
if (_Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_R_4_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.r;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_G_5_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.g;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_B_6_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.b;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_A_7_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.a;
float4 _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4;
Unity_Multiply_float4_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4);
float4 _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4;
Unity_Add_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4);
float4 _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4;
Unity_Subtract_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4);
#if defined(_BLENDBETWEENMASK_MULTIPLY)
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4;
#elif defined(_BLENDBETWEENMASK_ADD)
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4;
#else
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4;
#endif
float4 _Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4;
Unity_Saturate_float4(_BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4, _Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4);
float _Property_7423ef7feb044b2687c32b7754590106_Out_0_Float = _MaskPower;
float _Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float;
Unity_Add_float(_Property_7423ef7feb044b2687c32b7754590106_Out_0_Float, float(1), _Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float);
float4 _Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4;
Unity_Power_float4(_Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4, (_Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float.xxxx), _Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4);
float4 _Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4;
Unity_Saturate_float4(_Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4, _Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4);
UnityTexture2D _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D = UnityBuildTexture2DStructInternal(Texture2D_3df04dddeab4420c8fa2aaeef72bcb87, samplerTexture2D_3df04dddeab4420c8fa2aaeef72bcb87, Texture2D_3df04dddeab4420c8fa2aaeef72bcb87_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float2 _Property_7f5e82079e1e49bea5f5356fdf062f04_Out_0_Vector2 = _Scroll;
float2 _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_7f5e82079e1e49bea5f5356fdf062f04_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2);
float2 _TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2;
Unity_TilingAndOffset_float(IN.uv0.xy, float2 (1, 1), _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2, _TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2);
float _Property_dd88f0652b1448bd8b052955022cc986_Out_0_Float = _MainTexRotation;
float2 _Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2;
Unity_Rotate_Degrees_float(_TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2, float2 (0.5, 0.5), _Property_dd88f0652b1448bd8b052955022cc986_Out_0_Float, _Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2);
float2 _Property_44f61f7ccb41402796dfc20f9c35e89e_Out_0_Vector2 = _MainTexTiling;
float2 _Property_ac4592a5cc424fb98f7b8da25a7b6f20_Out_0_Vector2 = _MainTexOffset;
float2 _TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2, _Property_44f61f7ccb41402796dfc20f9c35e89e_Out_0_Vector2, _Property_ac4592a5cc424fb98f7b8da25a7b6f20_Out_0_Vector2, _TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2);
float4 _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.tex, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.samplerstate, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2) );
if (_Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_R_4_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.r;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_G_5_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.g;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_B_6_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.b;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_A_7_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.a;
float4 _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4;
Unity_Multiply_float4_float4(_Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4, _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4, _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4);
float _Split_653e4b7cde284a78b94cf0079077ca09_R_1_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[0];
float _Split_653e4b7cde284a78b94cf0079077ca09_G_2_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[1];
float _Split_653e4b7cde284a78b94cf0079077ca09_B_3_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[2];
float _Split_653e4b7cde284a78b94cf0079077ca09_A_4_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[3];
float _Property_69f24095e2334d82986d6b05968d2ef7_Out_0_Float = _Toonstep;
float _Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float;
Unity_Posterize_float(_Split_653e4b7cde284a78b94cf0079077ca09_R_1_Float, _Property_69f24095e2334d82986d6b05968d2ef7_Out_0_Float, _Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float);
float4 _Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4;
Unity_Branch_float4(_Property_c377ab22cf2f48c8abf31b2672a1acc4_Out_0_Boolean, (_Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float.xxxx), _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4, _Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4);
float4 _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4;
Unity_Saturate_float4(_Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4, _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4);
float4 _Multiply_11ba66f672494745b5820645df80ab37_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4, _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4, _Multiply_11ba66f672494745b5820645df80ab37_Out_2_Vector4);
float3 _ColorspaceConversion_3e1efa90572a477a8a1db74ace41d826_Out_1_Vector3;
Unity_ColorspaceConversion_Linear_RGB_float((_Multiply_11ba66f672494745b5820645df80ab37_Out_2_Vector4.xyz), _ColorspaceConversion_3e1efa90572a477a8a1db74ace41d826_Out_1_Vector3);
float3 _Branch_7612f020176344949b3b18d30aa1e7aa_Out_3_Vector3;
Unity_Branch_float3(Boolean_675cbb4c03e34d9995b41ee5774a70cf, _ColorspaceConversion_3e1efa90572a477a8a1db74ace41d826_Out_1_Vector3, (_Multiply_11ba66f672494745b5820645df80ab37_Out_2_Vector4.xyz), _Branch_7612f020176344949b3b18d30aa1e7aa_Out_3_Vector3);
float _Property_735ccd0803a746a6bb004c6843003754_Out_0_Float = _Emission;
float _Add_657009aa91984cb5a67f7a3cd3e3d3be_Out_2_Float;
Unity_Add_float(_Property_735ccd0803a746a6bb004c6843003754_Out_0_Float, float(1), _Add_657009aa91984cb5a67f7a3cd3e3d3be_Out_2_Float);
float3 _Multiply_f315a0d4a350460cac800d610e97f940_Out_2_Vector3;
Unity_Multiply_float3_float3(_Branch_7612f020176344949b3b18d30aa1e7aa_Out_3_Vector3, (_Add_657009aa91984cb5a67f7a3cd3e3d3be_Out_2_Float.xxx), _Multiply_f315a0d4a350460cac800d610e97f940_Out_2_Vector3);
float _Property_4b0c67c7105f4f0e83e12e082532a857_Out_0_Boolean = _Use_Gradient_Mask;
float _Property_5f65b13c50194581b82fcadceb6d56c1_Out_0_Float = _DissolveStr;
float _Property_8a8b8fa7eb644e639f11fcd4fb4ed084_Out_0_Boolean = _Use_Dissolve_Tex;
float _Property_30c9ef22356f487b846873e7de53ae2b_Out_0_Boolean = _Dissolve_Tex_Oneminus;
UnityTexture2D _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_DissolveTex, sampler_DissolveTex, _DissolveTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_19e97d6d8b6749a8a1b96eccfa2d0759_Out_0_Float = _DissovleTexRot;
float2 _Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_19e97d6d8b6749a8a1b96eccfa2d0759_Out_0_Float, _Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2);
float2 _Property_3a64af798e3b4e4ca408f03fc819cecd_Out_0_Vector2 = _Dissolve_Tiling;
float2 _Property_47120f0871f147faa98c3721be37e752_Out_0_Vector2 = _Dissolve_Scroll;
float2 _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2;
Unity_Multiply_float2_float2((IN.TimeParameters.x.xx), _Property_47120f0871f147faa98c3721be37e752_Out_0_Vector2, _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2);
float2 _TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2, _Property_3a64af798e3b4e4ca408f03fc819cecd_Out_0_Vector2, _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2, _TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2);
float4 _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.tex, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.samplerstate, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2) );
if (_Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_R_4_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.r;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_G_5_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.g;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_B_6_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.b;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_A_7_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.a;
float4 _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4;
Unity_OneMinus_float4(_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4);
float4 _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4;
Unity_Branch_float4(_Property_30c9ef22356f487b846873e7de53ae2b_Out_0_Boolean, _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4, _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4);
float _Property_f99515c608734f36846c4e926e9306af_Out_0_Float = _Simple_Noise_Scale;
float _SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float;
Unity_SimpleNoise_LegacySine_float(_TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2, _Property_f99515c608734f36846c4e926e9306af_Out_0_Float, _SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float);
float4 _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4;
Unity_Branch_float4(_Property_8a8b8fa7eb644e639f11fcd4fb4ed084_Out_0_Boolean, _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4, (_SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float.xxxx), _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4);
float4 _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4;
Unity_Multiply_float4_float4((_Property_5f65b13c50194581b82fcadceb6d56c1_Out_0_Float.xxxx), _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4, _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4);
float _Property_ab2f79898b7e4d1c80725a69010751cd_Out_0_Boolean = _OneMinus;
UnityTexture2D _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_GradientTex, sampler_GradientTex, _GradientTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_f7fc5ac30ced494baa7f02e22d333281_Out_0_Float = _Rotation;
float2 _Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_f7fc5ac30ced494baa7f02e22d333281_Out_0_Float, _Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2);
float2 _Property_fb375985bd0c4fb7ba567320235aabd1_Out_0_Vector2 = _Gradient_tiling;
float2 _Property_52e37ebec4b749e8a130a3cf927fbe97_Out_0_Vector2 = _Gradient_Offset;
float2 _TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2, _Property_fb375985bd0c4fb7ba567320235aabd1_Out_0_Vector2, _Property_52e37ebec4b749e8a130a3cf927fbe97_Out_0_Vector2, _TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2);
float4 _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.tex, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.samplerstate, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2) );
if (_Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_R_4_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.r;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_G_5_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.g;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_B_6_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.b;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_A_7_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.a;
float4 _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4;
Unity_OneMinus_float4(_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4);
float4 _Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4;
Unity_Branch_float4(_Property_ab2f79898b7e4d1c80725a69010751cd_Out_0_Boolean, _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4, _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4);
float _Property_9fba70ce4dc9465a81f0e5d4ec154bd9_Out_0_Float = _GradientMaskPower;
float _Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float;
Unity_Add_float(_Property_9fba70ce4dc9465a81f0e5d4ec154bd9_Out_0_Float, float(1), _Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float);
float4 _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4;
Unity_Power_float4(_Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4, (_Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float.xxxx), _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4);
float4 _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4;
Unity_Multiply_float4_float4(_Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4, _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4, _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4);
float4 _Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4;
Unity_Branch_float4(_Property_4b0c67c7105f4f0e83e12e082532a857_Out_0_Boolean, _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4, _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4, _Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4);
float4 _Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4;
Unity_Remap_float4(_Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4, float2 (0, 1), float2 (0.2, 0.9), _Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4);
float _Property_bea78371b0af460686de3fef26bf3909_Out_0_Float = _EdgeWidth;
float4 _Subtract_f03cad6d9be04fbe886454e776e358f3_Out_2_Vector4;
Unity_Subtract_float4(_Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4, (_Property_bea78371b0af460686de3fef26bf3909_Out_0_Float.xxxx), _Subtract_f03cad6d9be04fbe886454e776e358f3_Out_2_Vector4);
float4 _Saturate_730a8651455c49f1a2ffef43527f3166_Out_1_Vector4;
Unity_Saturate_float4(_Subtract_f03cad6d9be04fbe886454e776e358f3_Out_2_Vector4, _Saturate_730a8651455c49f1a2ffef43527f3166_Out_1_Vector4);
float _Property_8c09dd5e25c243a2bb85094a1882ff8a_Out_0_Float = _Dissolve_Falloff;
float _Split_b3c01ec7b87b479899d21e41a78e7b89_R_1_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[0];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_G_2_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[1];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_B_3_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[2];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[3];
float _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float;
Unity_OneMinus_float(_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float, _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float);
Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float _DissolveFunction_f2e25459dd4b4191a2560d4dec69ea4d;
float _DissolveFunction_f2e25459dd4b4191a2560d4dec69ea4d_Out_1_Float;
SG_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float((_Saturate_730a8651455c49f1a2ffef43527f3166_Out_1_Vector4).x, _Property_8c09dd5e25c243a2bb85094a1882ff8a_Out_0_Float, _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float, _DissolveFunction_f2e25459dd4b4191a2560d4dec69ea4d, _DissolveFunction_f2e25459dd4b4191a2560d4dec69ea4d_Out_1_Float);
#if defined(_ALPHA_USEALPHAFADE)
float _Alpha_44b99eb84dd14e90b29479735ce12a2f_Out_0_Float = float(1);
#elif defined(_ALPHA_USEDISSOLVE)
float _Alpha_44b99eb84dd14e90b29479735ce12a2f_Out_0_Float = _DissolveFunction_f2e25459dd4b4191a2560d4dec69ea4d_Out_1_Float;
#else
float _Alpha_44b99eb84dd14e90b29479735ce12a2f_Out_0_Float = _DissolveFunction_f2e25459dd4b4191a2560d4dec69ea4d_Out_1_Float;
#endif
float3 _Multiply_b81e78107c1348568e2ca460ecfa1bf5_Out_2_Vector3;
Unity_Multiply_float3_float3(_Multiply_f315a0d4a350460cac800d610e97f940_Out_2_Vector3, (_Alpha_44b99eb84dd14e90b29479735ce12a2f_Out_0_Float.xxx), _Multiply_b81e78107c1348568e2ca460ecfa1bf5_Out_2_Vector3);
Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839;
float _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float;
SG_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float((_Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4).x, _Property_8c09dd5e25c243a2bb85094a1882ff8a_Out_0_Float, _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float, _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839, _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float);
float _Subtract_cde39acec3bd42bd9fd515093f563668_Out_2_Float;
Unity_Subtract_float(_DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float, _DissolveFunction_f2e25459dd4b4191a2560d4dec69ea4d_Out_1_Float, _Subtract_cde39acec3bd42bd9fd515093f563668_Out_2_Float);
float4 _Property_9e95c279011f4df8936fd5af6c6fbabd_Out_0_Vector4 = IsGammaSpace() ? LinearToSRGB(_EdgeCol) : _EdgeCol;
float4 _Multiply_c9fb8d409f774482a7fa55430ceeb0b3_Out_2_Vector4;
Unity_Multiply_float4_float4((_Subtract_cde39acec3bd42bd9fd515093f563668_Out_2_Float.xxxx), _Property_9e95c279011f4df8936fd5af6c6fbabd_Out_0_Vector4, _Multiply_c9fb8d409f774482a7fa55430ceeb0b3_Out_2_Vector4);
#if defined(_ALPHA_USEALPHAFADE)
float4 _Alpha_0750097e4b8d4a74b3cf79f11fd5e4c9_Out_0_Vector4 = float4(0, 0, 0, 0);
#elif defined(_ALPHA_USEDISSOLVE)
float4 _Alpha_0750097e4b8d4a74b3cf79f11fd5e4c9_Out_0_Vector4 = _Multiply_c9fb8d409f774482a7fa55430ceeb0b3_Out_2_Vector4;
#else
float4 _Alpha_0750097e4b8d4a74b3cf79f11fd5e4c9_Out_0_Vector4 = _Multiply_c9fb8d409f774482a7fa55430ceeb0b3_Out_2_Vector4;
#endif
float3 _Add_d1a4a928fa4c41cab002baeea611cd11_Out_2_Vector3;
Unity_Add_float3(_Multiply_b81e78107c1348568e2ca460ecfa1bf5_Out_2_Vector3, (_Alpha_0750097e4b8d4a74b3cf79f11fd5e4c9_Out_0_Vector4.xyz), _Add_d1a4a928fa4c41cab002baeea611cd11_Out_2_Vector3);
float _Property_74bea09b6c0a4e5586f5e2d00e200623_Out_0_Boolean = _UseSoftParticle;
float _Property_61904ec801494966be93ba27127fce7e_Out_0_Float = _SoftParticlePow;
float _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float;
Unity_SceneDepth_Linear01_float(float4(IN.NDCPosition.xy, 0, 0), _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float);
float _Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float;
Unity_Multiply_float_float(_ProjectionParams.z, _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float, _Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float);
float4 _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4 = IN.ScreenPosition;
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_R_1_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[0];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_G_2_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[1];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_B_3_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[2];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_A_4_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[3];
float _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float;
Unity_Subtract_float(_Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float, _Split_f77cd0d2d4f64678b52b7adc02d420b0_A_4_Float, _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float);
float _Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float;
Unity_Multiply_float_float(_Property_61904ec801494966be93ba27127fce7e_Out_0_Float, _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float, _Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float);
float _Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float;
Unity_Saturate_float(_Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float, _Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float);
float _Property_98dc79c8e12a428eaf567711ed6f86f7_Out_0_Boolean = _Use_Gradient_Mask;
float _Property_a7554ab79dc8436ba68dfdd6f54cad7f_Out_0_Boolean = _UseAlphaChannel;
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_R_1_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[0];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_G_2_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[1];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_B_3_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[2];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_A_4_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[3];
float4 _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4;
Unity_Branch_float4(_Property_a7554ab79dc8436ba68dfdd6f54cad7f_Out_0_Boolean, (_Split_e63cbbf3368745b49b3db5ebfefabbeb_A_4_Float.xxxx), _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4, _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4);
float4 _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4, _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4);
float4 _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4;
Unity_Multiply_float4_float4((_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float.xxxx), _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4, _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4);
float4 _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4;
Unity_Multiply_float4_float4((_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float.xxxx), _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4);
float4 _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4;
Unity_Branch_float4(_Property_98dc79c8e12a428eaf567711ed6f86f7_Out_0_Boolean, _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4, _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4, _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4);
float4 _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, (_DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float.xxxx), _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4);
float4 _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4, _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4, _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4);
#if defined(_ALPHA_USEALPHAFADE)
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4;
#elif defined(_ALPHA_USEDISSOLVE)
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4;
#else
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4;
#endif
float4 _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4;
Unity_Multiply_float4_float4((_Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float.xxxx), _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4, _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4);
float4 _Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4;
Unity_Branch_float4(_Property_74bea09b6c0a4e5586f5e2d00e200623_Out_0_Boolean, _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4, _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4, _Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4);
float _Property_0485d8daa98d40448b661182c4136d83_Out_0_Float = _Opacity;
float4 _Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4, (_Property_0485d8daa98d40448b661182c4136d83_Out_0_Float.xxxx), _Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4);
float4 _Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4;
Unity_Saturate_float4(_Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4, _Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4);
surface.BaseColor = _Add_d1a4a928fa4c41cab002baeea611cd11_Out_2_Vector3;
surface.Alpha = (_Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4).x;
surface.AlphaClipThreshold = float(0);
surface.BaseColor = VfxGraphicRGB(surface.BaseColor);
return surface;
}

// --------------------------------------------------
// Build Graph Inputs
#ifdef HAVE_VFX_MODIFICATION
#define VFX_SRP_ATTRIBUTES Attributes
#define VFX_SRP_VARYINGS Varyings
#define VFX_SRP_SURFACE_INPUTS SurfaceDescriptionInputs
#endif
VertexDescriptionInputs BuildVertexDescriptionInputs(Attributes input)
{
    VertexDescriptionInputs output;
    ZERO_INITIALIZE(VertexDescriptionInputs, output);

    output.ObjectSpaceNormal =                          input.normalOS;
    output.ObjectSpaceTangent =                         input.tangentOS.xyz;
    output.ObjectSpacePosition =                        input.positionOS;
#if UNITY_ANY_INSTANCING_ENABLED
#else // TODO: XR support for procedural instancing because in this case UNITY_ANY_INSTANCING_ENABLED is not defined and instanceID is incorrect.
#endif

    return output;
}
SurfaceDescriptionInputs BuildSurfaceDescriptionInputs(Varyings input)
{
    SurfaceDescriptionInputs output;
    ZERO_INITIALIZE(SurfaceDescriptionInputs, output);

#ifdef HAVE_VFX_MODIFICATION
#if VFX_USE_GRAPH_VALUES
    uint instanceActiveIndex = asuint(UNITY_ACCESS_INSTANCED_PROP(PerInstance, _InstanceActiveIndex));
    /* WARNING: $splice Could not find named fragment 'VFXLoadGraphValues' */
#endif
    /* WARNING: $splice Could not find named fragment 'VFXSetFragInputs' */

#endif

    





    output.WorldSpacePosition = input.positionWS;
    output.ScreenPosition = ComputeScreenPos(TransformWorldToHClip(input.positionWS), _ProjectionParams.x);

    #if UNITY_UV_STARTS_AT_TOP
    output.PixelPosition = float2(input.positionCS.x, (_ProjectionParams.x < 0) ? (_ScaledScreenParams.y - input.positionCS.y) : input.positionCS.y);
    #else
    output.PixelPosition = float2(input.positionCS.x, (_ProjectionParams.x > 0) ? (_ScaledScreenParams.y - input.positionCS.y) : input.positionCS.y);
    #endif

    output.NDCPosition = output.PixelPosition.xy / _ScaledScreenParams.xy;
    output.NDCPosition.y = 1.0f - output.NDCPosition.y;

    output.uv0 = input.texCoord0;
    output.uv1 = input.texCoord1;
    output.uv2 = input.texCoord2;
    output.VertexColor = input.color;
#if UNITY_ANY_INSTANCING_ENABLED
#else // TODO: XR support for procedural instancing because in this case UNITY_ANY_INSTANCING_ENABLED is not defined and instanceID is incorrect.
#endif
    output.TimeParameters = _TimeParameters.xyz; // This is mainly for LW as HD overwrite this value
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
#define BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN output.FaceSign =                    IS_FRONT_VFACE(input.cullFace, true, false);
#else
#define BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN
#endif
#undef BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN

        return output;
}

// --------------------------------------------------
// Main

#include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/Varyings.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/UnlitPass.hlsl"

// --------------------------------------------------
// Visual Effect Vertex Invocations
#ifdef HAVE_VFX_MODIFICATION
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/VisualEffectVertex.hlsl"
#endif

ENDHLSL
}
Pass
{
    Name "MotionVectors"
    Tags
    {
        "LightMode" = "MotionVectors"
    }

// Render State
Cull Off
ZTest LEqual
ZWrite On
ColorMask RG

// Debug
// <None>

// --------------------------------------------------
// Pass

HLSLPROGRAM

// Pragmas
#pragma target 3.5
#pragma multi_compile_instancing
#pragma vertex vert
#pragma fragment frag

// Keywords
// PassKeywords: <None>
#pragma shader_feature_local _ALPHA_USEALPHAFADE _ALPHA_USEDISSOLVE _ALPHA_USEBOTH
#pragma shader_feature_local _BLENDBETWEENMASK_MULTIPLY _BLENDBETWEENMASK_ADD _BLENDBETWEENMASK_SUBTRACT

#if defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_0
#elif defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_1
#elif defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_SUBTRACT)
#define KEYWORD_PERMUTATION_2
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_3
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_4
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_SUBTRACT)
#define KEYWORD_PERMUTATION_5
#elif defined(_ALPHA_USEBOTH) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_6
#elif defined(_ALPHA_USEBOTH) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_7
#else
#define KEYWORD_PERMUTATION_8
#endif


// Defines

#define ATTRIBUTES_NEED_TEXCOORD0
#define ATTRIBUTES_NEED_TEXCOORD1
#define ATTRIBUTES_NEED_TEXCOORD2
#define ATTRIBUTES_NEED_COLOR
#define VARYINGS_NEED_POSITION_WS
#define VARYINGS_NEED_TEXCOORD0
#define VARYINGS_NEED_TEXCOORD1
#define VARYINGS_NEED_TEXCOORD2
#define VARYINGS_NEED_COLOR
#define FEATURES_GRAPH_VERTEX
/* WARNING: $splice Could not find named fragment 'PassInstancing' */
#define SHADERPASS SHADERPASS_MOTION_VECTORS
#define _ALPHATEST_ON 1
#define REQUIRE_DEPTH_TEXTURE


// custom interpolator pre-include
/* WARNING: $splice Could not find named fragment 'sgci_CustomInterpolatorPreInclude' */

// Includes
#include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
#include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Texture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include_with_pragmas "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRenderingKeywords.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRendering.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Input.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/TextureStack.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/DebugMipmapStreamingMacros.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ShaderGraphFunctions.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/ShaderPass.hlsl"

// --------------------------------------------------
// Structs and Packing

// custom interpolators pre packing
/* WARNING: $splice Could not find named fragment 'CustomInterpolatorPrePacking' */

struct Attributes
{
 float3 positionOS : POSITION;
 float4 uv0 : TEXCOORD0;
 float4 uv1 : TEXCOORD1;
 float4 uv2 : TEXCOORD2;
 float4 color : COLOR;
#if UNITY_ANY_INSTANCING_ENABLED || defined(ATTRIBUTES_NEED_INSTANCEID)
 uint instanceID : INSTANCEID_SEMANTIC;
#endif
};
struct Varyings
{
 float4 positionCS : SV_POSITION;
 float3 positionWS;
 float4 texCoord0;
 float4 texCoord1;
 float4 texCoord2;
 float4 color;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
 uint instanceID : CUSTOM_INSTANCE_ID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
 uint stereoTargetEyeIndexAsBlendIdx0 : BLENDINDICES0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
 uint stereoTargetEyeIndexAsRTArrayIdx : SV_RenderTargetArrayIndex;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
 FRONT_FACE_TYPE cullFace : FRONT_FACE_SEMANTIC;
#endif
};
struct SurfaceDescriptionInputs
{
 float3 WorldSpacePosition;
 float4 ScreenPosition;
 float2 NDCPosition;
 float2 PixelPosition;
 float4 uv0;
 float4 uv1;
 float4 uv2;
 float4 VertexColor;
 float3 TimeParameters;
};
struct VertexDescriptionInputs
{
 float3 ObjectSpacePosition;
};
struct PackedVaryings
{
 float4 positionCS : SV_POSITION;
 float4 texCoord0 : INTERP0;
 float4 texCoord1 : INTERP1;
 float4 texCoord2 : INTERP2;
 float4 color : INTERP3;
 float3 positionWS : INTERP4;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
 uint instanceID : CUSTOM_INSTANCE_ID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
 uint stereoTargetEyeIndexAsBlendIdx0 : BLENDINDICES0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
 uint stereoTargetEyeIndexAsRTArrayIdx : SV_RenderTargetArrayIndex;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
 FRONT_FACE_TYPE cullFace : FRONT_FACE_SEMANTIC;
#endif
};

PackedVaryings PackVaryings (Varyings input)
{
PackedVaryings output;
ZERO_INITIALIZE(PackedVaryings, output);
output.positionCS = input.positionCS;
output.texCoord0.xyzw = input.texCoord0;
output.texCoord1.xyzw = input.texCoord1;
output.texCoord2.xyzw = input.texCoord2;
output.color.xyzw = input.color;
output.positionWS.xyz = input.positionWS;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
output.instanceID = input.instanceID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
output.stereoTargetEyeIndexAsBlendIdx0 = input.stereoTargetEyeIndexAsBlendIdx0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
output.stereoTargetEyeIndexAsRTArrayIdx = input.stereoTargetEyeIndexAsRTArrayIdx;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
output.cullFace = input.cullFace;
#endif
return output;
}

Varyings UnpackVaryings (PackedVaryings input)
{
Varyings output;
output.positionCS = input.positionCS;
output.texCoord0 = input.texCoord0.xyzw;
output.texCoord1 = input.texCoord1.xyzw;
output.texCoord2 = input.texCoord2.xyzw;
output.color = input.color.xyzw;
output.positionWS = input.positionWS.xyz;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
output.instanceID = input.instanceID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
output.stereoTargetEyeIndexAsBlendIdx0 = input.stereoTargetEyeIndexAsBlendIdx0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
output.stereoTargetEyeIndexAsRTArrayIdx = input.stereoTargetEyeIndexAsRTArrayIdx;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
output.cullFace = input.cullFace;
#endif
return output;
}


// --------------------------------------------------
// Graph

// Graph Properties
CBUFFER_START(UnityPerMaterial)
float4 Texture2D_3df04dddeab4420c8fa2aaeef72bcb87_TexelSize;
float _Emission;
float2 _MainTexTiling;
float2 _SubmaskScroll;
float _Dissolve_Falloff;
float2 _SubmaskOffset;
float4 _DissolveTex_TexelSize;
float2 _Dissolve_Scroll;
float2 _Dissolve_Tiling;
float _Use_Gradient_Mask;
float4 _GradientTex_TexelSize;
float2 _Gradient_Offset;
float2 _Gradient_tiling;
float _Rotation;
float _Use_Dissolve_Tex;
float _Simple_Noise_Scale;
float2 _Scroll;
float4 _MaskTex_TexelSize;
float2 _Offset;
float _OneMinus;
float _MainTexRotation;
float _Dissolve_Tex_Oneminus;
float2 _MainTexOffset;
float _MaskTexRot;
float _UseCustomdata_Color;
float _GradientMaskPower;
float _MaskPower;
float _Opacity;
float _UseSoftParticle;
float _SoftParticlePow;
float _DissovleTexRot;
float _DissolveStr;
float _Toon;
float _Toonstep;
float2 _MaskScroll;
float4 _SubmaskTex_TexelSize;
float _SubmaskRot;
float _UseCustomdataOffset;
float _EdgeWidth;
float4 _EdgeCol;
float _UseAlphaChannel;
UNITY_TEXTURE_STREAMING_DEBUG_VARS;
       float4 _VfxStyleTint;
    float _VfxStyleBrightness, _VfxStyleSaturation, _VfxStyleStrength, _VfxBands;
    float _VfxEdgeThreshold, _VfxEdgeSoftness, _VfxGlow, _VfxRingWidth, _VfxPulse;
CBUFFER_END
#include "Assets/09.VisualEffects/Styling/Shaders/VfxGraphic.hlsl"


// Object and Global properties
SAMPLER(SamplerState_Linear_Repeat);
TEXTURE2D(Texture2D_3df04dddeab4420c8fa2aaeef72bcb87);
SAMPLER(samplerTexture2D_3df04dddeab4420c8fa2aaeef72bcb87);
TEXTURE2D(_DissolveTex);
SAMPLER(sampler_DissolveTex);
TEXTURE2D(_GradientTex);
SAMPLER(sampler_GradientTex);
TEXTURE2D(_MaskTex);
SAMPLER(sampler_MaskTex);
TEXTURE2D(_SubmaskTex);
SAMPLER(sampler_SubmaskTex);

// Graph Includes
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Hashes.hlsl"

// -- Property used by ScenePickingPass
#ifdef SCENEPICKINGPASS
float4 _SelectionID;
#endif

// -- Properties used by SceneSelectionPass
#ifdef SCENESELECTIONPASS
int _ObjectId;
int _PassValue;
#endif

// Graph Functions

void Unity_SceneDepth_Linear01_float(float4 UV, out float Out)
{
    Out = Linear01Depth(SHADERGRAPH_SAMPLE_SCENE_DEPTH(UV.xy), _ZBufferParams);
}

void Unity_Multiply_float_float(float A, float B, out float Out)
{
Out = A * B;
}

void Unity_Subtract_float(float A, float B, out float Out)
{
    Out = A - B;
}

void Unity_Saturate_float(float In, out float Out)
{
    Out = saturate(In);
}

void Unity_Branch_float4(float Predicate, float4 True, float4 False, out float4 Out)
{
    Out = Predicate ? True : False;
}

void Unity_Rotate_Degrees_float(float2 UV, float2 Center, float Rotation, out float2 Out)
{
    Rotation = Rotation * (3.1415926f/180.0f);
    UV -= Center;
    float s, c;
    sincos(Rotation, s, c);
    float3 r3 = float3(-s, c, s);
    float2 r1;
    r1.y = dot(UV, r3.xy);
    r1.x = dot(UV, r3.yz);
    Out = r1 + Center;
}

void Unity_Multiply_float2_float2(float2 A, float2 B, out float2 Out)
{
Out = A * B;
}

void Unity_TilingAndOffset_float(float2 UV, float2 Tiling, float2 Offset, out float2 Out)
{
    Out = UV * Tiling + Offset;
}

void Unity_Branch_float2(float Predicate, float2 True, float2 False, out float2 Out)
{
    Out = Predicate ? True : False;
}

void Unity_Add_float2(float2 A, float2 B, out float2 Out)
{
    Out = A + B;
}

void Unity_Multiply_float4_float4(float4 A, float4 B, out float4 Out)
{
Out = A * B;
}

void Unity_Add_float4(float4 A, float4 B, out float4 Out)
{
    Out = A + B;
}

void Unity_Subtract_float4(float4 A, float4 B, out float4 Out)
{
    Out = A - B;
}

void Unity_Saturate_float4(float4 In, out float4 Out)
{
    Out = saturate(In);
}

void Unity_Add_float(float A, float B, out float Out)
{
    Out = A + B;
}

void Unity_Power_float4(float4 A, float4 B, out float4 Out)
{
    Out = pow(A, B);
}

void Unity_Posterize_float(float In, float Steps, out float Out)
{
    Out = floor(In * Steps) / Steps;
}

void Unity_OneMinus_float4(float4 In, out float4 Out)
{
    Out = 1 - In;
}

float Unity_SimpleNoise_ValueNoise_LegacySine_float (float2 uv)
{
float2 i = floor(uv);
float2 f = frac(uv);
f = f * f * (3.0 - 2.0 * f);
uv = abs(frac(uv) - 0.5);
float2 c0 = i + float2(0.0, 0.0);
float2 c1 = i + float2(1.0, 0.0);
float2 c2 = i + float2(0.0, 1.0);
float2 c3 = i + float2(1.0, 1.0);
float r0; Hash_LegacySine_2_1_float(c0, r0);
float r1; Hash_LegacySine_2_1_float(c1, r1);
float r2; Hash_LegacySine_2_1_float(c2, r2);
float r3; Hash_LegacySine_2_1_float(c3, r3);
float bottomOfGrid = lerp(r0, r1, f.x);
float topOfGrid = lerp(r2, r3, f.x);
float t = lerp(bottomOfGrid, topOfGrid, f.y);
return t;
}

void Unity_SimpleNoise_LegacySine_float(float2 UV, float Scale, out float Out)
{
float freq, amp;
Out = 0.0f;
freq = pow(2.0, float(0));
amp = pow(0.5, float(3-0));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
freq = pow(2.0, float(1));
amp = pow(0.5, float(3-1));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
freq = pow(2.0, float(2));
amp = pow(0.5, float(3-2));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
}

void Unity_Remap_float4(float4 In, float2 InMinMax, float2 OutMinMax, out float4 Out)
{
    Out = OutMinMax.x + (In - InMinMax.x) * (OutMinMax.y - OutMinMax.x) / (InMinMax.y - InMinMax.x);
}

void Unity_OneMinus_float(float In, out float Out)
{
    Out = 1 - In;
}

void Unity_Remap_float(float In, float2 InMinMax, float2 OutMinMax, out float Out)
{
    Out = OutMinMax.x + (In - InMinMax.x) * (OutMinMax.y - OutMinMax.x) / (InMinMax.y - InMinMax.x);
}

void Unity_Smoothstep_float(float Edge1, float Edge2, float In, out float Out)
{
    Out = smoothstep(Edge1, Edge2, In);
}

struct Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float
{
};

void SG_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float(float _In, float _Falloff, float _Dissolve_Amount, Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float IN, out float Out_1)
{
float _Property_eeee8a2874344100a20b0b4ea6f4baf7_Out_0_Float = _Dissolve_Amount;
float _Property_717f2d0a8b7548eba2a5c2d0682014a1_Out_0_Float = _Falloff;
float _Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float;
Unity_Subtract_float(float(0), _Property_717f2d0a8b7548eba2a5c2d0682014a1_Out_0_Float, _Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float);
float2 _Vector2_c594585d26104f1ebe2f74b30c3ddb15_Out_0_Vector2 = float2(_Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float, float(1));
float _Remap_b80cca194eed47779f695ee884a85873_Out_3_Float;
Unity_Remap_float(_Property_eeee8a2874344100a20b0b4ea6f4baf7_Out_0_Float, float2 (0, 1), _Vector2_c594585d26104f1ebe2f74b30c3ddb15_Out_0_Vector2, _Remap_b80cca194eed47779f695ee884a85873_Out_3_Float);
float _Property_5b830bd97ed34d2e88f77a80085ac278_Out_0_Float = _Falloff;
float _Add_482a802368b0454faa11641076ab77d1_Out_2_Float;
Unity_Add_float(_Remap_b80cca194eed47779f695ee884a85873_Out_3_Float, _Property_5b830bd97ed34d2e88f77a80085ac278_Out_0_Float, _Add_482a802368b0454faa11641076ab77d1_Out_2_Float);
float _Property_e26c36e394fc4b46b5ea2114eb5a6ec7_Out_0_Float = _In;
float _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float;
Unity_Smoothstep_float(_Remap_b80cca194eed47779f695ee884a85873_Out_3_Float, _Add_482a802368b0454faa11641076ab77d1_Out_2_Float, _Property_e26c36e394fc4b46b5ea2114eb5a6ec7_Out_0_Float, _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float);
Out_1 = _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float;
}

// Custom interpolators pre vertex
/* WARNING: $splice Could not find named fragment 'CustomInterpolatorPreVertex' */

// Graph Vertex
struct VertexDescription
{
float3 Position;
};

VertexDescription VertexDescriptionFunction(VertexDescriptionInputs IN)
{
VertexDescription description = (VertexDescription)0;
description.Position = IN.ObjectSpacePosition;
return description;
}

// Custom interpolators, pre surface
#ifdef FEATURES_GRAPH_VERTEX
Varyings CustomInterpolatorPassThroughFunc(inout Varyings output, VertexDescription input)
{
return output;
}
#define CUSTOMINTERPOLATOR_VARYPASSTHROUGH_FUNC
#endif

// Graph Pixel
struct SurfaceDescription
{
float Alpha;
float AlphaClipThreshold;
};

SurfaceDescription SurfaceDescriptionFunction(SurfaceDescriptionInputs IN)
{
SurfaceDescription surface = (SurfaceDescription)0;
float _Property_74bea09b6c0a4e5586f5e2d00e200623_Out_0_Boolean = _UseSoftParticle;
float _Property_61904ec801494966be93ba27127fce7e_Out_0_Float = _SoftParticlePow;
float _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float;
Unity_SceneDepth_Linear01_float(float4(IN.NDCPosition.xy, 0, 0), _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float);
float _Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float;
Unity_Multiply_float_float(_ProjectionParams.z, _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float, _Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float);
float4 _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4 = IN.ScreenPosition;
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_R_1_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[0];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_G_2_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[1];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_B_3_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[2];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_A_4_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[3];
float _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float;
Unity_Subtract_float(_Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float, _Split_f77cd0d2d4f64678b52b7adc02d420b0_A_4_Float, _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float);
float _Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float;
Unity_Multiply_float_float(_Property_61904ec801494966be93ba27127fce7e_Out_0_Float, _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float, _Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float);
float _Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float;
Unity_Saturate_float(_Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float, _Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float);
float _Property_98dc79c8e12a428eaf567711ed6f86f7_Out_0_Boolean = _Use_Gradient_Mask;
float _Property_21d826a222d74a1a955da1f10c9ee4dc_Out_0_Boolean = _UseCustomdata_Color;
float4 _UV_002ecb90ef904b5bb2b09e93640a43f0_Out_0_Vector4 = IN.uv1;
float4 _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4;
Unity_Branch_float4(_Property_21d826a222d74a1a955da1f10c9ee4dc_Out_0_Boolean, _UV_002ecb90ef904b5bb2b09e93640a43f0_Out_0_Vector4, IN.VertexColor, _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4);
float _Split_b3c01ec7b87b479899d21e41a78e7b89_R_1_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[0];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_G_2_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[1];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_B_3_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[2];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[3];
float _Property_a7554ab79dc8436ba68dfdd6f54cad7f_Out_0_Boolean = _UseAlphaChannel;
float _Property_c377ab22cf2f48c8abf31b2672a1acc4_Out_0_Boolean = _Toon;
UnityTexture2D _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_MaskTex, sampler_MaskTex, _MaskTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_d017a47dbf4e47e3aabb8221f86e5f24_Out_0_Float = _MaskTexRot;
float2 _Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_d017a47dbf4e47e3aabb8221f86e5f24_Out_0_Float, _Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2);
float2 _Property_2588eefa81294092a6174b97eda30aa0_Out_0_Vector2 = _MaskScroll;
float2 _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_2588eefa81294092a6174b97eda30aa0_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2);
float2 _TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2, float2 (1, 1), _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2, _TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2);
float _Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean = _UseCustomdataOffset;
float4 _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4 = IN.uv2;
float _Split_1b9ffeef96544725af034fe0699fffc5_R_1_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[0];
float _Split_1b9ffeef96544725af034fe0699fffc5_G_2_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[1];
float _Split_1b9ffeef96544725af034fe0699fffc5_B_3_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[2];
float _Split_1b9ffeef96544725af034fe0699fffc5_A_4_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[3];
float2 _Vector2_f4e0efdb2d6c4bd280661b52bf21530a_Out_0_Vector2 = float2(_Split_1b9ffeef96544725af034fe0699fffc5_R_1_Float, _Split_1b9ffeef96544725af034fe0699fffc5_G_2_Float);
float2 _Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2;
Unity_Branch_float2(_Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean, _Vector2_f4e0efdb2d6c4bd280661b52bf21530a_Out_0_Vector2, float2(0, 0), _Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2);
float2 _Property_02b1275544464aa081b810145f8d9590_Out_0_Vector2 = _Offset;
float2 _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2;
Unity_Add_float2(_Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2, _Property_02b1275544464aa081b810145f8d9590_Out_0_Vector2, _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2);
float2 _TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2;
Unity_TilingAndOffset_float(_TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2, float2 (1, 1), _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2, _TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2);
float4 _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.tex, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.samplerstate, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2) );
if (_Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_R_4_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.r;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_G_5_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.g;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_B_6_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.b;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_A_7_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.a;
UnityTexture2D _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_SubmaskTex, sampler_SubmaskTex, _SubmaskTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_378014711c614e6ba1a5b59df6bf6657_Out_0_Float = _SubmaskRot;
float2 _Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_378014711c614e6ba1a5b59df6bf6657_Out_0_Float, _Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2);
float2 _Property_836b556b993247a998702deac2e7c531_Out_0_Vector2 = _SubmaskScroll;
float2 _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_836b556b993247a998702deac2e7c531_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2);
float2 _TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2, float2 (1, 1), _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2, _TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2);
float2 _Property_1ea177c0f63942b88e51f81212bc5bb6_Out_0_Vector2 = _SubmaskOffset;
float2 _Vector2_cb72f534165e4b70b2b89d8954e2ec05_Out_0_Vector2 = float2(_Split_1b9ffeef96544725af034fe0699fffc5_B_3_Float, _Split_1b9ffeef96544725af034fe0699fffc5_A_4_Float);
float2 _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2;
Unity_Branch_float2(_Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean, _Vector2_cb72f534165e4b70b2b89d8954e2ec05_Out_0_Vector2, float2(0, 0), _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2);
float2 _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2;
Unity_Add_float2(_Property_1ea177c0f63942b88e51f81212bc5bb6_Out_0_Vector2, _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2, _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2);
float2 _TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2;
Unity_TilingAndOffset_float(_TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2, float2 (1, 1), _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2, _TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2);
float4 _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.tex, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.samplerstate, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2) );
if (_Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_R_4_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.r;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_G_5_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.g;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_B_6_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.b;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_A_7_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.a;
float4 _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4;
Unity_Multiply_float4_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4);
float4 _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4;
Unity_Add_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4);
float4 _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4;
Unity_Subtract_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4);
#if defined(_BLENDBETWEENMASK_MULTIPLY)
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4;
#elif defined(_BLENDBETWEENMASK_ADD)
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4;
#else
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4;
#endif
float4 _Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4;
Unity_Saturate_float4(_BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4, _Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4);
float _Property_7423ef7feb044b2687c32b7754590106_Out_0_Float = _MaskPower;
float _Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float;
Unity_Add_float(_Property_7423ef7feb044b2687c32b7754590106_Out_0_Float, float(1), _Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float);
float4 _Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4;
Unity_Power_float4(_Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4, (_Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float.xxxx), _Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4);
float4 _Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4;
Unity_Saturate_float4(_Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4, _Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4);
UnityTexture2D _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D = UnityBuildTexture2DStructInternal(Texture2D_3df04dddeab4420c8fa2aaeef72bcb87, samplerTexture2D_3df04dddeab4420c8fa2aaeef72bcb87, Texture2D_3df04dddeab4420c8fa2aaeef72bcb87_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float2 _Property_7f5e82079e1e49bea5f5356fdf062f04_Out_0_Vector2 = _Scroll;
float2 _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_7f5e82079e1e49bea5f5356fdf062f04_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2);
float2 _TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2;
Unity_TilingAndOffset_float(IN.uv0.xy, float2 (1, 1), _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2, _TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2);
float _Property_dd88f0652b1448bd8b052955022cc986_Out_0_Float = _MainTexRotation;
float2 _Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2;
Unity_Rotate_Degrees_float(_TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2, float2 (0.5, 0.5), _Property_dd88f0652b1448bd8b052955022cc986_Out_0_Float, _Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2);
float2 _Property_44f61f7ccb41402796dfc20f9c35e89e_Out_0_Vector2 = _MainTexTiling;
float2 _Property_ac4592a5cc424fb98f7b8da25a7b6f20_Out_0_Vector2 = _MainTexOffset;
float2 _TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2, _Property_44f61f7ccb41402796dfc20f9c35e89e_Out_0_Vector2, _Property_ac4592a5cc424fb98f7b8da25a7b6f20_Out_0_Vector2, _TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2);
float4 _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.tex, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.samplerstate, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2) );
if (_Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_R_4_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.r;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_G_5_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.g;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_B_6_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.b;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_A_7_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.a;
float4 _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4;
Unity_Multiply_float4_float4(_Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4, _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4, _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4);
float _Split_653e4b7cde284a78b94cf0079077ca09_R_1_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[0];
float _Split_653e4b7cde284a78b94cf0079077ca09_G_2_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[1];
float _Split_653e4b7cde284a78b94cf0079077ca09_B_3_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[2];
float _Split_653e4b7cde284a78b94cf0079077ca09_A_4_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[3];
float _Property_69f24095e2334d82986d6b05968d2ef7_Out_0_Float = _Toonstep;
float _Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float;
Unity_Posterize_float(_Split_653e4b7cde284a78b94cf0079077ca09_R_1_Float, _Property_69f24095e2334d82986d6b05968d2ef7_Out_0_Float, _Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float);
float4 _Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4;
Unity_Branch_float4(_Property_c377ab22cf2f48c8abf31b2672a1acc4_Out_0_Boolean, (_Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float.xxxx), _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4, _Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4);
float4 _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4;
Unity_Saturate_float4(_Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4, _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4);
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_R_1_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[0];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_G_2_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[1];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_B_3_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[2];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_A_4_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[3];
float4 _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4;
Unity_Branch_float4(_Property_a7554ab79dc8436ba68dfdd6f54cad7f_Out_0_Boolean, (_Split_e63cbbf3368745b49b3db5ebfefabbeb_A_4_Float.xxxx), _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4, _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4);
float _Property_ab2f79898b7e4d1c80725a69010751cd_Out_0_Boolean = _OneMinus;
UnityTexture2D _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_GradientTex, sampler_GradientTex, _GradientTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_f7fc5ac30ced494baa7f02e22d333281_Out_0_Float = _Rotation;
float2 _Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_f7fc5ac30ced494baa7f02e22d333281_Out_0_Float, _Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2);
float2 _Property_fb375985bd0c4fb7ba567320235aabd1_Out_0_Vector2 = _Gradient_tiling;
float2 _Property_52e37ebec4b749e8a130a3cf927fbe97_Out_0_Vector2 = _Gradient_Offset;
float2 _TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2, _Property_fb375985bd0c4fb7ba567320235aabd1_Out_0_Vector2, _Property_52e37ebec4b749e8a130a3cf927fbe97_Out_0_Vector2, _TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2);
float4 _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.tex, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.samplerstate, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2) );
if (_Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_R_4_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.r;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_G_5_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.g;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_B_6_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.b;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_A_7_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.a;
float4 _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4;
Unity_OneMinus_float4(_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4);
float4 _Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4;
Unity_Branch_float4(_Property_ab2f79898b7e4d1c80725a69010751cd_Out_0_Boolean, _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4, _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4);
float _Property_9fba70ce4dc9465a81f0e5d4ec154bd9_Out_0_Float = _GradientMaskPower;
float _Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float;
Unity_Add_float(_Property_9fba70ce4dc9465a81f0e5d4ec154bd9_Out_0_Float, float(1), _Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float);
float4 _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4;
Unity_Power_float4(_Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4, (_Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float.xxxx), _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4);
float4 _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4, _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4);
float4 _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4;
Unity_Multiply_float4_float4((_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float.xxxx), _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4, _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4);
float4 _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4;
Unity_Multiply_float4_float4((_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float.xxxx), _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4);
float4 _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4;
Unity_Branch_float4(_Property_98dc79c8e12a428eaf567711ed6f86f7_Out_0_Boolean, _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4, _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4, _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4);
float _Property_4b0c67c7105f4f0e83e12e082532a857_Out_0_Boolean = _Use_Gradient_Mask;
float _Property_5f65b13c50194581b82fcadceb6d56c1_Out_0_Float = _DissolveStr;
float _Property_8a8b8fa7eb644e639f11fcd4fb4ed084_Out_0_Boolean = _Use_Dissolve_Tex;
float _Property_30c9ef22356f487b846873e7de53ae2b_Out_0_Boolean = _Dissolve_Tex_Oneminus;
UnityTexture2D _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_DissolveTex, sampler_DissolveTex, _DissolveTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_19e97d6d8b6749a8a1b96eccfa2d0759_Out_0_Float = _DissovleTexRot;
float2 _Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_19e97d6d8b6749a8a1b96eccfa2d0759_Out_0_Float, _Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2);
float2 _Property_3a64af798e3b4e4ca408f03fc819cecd_Out_0_Vector2 = _Dissolve_Tiling;
float2 _Property_47120f0871f147faa98c3721be37e752_Out_0_Vector2 = _Dissolve_Scroll;
float2 _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2;
Unity_Multiply_float2_float2((IN.TimeParameters.x.xx), _Property_47120f0871f147faa98c3721be37e752_Out_0_Vector2, _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2);
float2 _TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2, _Property_3a64af798e3b4e4ca408f03fc819cecd_Out_0_Vector2, _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2, _TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2);
float4 _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.tex, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.samplerstate, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2) );
if (_Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_R_4_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.r;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_G_5_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.g;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_B_6_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.b;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_A_7_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.a;
float4 _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4;
Unity_OneMinus_float4(_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4);
float4 _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4;
Unity_Branch_float4(_Property_30c9ef22356f487b846873e7de53ae2b_Out_0_Boolean, _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4, _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4);
float _Property_f99515c608734f36846c4e926e9306af_Out_0_Float = _Simple_Noise_Scale;
float _SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float;
Unity_SimpleNoise_LegacySine_float(_TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2, _Property_f99515c608734f36846c4e926e9306af_Out_0_Float, _SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float);
float4 _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4;
Unity_Branch_float4(_Property_8a8b8fa7eb644e639f11fcd4fb4ed084_Out_0_Boolean, _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4, (_SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float.xxxx), _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4);
float4 _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4;
Unity_Multiply_float4_float4((_Property_5f65b13c50194581b82fcadceb6d56c1_Out_0_Float.xxxx), _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4, _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4);
float4 _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4;
Unity_Multiply_float4_float4(_Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4, _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4, _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4);
float4 _Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4;
Unity_Branch_float4(_Property_4b0c67c7105f4f0e83e12e082532a857_Out_0_Boolean, _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4, _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4, _Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4);
float4 _Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4;
Unity_Remap_float4(_Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4, float2 (0, 1), float2 (0.2, 0.9), _Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4);
float _Property_8c09dd5e25c243a2bb85094a1882ff8a_Out_0_Float = _Dissolve_Falloff;
float _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float;
Unity_OneMinus_float(_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float, _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float);
Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839;
float _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float;
SG_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float((_Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4).x, _Property_8c09dd5e25c243a2bb85094a1882ff8a_Out_0_Float, _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float, _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839, _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float);
float4 _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, (_DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float.xxxx), _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4);
float4 _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4, _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4, _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4);
#if defined(_ALPHA_USEALPHAFADE)
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4;
#elif defined(_ALPHA_USEDISSOLVE)
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4;
#else
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4;
#endif
float4 _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4;
Unity_Multiply_float4_float4((_Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float.xxxx), _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4, _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4);
float4 _Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4;
Unity_Branch_float4(_Property_74bea09b6c0a4e5586f5e2d00e200623_Out_0_Boolean, _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4, _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4, _Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4);
float _Property_0485d8daa98d40448b661182c4136d83_Out_0_Float = _Opacity;
float4 _Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4, (_Property_0485d8daa98d40448b661182c4136d83_Out_0_Float.xxxx), _Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4);
float4 _Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4;
Unity_Saturate_float4(_Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4, _Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4);
surface.Alpha = (_Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4).x;
surface.AlphaClipThreshold = float(0);
return surface;
}

// --------------------------------------------------
// Build Graph Inputs
#ifdef HAVE_VFX_MODIFICATION
#define VFX_SRP_ATTRIBUTES Attributes
#define VFX_SRP_VARYINGS Varyings
#define VFX_SRP_SURFACE_INPUTS SurfaceDescriptionInputs
#endif
VertexDescriptionInputs BuildVertexDescriptionInputs(Attributes input)
{
    VertexDescriptionInputs output;
    ZERO_INITIALIZE(VertexDescriptionInputs, output);

    output.ObjectSpacePosition =                        input.positionOS;
#if UNITY_ANY_INSTANCING_ENABLED
#else // TODO: XR support for procedural instancing because in this case UNITY_ANY_INSTANCING_ENABLED is not defined and instanceID is incorrect.
#endif

    return output;
}
SurfaceDescriptionInputs BuildSurfaceDescriptionInputs(Varyings input)
{
    SurfaceDescriptionInputs output;
    ZERO_INITIALIZE(SurfaceDescriptionInputs, output);

#ifdef HAVE_VFX_MODIFICATION
#if VFX_USE_GRAPH_VALUES
    uint instanceActiveIndex = asuint(UNITY_ACCESS_INSTANCED_PROP(PerInstance, _InstanceActiveIndex));
    /* WARNING: $splice Could not find named fragment 'VFXLoadGraphValues' */
#endif
    /* WARNING: $splice Could not find named fragment 'VFXSetFragInputs' */

#endif

    





    output.WorldSpacePosition = input.positionWS;
    output.ScreenPosition = ComputeScreenPos(TransformWorldToHClip(input.positionWS), _ProjectionParams.x);

    #if UNITY_UV_STARTS_AT_TOP
    output.PixelPosition = float2(input.positionCS.x, (_ProjectionParams.x < 0) ? (_ScaledScreenParams.y - input.positionCS.y) : input.positionCS.y);
    #else
    output.PixelPosition = float2(input.positionCS.x, (_ProjectionParams.x > 0) ? (_ScaledScreenParams.y - input.positionCS.y) : input.positionCS.y);
    #endif

    output.NDCPosition = output.PixelPosition.xy / _ScaledScreenParams.xy;
    output.NDCPosition.y = 1.0f - output.NDCPosition.y;

    output.uv0 = input.texCoord0;
    output.uv1 = input.texCoord1;
    output.uv2 = input.texCoord2;
    output.VertexColor = input.color;
#if UNITY_ANY_INSTANCING_ENABLED
#else // TODO: XR support for procedural instancing because in this case UNITY_ANY_INSTANCING_ENABLED is not defined and instanceID is incorrect.
#endif
    output.TimeParameters = _TimeParameters.xyz; // This is mainly for LW as HD overwrite this value
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
#define BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN output.FaceSign =                    IS_FRONT_VFACE(input.cullFace, true, false);
#else
#define BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN
#endif
#undef BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN

        return output;
}

// --------------------------------------------------
// Main

#include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/Varyings.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/MotionVectorPass.hlsl"

// --------------------------------------------------
// Visual Effect Vertex Invocations
#ifdef HAVE_VFX_MODIFICATION
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/VisualEffectVertex.hlsl"
#endif

ENDHLSL
}
Pass
{
    Name "DepthNormalsOnly"
    Tags
    {
        "LightMode" = "DepthNormalsOnly"
    }

// Render State
Cull Off
ZTest LEqual
ZWrite On

// Debug
// <None>

// --------------------------------------------------
// Pass

HLSLPROGRAM

// Pragmas
#pragma target 2.0
#pragma multi_compile_instancing
#pragma vertex vert
#pragma fragment frag

// Keywords
#pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
#pragma shader_feature_local _ALPHA_USEALPHAFADE _ALPHA_USEDISSOLVE _ALPHA_USEBOTH
#pragma shader_feature_local _BLENDBETWEENMASK_MULTIPLY _BLENDBETWEENMASK_ADD _BLENDBETWEENMASK_SUBTRACT

#if defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_0
#elif defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_1
#elif defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_SUBTRACT)
#define KEYWORD_PERMUTATION_2
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_3
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_4
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_SUBTRACT)
#define KEYWORD_PERMUTATION_5
#elif defined(_ALPHA_USEBOTH) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_6
#elif defined(_ALPHA_USEBOTH) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_7
#else
#define KEYWORD_PERMUTATION_8
#endif


// Defines

#define ATTRIBUTES_NEED_NORMAL
#define ATTRIBUTES_NEED_TANGENT
#define ATTRIBUTES_NEED_TEXCOORD0
#define ATTRIBUTES_NEED_TEXCOORD1
#define ATTRIBUTES_NEED_TEXCOORD2
#define ATTRIBUTES_NEED_COLOR
#define FEATURES_GRAPH_VERTEX_NORMAL_OUTPUT
#define FEATURES_GRAPH_VERTEX_TANGENT_OUTPUT
#define VARYINGS_NEED_POSITION_WS
#define VARYINGS_NEED_NORMAL_WS
#define VARYINGS_NEED_TEXCOORD0
#define VARYINGS_NEED_TEXCOORD1
#define VARYINGS_NEED_TEXCOORD2
#define VARYINGS_NEED_COLOR
#define FEATURES_GRAPH_VERTEX
/* WARNING: $splice Could not find named fragment 'PassInstancing' */
#define SHADERPASS SHADERPASS_DEPTHNORMALSONLY
#define _SURFACE_TYPE_TRANSPARENT 1
#define _ALPHATEST_ON 1
#define REQUIRE_DEPTH_TEXTURE


// custom interpolator pre-include
/* WARNING: $splice Could not find named fragment 'sgci_CustomInterpolatorPreInclude' */

// Includes
#include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
#include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Texture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include_with_pragmas "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRenderingKeywords.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRendering.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Input.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/TextureStack.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/DebugMipmapStreamingMacros.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ShaderGraphFunctions.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/ShaderPass.hlsl"

// --------------------------------------------------
// Structs and Packing

// custom interpolators pre packing
/* WARNING: $splice Could not find named fragment 'CustomInterpolatorPrePacking' */

struct Attributes
{
 float3 positionOS : POSITION;
 float3 normalOS : NORMAL;
 float4 tangentOS : TANGENT;
 float4 uv0 : TEXCOORD0;
 float4 uv1 : TEXCOORD1;
 float4 uv2 : TEXCOORD2;
 float4 color : COLOR;
#if UNITY_ANY_INSTANCING_ENABLED || defined(ATTRIBUTES_NEED_INSTANCEID)
 uint instanceID : INSTANCEID_SEMANTIC;
#endif
};
struct Varyings
{
 float4 positionCS : SV_POSITION;
 float3 positionWS;
 float3 normalWS;
 float4 texCoord0;
 float4 texCoord1;
 float4 texCoord2;
 float4 color;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
 uint instanceID : CUSTOM_INSTANCE_ID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
 uint stereoTargetEyeIndexAsBlendIdx0 : BLENDINDICES0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
 uint stereoTargetEyeIndexAsRTArrayIdx : SV_RenderTargetArrayIndex;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
 FRONT_FACE_TYPE cullFace : FRONT_FACE_SEMANTIC;
#endif
};
struct SurfaceDescriptionInputs
{
 float3 WorldSpacePosition;
 float4 ScreenPosition;
 float2 NDCPosition;
 float2 PixelPosition;
 float4 uv0;
 float4 uv1;
 float4 uv2;
 float4 VertexColor;
 float3 TimeParameters;
};
struct VertexDescriptionInputs
{
 float3 ObjectSpaceNormal;
 float3 ObjectSpaceTangent;
 float3 ObjectSpacePosition;
};
struct PackedVaryings
{
 float4 positionCS : SV_POSITION;
 float4 texCoord0 : INTERP0;
 float4 texCoord1 : INTERP1;
 float4 texCoord2 : INTERP2;
 float4 color : INTERP3;
 float3 positionWS : INTERP4;
 float3 normalWS : INTERP5;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
 uint instanceID : CUSTOM_INSTANCE_ID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
 uint stereoTargetEyeIndexAsBlendIdx0 : BLENDINDICES0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
 uint stereoTargetEyeIndexAsRTArrayIdx : SV_RenderTargetArrayIndex;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
 FRONT_FACE_TYPE cullFace : FRONT_FACE_SEMANTIC;
#endif
};

PackedVaryings PackVaryings (Varyings input)
{
PackedVaryings output;
ZERO_INITIALIZE(PackedVaryings, output);
output.positionCS = input.positionCS;
output.texCoord0.xyzw = input.texCoord0;
output.texCoord1.xyzw = input.texCoord1;
output.texCoord2.xyzw = input.texCoord2;
output.color.xyzw = input.color;
output.positionWS.xyz = input.positionWS;
output.normalWS.xyz = input.normalWS;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
output.instanceID = input.instanceID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
output.stereoTargetEyeIndexAsBlendIdx0 = input.stereoTargetEyeIndexAsBlendIdx0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
output.stereoTargetEyeIndexAsRTArrayIdx = input.stereoTargetEyeIndexAsRTArrayIdx;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
output.cullFace = input.cullFace;
#endif
return output;
}

Varyings UnpackVaryings (PackedVaryings input)
{
Varyings output;
output.positionCS = input.positionCS;
output.texCoord0 = input.texCoord0.xyzw;
output.texCoord1 = input.texCoord1.xyzw;
output.texCoord2 = input.texCoord2.xyzw;
output.color = input.color.xyzw;
output.positionWS = input.positionWS.xyz;
output.normalWS = input.normalWS.xyz;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
output.instanceID = input.instanceID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
output.stereoTargetEyeIndexAsBlendIdx0 = input.stereoTargetEyeIndexAsBlendIdx0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
output.stereoTargetEyeIndexAsRTArrayIdx = input.stereoTargetEyeIndexAsRTArrayIdx;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
output.cullFace = input.cullFace;
#endif
return output;
}


// --------------------------------------------------
// Graph

// Graph Properties
CBUFFER_START(UnityPerMaterial)
float4 Texture2D_3df04dddeab4420c8fa2aaeef72bcb87_TexelSize;
float _Emission;
float2 _MainTexTiling;
float2 _SubmaskScroll;
float _Dissolve_Falloff;
float2 _SubmaskOffset;
float4 _DissolveTex_TexelSize;
float2 _Dissolve_Scroll;
float2 _Dissolve_Tiling;
float _Use_Gradient_Mask;
float4 _GradientTex_TexelSize;
float2 _Gradient_Offset;
float2 _Gradient_tiling;
float _Rotation;
float _Use_Dissolve_Tex;
float _Simple_Noise_Scale;
float2 _Scroll;
float4 _MaskTex_TexelSize;
float2 _Offset;
float _OneMinus;
float _MainTexRotation;
float _Dissolve_Tex_Oneminus;
float2 _MainTexOffset;
float _MaskTexRot;
float _UseCustomdata_Color;
float _GradientMaskPower;
float _MaskPower;
float _Opacity;
float _UseSoftParticle;
float _SoftParticlePow;
float _DissovleTexRot;
float _DissolveStr;
float _Toon;
float _Toonstep;
float2 _MaskScroll;
float4 _SubmaskTex_TexelSize;
float _SubmaskRot;
float _UseCustomdataOffset;
float _EdgeWidth;
float4 _EdgeCol;
float _UseAlphaChannel;
UNITY_TEXTURE_STREAMING_DEBUG_VARS;
       float4 _VfxStyleTint;
    float _VfxStyleBrightness, _VfxStyleSaturation, _VfxStyleStrength, _VfxBands;
    float _VfxEdgeThreshold, _VfxEdgeSoftness, _VfxGlow, _VfxRingWidth, _VfxPulse;
CBUFFER_END
#include "Assets/09.VisualEffects/Styling/Shaders/VfxGraphic.hlsl"


// Object and Global properties
SAMPLER(SamplerState_Linear_Repeat);
TEXTURE2D(Texture2D_3df04dddeab4420c8fa2aaeef72bcb87);
SAMPLER(samplerTexture2D_3df04dddeab4420c8fa2aaeef72bcb87);
TEXTURE2D(_DissolveTex);
SAMPLER(sampler_DissolveTex);
TEXTURE2D(_GradientTex);
SAMPLER(sampler_GradientTex);
TEXTURE2D(_MaskTex);
SAMPLER(sampler_MaskTex);
TEXTURE2D(_SubmaskTex);
SAMPLER(sampler_SubmaskTex);

// Graph Includes
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Hashes.hlsl"

// -- Property used by ScenePickingPass
#ifdef SCENEPICKINGPASS
float4 _SelectionID;
#endif

// -- Properties used by SceneSelectionPass
#ifdef SCENESELECTIONPASS
int _ObjectId;
int _PassValue;
#endif

// Graph Functions

void Unity_SceneDepth_Linear01_float(float4 UV, out float Out)
{
    Out = Linear01Depth(SHADERGRAPH_SAMPLE_SCENE_DEPTH(UV.xy), _ZBufferParams);
}

void Unity_Multiply_float_float(float A, float B, out float Out)
{
Out = A * B;
}

void Unity_Subtract_float(float A, float B, out float Out)
{
    Out = A - B;
}

void Unity_Saturate_float(float In, out float Out)
{
    Out = saturate(In);
}

void Unity_Branch_float4(float Predicate, float4 True, float4 False, out float4 Out)
{
    Out = Predicate ? True : False;
}

void Unity_Rotate_Degrees_float(float2 UV, float2 Center, float Rotation, out float2 Out)
{
    Rotation = Rotation * (3.1415926f/180.0f);
    UV -= Center;
    float s, c;
    sincos(Rotation, s, c);
    float3 r3 = float3(-s, c, s);
    float2 r1;
    r1.y = dot(UV, r3.xy);
    r1.x = dot(UV, r3.yz);
    Out = r1 + Center;
}

void Unity_Multiply_float2_float2(float2 A, float2 B, out float2 Out)
{
Out = A * B;
}

void Unity_TilingAndOffset_float(float2 UV, float2 Tiling, float2 Offset, out float2 Out)
{
    Out = UV * Tiling + Offset;
}

void Unity_Branch_float2(float Predicate, float2 True, float2 False, out float2 Out)
{
    Out = Predicate ? True : False;
}

void Unity_Add_float2(float2 A, float2 B, out float2 Out)
{
    Out = A + B;
}

void Unity_Multiply_float4_float4(float4 A, float4 B, out float4 Out)
{
Out = A * B;
}

void Unity_Add_float4(float4 A, float4 B, out float4 Out)
{
    Out = A + B;
}

void Unity_Subtract_float4(float4 A, float4 B, out float4 Out)
{
    Out = A - B;
}

void Unity_Saturate_float4(float4 In, out float4 Out)
{
    Out = saturate(In);
}

void Unity_Add_float(float A, float B, out float Out)
{
    Out = A + B;
}

void Unity_Power_float4(float4 A, float4 B, out float4 Out)
{
    Out = pow(A, B);
}

void Unity_Posterize_float(float In, float Steps, out float Out)
{
    Out = floor(In * Steps) / Steps;
}

void Unity_OneMinus_float4(float4 In, out float4 Out)
{
    Out = 1 - In;
}

float Unity_SimpleNoise_ValueNoise_LegacySine_float (float2 uv)
{
float2 i = floor(uv);
float2 f = frac(uv);
f = f * f * (3.0 - 2.0 * f);
uv = abs(frac(uv) - 0.5);
float2 c0 = i + float2(0.0, 0.0);
float2 c1 = i + float2(1.0, 0.0);
float2 c2 = i + float2(0.0, 1.0);
float2 c3 = i + float2(1.0, 1.0);
float r0; Hash_LegacySine_2_1_float(c0, r0);
float r1; Hash_LegacySine_2_1_float(c1, r1);
float r2; Hash_LegacySine_2_1_float(c2, r2);
float r3; Hash_LegacySine_2_1_float(c3, r3);
float bottomOfGrid = lerp(r0, r1, f.x);
float topOfGrid = lerp(r2, r3, f.x);
float t = lerp(bottomOfGrid, topOfGrid, f.y);
return t;
}

void Unity_SimpleNoise_LegacySine_float(float2 UV, float Scale, out float Out)
{
float freq, amp;
Out = 0.0f;
freq = pow(2.0, float(0));
amp = pow(0.5, float(3-0));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
freq = pow(2.0, float(1));
amp = pow(0.5, float(3-1));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
freq = pow(2.0, float(2));
amp = pow(0.5, float(3-2));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
}

void Unity_Remap_float4(float4 In, float2 InMinMax, float2 OutMinMax, out float4 Out)
{
    Out = OutMinMax.x + (In - InMinMax.x) * (OutMinMax.y - OutMinMax.x) / (InMinMax.y - InMinMax.x);
}

void Unity_OneMinus_float(float In, out float Out)
{
    Out = 1 - In;
}

void Unity_Remap_float(float In, float2 InMinMax, float2 OutMinMax, out float Out)
{
    Out = OutMinMax.x + (In - InMinMax.x) * (OutMinMax.y - OutMinMax.x) / (InMinMax.y - InMinMax.x);
}

void Unity_Smoothstep_float(float Edge1, float Edge2, float In, out float Out)
{
    Out = smoothstep(Edge1, Edge2, In);
}

struct Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float
{
};

void SG_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float(float _In, float _Falloff, float _Dissolve_Amount, Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float IN, out float Out_1)
{
float _Property_eeee8a2874344100a20b0b4ea6f4baf7_Out_0_Float = _Dissolve_Amount;
float _Property_717f2d0a8b7548eba2a5c2d0682014a1_Out_0_Float = _Falloff;
float _Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float;
Unity_Subtract_float(float(0), _Property_717f2d0a8b7548eba2a5c2d0682014a1_Out_0_Float, _Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float);
float2 _Vector2_c594585d26104f1ebe2f74b30c3ddb15_Out_0_Vector2 = float2(_Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float, float(1));
float _Remap_b80cca194eed47779f695ee884a85873_Out_3_Float;
Unity_Remap_float(_Property_eeee8a2874344100a20b0b4ea6f4baf7_Out_0_Float, float2 (0, 1), _Vector2_c594585d26104f1ebe2f74b30c3ddb15_Out_0_Vector2, _Remap_b80cca194eed47779f695ee884a85873_Out_3_Float);
float _Property_5b830bd97ed34d2e88f77a80085ac278_Out_0_Float = _Falloff;
float _Add_482a802368b0454faa11641076ab77d1_Out_2_Float;
Unity_Add_float(_Remap_b80cca194eed47779f695ee884a85873_Out_3_Float, _Property_5b830bd97ed34d2e88f77a80085ac278_Out_0_Float, _Add_482a802368b0454faa11641076ab77d1_Out_2_Float);
float _Property_e26c36e394fc4b46b5ea2114eb5a6ec7_Out_0_Float = _In;
float _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float;
Unity_Smoothstep_float(_Remap_b80cca194eed47779f695ee884a85873_Out_3_Float, _Add_482a802368b0454faa11641076ab77d1_Out_2_Float, _Property_e26c36e394fc4b46b5ea2114eb5a6ec7_Out_0_Float, _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float);
Out_1 = _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float;
}

// Custom interpolators pre vertex
/* WARNING: $splice Could not find named fragment 'CustomInterpolatorPreVertex' */

// Graph Vertex
struct VertexDescription
{
float3 Position;
float3 Normal;
float3 Tangent;
};

VertexDescription VertexDescriptionFunction(VertexDescriptionInputs IN)
{
VertexDescription description = (VertexDescription)0;
description.Position = IN.ObjectSpacePosition;
description.Normal = IN.ObjectSpaceNormal;
description.Tangent = IN.ObjectSpaceTangent;
return description;
}

// Custom interpolators, pre surface
#ifdef FEATURES_GRAPH_VERTEX
Varyings CustomInterpolatorPassThroughFunc(inout Varyings output, VertexDescription input)
{
return output;
}
#define CUSTOMINTERPOLATOR_VARYPASSTHROUGH_FUNC
#endif

// Graph Pixel
struct SurfaceDescription
{
float Alpha;
float AlphaClipThreshold;
};

SurfaceDescription SurfaceDescriptionFunction(SurfaceDescriptionInputs IN)
{
SurfaceDescription surface = (SurfaceDescription)0;
float _Property_74bea09b6c0a4e5586f5e2d00e200623_Out_0_Boolean = _UseSoftParticle;
float _Property_61904ec801494966be93ba27127fce7e_Out_0_Float = _SoftParticlePow;
float _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float;
Unity_SceneDepth_Linear01_float(float4(IN.NDCPosition.xy, 0, 0), _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float);
float _Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float;
Unity_Multiply_float_float(_ProjectionParams.z, _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float, _Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float);
float4 _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4 = IN.ScreenPosition;
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_R_1_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[0];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_G_2_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[1];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_B_3_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[2];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_A_4_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[3];
float _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float;
Unity_Subtract_float(_Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float, _Split_f77cd0d2d4f64678b52b7adc02d420b0_A_4_Float, _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float);
float _Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float;
Unity_Multiply_float_float(_Property_61904ec801494966be93ba27127fce7e_Out_0_Float, _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float, _Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float);
float _Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float;
Unity_Saturate_float(_Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float, _Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float);
float _Property_98dc79c8e12a428eaf567711ed6f86f7_Out_0_Boolean = _Use_Gradient_Mask;
float _Property_21d826a222d74a1a955da1f10c9ee4dc_Out_0_Boolean = _UseCustomdata_Color;
float4 _UV_002ecb90ef904b5bb2b09e93640a43f0_Out_0_Vector4 = IN.uv1;
float4 _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4;
Unity_Branch_float4(_Property_21d826a222d74a1a955da1f10c9ee4dc_Out_0_Boolean, _UV_002ecb90ef904b5bb2b09e93640a43f0_Out_0_Vector4, IN.VertexColor, _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4);
float _Split_b3c01ec7b87b479899d21e41a78e7b89_R_1_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[0];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_G_2_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[1];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_B_3_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[2];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[3];
float _Property_a7554ab79dc8436ba68dfdd6f54cad7f_Out_0_Boolean = _UseAlphaChannel;
float _Property_c377ab22cf2f48c8abf31b2672a1acc4_Out_0_Boolean = _Toon;
UnityTexture2D _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_MaskTex, sampler_MaskTex, _MaskTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_d017a47dbf4e47e3aabb8221f86e5f24_Out_0_Float = _MaskTexRot;
float2 _Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_d017a47dbf4e47e3aabb8221f86e5f24_Out_0_Float, _Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2);
float2 _Property_2588eefa81294092a6174b97eda30aa0_Out_0_Vector2 = _MaskScroll;
float2 _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_2588eefa81294092a6174b97eda30aa0_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2);
float2 _TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2, float2 (1, 1), _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2, _TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2);
float _Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean = _UseCustomdataOffset;
float4 _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4 = IN.uv2;
float _Split_1b9ffeef96544725af034fe0699fffc5_R_1_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[0];
float _Split_1b9ffeef96544725af034fe0699fffc5_G_2_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[1];
float _Split_1b9ffeef96544725af034fe0699fffc5_B_3_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[2];
float _Split_1b9ffeef96544725af034fe0699fffc5_A_4_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[3];
float2 _Vector2_f4e0efdb2d6c4bd280661b52bf21530a_Out_0_Vector2 = float2(_Split_1b9ffeef96544725af034fe0699fffc5_R_1_Float, _Split_1b9ffeef96544725af034fe0699fffc5_G_2_Float);
float2 _Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2;
Unity_Branch_float2(_Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean, _Vector2_f4e0efdb2d6c4bd280661b52bf21530a_Out_0_Vector2, float2(0, 0), _Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2);
float2 _Property_02b1275544464aa081b810145f8d9590_Out_0_Vector2 = _Offset;
float2 _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2;
Unity_Add_float2(_Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2, _Property_02b1275544464aa081b810145f8d9590_Out_0_Vector2, _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2);
float2 _TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2;
Unity_TilingAndOffset_float(_TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2, float2 (1, 1), _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2, _TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2);
float4 _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.tex, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.samplerstate, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2) );
if (_Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_R_4_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.r;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_G_5_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.g;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_B_6_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.b;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_A_7_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.a;
UnityTexture2D _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_SubmaskTex, sampler_SubmaskTex, _SubmaskTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_378014711c614e6ba1a5b59df6bf6657_Out_0_Float = _SubmaskRot;
float2 _Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_378014711c614e6ba1a5b59df6bf6657_Out_0_Float, _Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2);
float2 _Property_836b556b993247a998702deac2e7c531_Out_0_Vector2 = _SubmaskScroll;
float2 _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_836b556b993247a998702deac2e7c531_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2);
float2 _TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2, float2 (1, 1), _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2, _TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2);
float2 _Property_1ea177c0f63942b88e51f81212bc5bb6_Out_0_Vector2 = _SubmaskOffset;
float2 _Vector2_cb72f534165e4b70b2b89d8954e2ec05_Out_0_Vector2 = float2(_Split_1b9ffeef96544725af034fe0699fffc5_B_3_Float, _Split_1b9ffeef96544725af034fe0699fffc5_A_4_Float);
float2 _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2;
Unity_Branch_float2(_Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean, _Vector2_cb72f534165e4b70b2b89d8954e2ec05_Out_0_Vector2, float2(0, 0), _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2);
float2 _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2;
Unity_Add_float2(_Property_1ea177c0f63942b88e51f81212bc5bb6_Out_0_Vector2, _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2, _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2);
float2 _TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2;
Unity_TilingAndOffset_float(_TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2, float2 (1, 1), _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2, _TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2);
float4 _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.tex, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.samplerstate, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2) );
if (_Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_R_4_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.r;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_G_5_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.g;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_B_6_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.b;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_A_7_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.a;
float4 _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4;
Unity_Multiply_float4_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4);
float4 _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4;
Unity_Add_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4);
float4 _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4;
Unity_Subtract_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4);
#if defined(_BLENDBETWEENMASK_MULTIPLY)
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4;
#elif defined(_BLENDBETWEENMASK_ADD)
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4;
#else
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4;
#endif
float4 _Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4;
Unity_Saturate_float4(_BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4, _Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4);
float _Property_7423ef7feb044b2687c32b7754590106_Out_0_Float = _MaskPower;
float _Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float;
Unity_Add_float(_Property_7423ef7feb044b2687c32b7754590106_Out_0_Float, float(1), _Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float);
float4 _Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4;
Unity_Power_float4(_Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4, (_Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float.xxxx), _Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4);
float4 _Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4;
Unity_Saturate_float4(_Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4, _Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4);
UnityTexture2D _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D = UnityBuildTexture2DStructInternal(Texture2D_3df04dddeab4420c8fa2aaeef72bcb87, samplerTexture2D_3df04dddeab4420c8fa2aaeef72bcb87, Texture2D_3df04dddeab4420c8fa2aaeef72bcb87_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float2 _Property_7f5e82079e1e49bea5f5356fdf062f04_Out_0_Vector2 = _Scroll;
float2 _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_7f5e82079e1e49bea5f5356fdf062f04_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2);
float2 _TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2;
Unity_TilingAndOffset_float(IN.uv0.xy, float2 (1, 1), _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2, _TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2);
float _Property_dd88f0652b1448bd8b052955022cc986_Out_0_Float = _MainTexRotation;
float2 _Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2;
Unity_Rotate_Degrees_float(_TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2, float2 (0.5, 0.5), _Property_dd88f0652b1448bd8b052955022cc986_Out_0_Float, _Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2);
float2 _Property_44f61f7ccb41402796dfc20f9c35e89e_Out_0_Vector2 = _MainTexTiling;
float2 _Property_ac4592a5cc424fb98f7b8da25a7b6f20_Out_0_Vector2 = _MainTexOffset;
float2 _TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2, _Property_44f61f7ccb41402796dfc20f9c35e89e_Out_0_Vector2, _Property_ac4592a5cc424fb98f7b8da25a7b6f20_Out_0_Vector2, _TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2);
float4 _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.tex, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.samplerstate, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2) );
if (_Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_R_4_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.r;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_G_5_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.g;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_B_6_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.b;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_A_7_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.a;
float4 _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4;
Unity_Multiply_float4_float4(_Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4, _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4, _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4);
float _Split_653e4b7cde284a78b94cf0079077ca09_R_1_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[0];
float _Split_653e4b7cde284a78b94cf0079077ca09_G_2_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[1];
float _Split_653e4b7cde284a78b94cf0079077ca09_B_3_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[2];
float _Split_653e4b7cde284a78b94cf0079077ca09_A_4_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[3];
float _Property_69f24095e2334d82986d6b05968d2ef7_Out_0_Float = _Toonstep;
float _Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float;
Unity_Posterize_float(_Split_653e4b7cde284a78b94cf0079077ca09_R_1_Float, _Property_69f24095e2334d82986d6b05968d2ef7_Out_0_Float, _Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float);
float4 _Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4;
Unity_Branch_float4(_Property_c377ab22cf2f48c8abf31b2672a1acc4_Out_0_Boolean, (_Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float.xxxx), _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4, _Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4);
float4 _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4;
Unity_Saturate_float4(_Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4, _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4);
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_R_1_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[0];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_G_2_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[1];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_B_3_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[2];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_A_4_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[3];
float4 _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4;
Unity_Branch_float4(_Property_a7554ab79dc8436ba68dfdd6f54cad7f_Out_0_Boolean, (_Split_e63cbbf3368745b49b3db5ebfefabbeb_A_4_Float.xxxx), _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4, _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4);
float _Property_ab2f79898b7e4d1c80725a69010751cd_Out_0_Boolean = _OneMinus;
UnityTexture2D _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_GradientTex, sampler_GradientTex, _GradientTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_f7fc5ac30ced494baa7f02e22d333281_Out_0_Float = _Rotation;
float2 _Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_f7fc5ac30ced494baa7f02e22d333281_Out_0_Float, _Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2);
float2 _Property_fb375985bd0c4fb7ba567320235aabd1_Out_0_Vector2 = _Gradient_tiling;
float2 _Property_52e37ebec4b749e8a130a3cf927fbe97_Out_0_Vector2 = _Gradient_Offset;
float2 _TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2, _Property_fb375985bd0c4fb7ba567320235aabd1_Out_0_Vector2, _Property_52e37ebec4b749e8a130a3cf927fbe97_Out_0_Vector2, _TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2);
float4 _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.tex, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.samplerstate, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2) );
if (_Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_R_4_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.r;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_G_5_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.g;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_B_6_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.b;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_A_7_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.a;
float4 _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4;
Unity_OneMinus_float4(_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4);
float4 _Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4;
Unity_Branch_float4(_Property_ab2f79898b7e4d1c80725a69010751cd_Out_0_Boolean, _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4, _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4);
float _Property_9fba70ce4dc9465a81f0e5d4ec154bd9_Out_0_Float = _GradientMaskPower;
float _Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float;
Unity_Add_float(_Property_9fba70ce4dc9465a81f0e5d4ec154bd9_Out_0_Float, float(1), _Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float);
float4 _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4;
Unity_Power_float4(_Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4, (_Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float.xxxx), _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4);
float4 _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4, _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4);
float4 _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4;
Unity_Multiply_float4_float4((_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float.xxxx), _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4, _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4);
float4 _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4;
Unity_Multiply_float4_float4((_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float.xxxx), _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4);
float4 _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4;
Unity_Branch_float4(_Property_98dc79c8e12a428eaf567711ed6f86f7_Out_0_Boolean, _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4, _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4, _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4);
float _Property_4b0c67c7105f4f0e83e12e082532a857_Out_0_Boolean = _Use_Gradient_Mask;
float _Property_5f65b13c50194581b82fcadceb6d56c1_Out_0_Float = _DissolveStr;
float _Property_8a8b8fa7eb644e639f11fcd4fb4ed084_Out_0_Boolean = _Use_Dissolve_Tex;
float _Property_30c9ef22356f487b846873e7de53ae2b_Out_0_Boolean = _Dissolve_Tex_Oneminus;
UnityTexture2D _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_DissolveTex, sampler_DissolveTex, _DissolveTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_19e97d6d8b6749a8a1b96eccfa2d0759_Out_0_Float = _DissovleTexRot;
float2 _Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_19e97d6d8b6749a8a1b96eccfa2d0759_Out_0_Float, _Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2);
float2 _Property_3a64af798e3b4e4ca408f03fc819cecd_Out_0_Vector2 = _Dissolve_Tiling;
float2 _Property_47120f0871f147faa98c3721be37e752_Out_0_Vector2 = _Dissolve_Scroll;
float2 _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2;
Unity_Multiply_float2_float2((IN.TimeParameters.x.xx), _Property_47120f0871f147faa98c3721be37e752_Out_0_Vector2, _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2);
float2 _TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2, _Property_3a64af798e3b4e4ca408f03fc819cecd_Out_0_Vector2, _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2, _TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2);
float4 _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.tex, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.samplerstate, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2) );
if (_Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_R_4_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.r;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_G_5_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.g;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_B_6_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.b;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_A_7_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.a;
float4 _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4;
Unity_OneMinus_float4(_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4);
float4 _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4;
Unity_Branch_float4(_Property_30c9ef22356f487b846873e7de53ae2b_Out_0_Boolean, _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4, _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4);
float _Property_f99515c608734f36846c4e926e9306af_Out_0_Float = _Simple_Noise_Scale;
float _SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float;
Unity_SimpleNoise_LegacySine_float(_TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2, _Property_f99515c608734f36846c4e926e9306af_Out_0_Float, _SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float);
float4 _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4;
Unity_Branch_float4(_Property_8a8b8fa7eb644e639f11fcd4fb4ed084_Out_0_Boolean, _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4, (_SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float.xxxx), _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4);
float4 _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4;
Unity_Multiply_float4_float4((_Property_5f65b13c50194581b82fcadceb6d56c1_Out_0_Float.xxxx), _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4, _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4);
float4 _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4;
Unity_Multiply_float4_float4(_Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4, _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4, _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4);
float4 _Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4;
Unity_Branch_float4(_Property_4b0c67c7105f4f0e83e12e082532a857_Out_0_Boolean, _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4, _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4, _Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4);
float4 _Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4;
Unity_Remap_float4(_Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4, float2 (0, 1), float2 (0.2, 0.9), _Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4);
float _Property_8c09dd5e25c243a2bb85094a1882ff8a_Out_0_Float = _Dissolve_Falloff;
float _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float;
Unity_OneMinus_float(_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float, _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float);
Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839;
float _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float;
SG_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float((_Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4).x, _Property_8c09dd5e25c243a2bb85094a1882ff8a_Out_0_Float, _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float, _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839, _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float);
float4 _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, (_DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float.xxxx), _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4);
float4 _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4, _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4, _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4);
#if defined(_ALPHA_USEALPHAFADE)
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4;
#elif defined(_ALPHA_USEDISSOLVE)
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4;
#else
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4;
#endif
float4 _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4;
Unity_Multiply_float4_float4((_Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float.xxxx), _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4, _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4);
float4 _Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4;
Unity_Branch_float4(_Property_74bea09b6c0a4e5586f5e2d00e200623_Out_0_Boolean, _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4, _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4, _Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4);
float _Property_0485d8daa98d40448b661182c4136d83_Out_0_Float = _Opacity;
float4 _Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4, (_Property_0485d8daa98d40448b661182c4136d83_Out_0_Float.xxxx), _Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4);
float4 _Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4;
Unity_Saturate_float4(_Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4, _Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4);
surface.Alpha = (_Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4).x;
surface.AlphaClipThreshold = float(0);
return surface;
}

// --------------------------------------------------
// Build Graph Inputs
#ifdef HAVE_VFX_MODIFICATION
#define VFX_SRP_ATTRIBUTES Attributes
#define VFX_SRP_VARYINGS Varyings
#define VFX_SRP_SURFACE_INPUTS SurfaceDescriptionInputs
#endif
VertexDescriptionInputs BuildVertexDescriptionInputs(Attributes input)
{
    VertexDescriptionInputs output;
    ZERO_INITIALIZE(VertexDescriptionInputs, output);

    output.ObjectSpaceNormal =                          input.normalOS;
    output.ObjectSpaceTangent =                         input.tangentOS.xyz;
    output.ObjectSpacePosition =                        input.positionOS;
#if UNITY_ANY_INSTANCING_ENABLED
#else // TODO: XR support for procedural instancing because in this case UNITY_ANY_INSTANCING_ENABLED is not defined and instanceID is incorrect.
#endif

    return output;
}
SurfaceDescriptionInputs BuildSurfaceDescriptionInputs(Varyings input)
{
    SurfaceDescriptionInputs output;
    ZERO_INITIALIZE(SurfaceDescriptionInputs, output);

#ifdef HAVE_VFX_MODIFICATION
#if VFX_USE_GRAPH_VALUES
    uint instanceActiveIndex = asuint(UNITY_ACCESS_INSTANCED_PROP(PerInstance, _InstanceActiveIndex));
    /* WARNING: $splice Could not find named fragment 'VFXLoadGraphValues' */
#endif
    /* WARNING: $splice Could not find named fragment 'VFXSetFragInputs' */

#endif

    





    output.WorldSpacePosition = input.positionWS;
    output.ScreenPosition = ComputeScreenPos(TransformWorldToHClip(input.positionWS), _ProjectionParams.x);

    #if UNITY_UV_STARTS_AT_TOP
    output.PixelPosition = float2(input.positionCS.x, (_ProjectionParams.x < 0) ? (_ScaledScreenParams.y - input.positionCS.y) : input.positionCS.y);
    #else
    output.PixelPosition = float2(input.positionCS.x, (_ProjectionParams.x > 0) ? (_ScaledScreenParams.y - input.positionCS.y) : input.positionCS.y);
    #endif

    output.NDCPosition = output.PixelPosition.xy / _ScaledScreenParams.xy;
    output.NDCPosition.y = 1.0f - output.NDCPosition.y;

    output.uv0 = input.texCoord0;
    output.uv1 = input.texCoord1;
    output.uv2 = input.texCoord2;
    output.VertexColor = input.color;
#if UNITY_ANY_INSTANCING_ENABLED
#else // TODO: XR support for procedural instancing because in this case UNITY_ANY_INSTANCING_ENABLED is not defined and instanceID is incorrect.
#endif
    output.TimeParameters = _TimeParameters.xyz; // This is mainly for LW as HD overwrite this value
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
#define BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN output.FaceSign =                    IS_FRONT_VFACE(input.cullFace, true, false);
#else
#define BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN
#endif
#undef BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN

        return output;
}

// --------------------------------------------------
// Main

#include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/Varyings.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/DepthNormalsOnlyPass.hlsl"

// --------------------------------------------------
// Visual Effect Vertex Invocations
#ifdef HAVE_VFX_MODIFICATION
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/VisualEffectVertex.hlsl"
#endif

ENDHLSL
}
Pass
{
    Name "GBuffer"
    Tags
    {
        "LightMode" = "UniversalGBuffer"
    }

// Render State
Cull Off
Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
ZTest LEqual
ZWrite Off

// Debug
// <None>

// --------------------------------------------------
// Pass

HLSLPROGRAM

// Pragmas
#pragma target 4.5
#pragma exclude_renderers gles3 glcore
#pragma multi_compile_instancing
#pragma instancing_options renderinglayer
#pragma vertex vert
#pragma fragment frag

// Keywords
#pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3
#pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
#pragma multi_compile_fragment _ _RENDER_PASS_ENABLED
#pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
#pragma multi_compile _ SHADOWS_SHADOWMASK
#pragma shader_feature_local _ALPHA_USEALPHAFADE _ALPHA_USEDISSOLVE _ALPHA_USEBOTH
#pragma shader_feature_local _BLENDBETWEENMASK_MULTIPLY _BLENDBETWEENMASK_ADD _BLENDBETWEENMASK_SUBTRACT

#if defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_0
#elif defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_1
#elif defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_SUBTRACT)
#define KEYWORD_PERMUTATION_2
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_3
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_4
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_SUBTRACT)
#define KEYWORD_PERMUTATION_5
#elif defined(_ALPHA_USEBOTH) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_6
#elif defined(_ALPHA_USEBOTH) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_7
#else
#define KEYWORD_PERMUTATION_8
#endif


// Defines

#define ATTRIBUTES_NEED_NORMAL
#define ATTRIBUTES_NEED_TANGENT
#define ATTRIBUTES_NEED_TEXCOORD0
#define ATTRIBUTES_NEED_TEXCOORD1
#define ATTRIBUTES_NEED_TEXCOORD2
#define ATTRIBUTES_NEED_COLOR
#define FEATURES_GRAPH_VERTEX_NORMAL_OUTPUT
#define FEATURES_GRAPH_VERTEX_TANGENT_OUTPUT
#define VARYINGS_NEED_POSITION_WS
#define VARYINGS_NEED_NORMAL_WS
#define VARYINGS_NEED_TEXCOORD0
#define VARYINGS_NEED_TEXCOORD1
#define VARYINGS_NEED_TEXCOORD2
#define VARYINGS_NEED_COLOR
#define FEATURES_GRAPH_VERTEX
/* WARNING: $splice Could not find named fragment 'PassInstancing' */
#define SHADERPASS SHADERPASS_GBUFFER
#define _SURFACE_TYPE_TRANSPARENT 1
#define _ALPHATEST_ON 1
#define REQUIRE_DEPTH_TEXTURE


// custom interpolator pre-include
/* WARNING: $splice Could not find named fragment 'sgci_CustomInterpolatorPreInclude' */

// Includes
#include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Texture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include_with_pragmas "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRenderingKeywords.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRendering.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Input.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/TextureStack.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/DebugMipmapStreamingMacros.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ShaderGraphFunctions.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DBuffer.hlsl"
#include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/ShaderPass.hlsl"

// --------------------------------------------------
// Structs and Packing

// custom interpolators pre packing
/* WARNING: $splice Could not find named fragment 'CustomInterpolatorPrePacking' */

struct Attributes
{
 float3 positionOS : POSITION;
 float3 normalOS : NORMAL;
 float4 tangentOS : TANGENT;
 float4 uv0 : TEXCOORD0;
 float4 uv1 : TEXCOORD1;
 float4 uv2 : TEXCOORD2;
 float4 color : COLOR;
#if UNITY_ANY_INSTANCING_ENABLED || defined(ATTRIBUTES_NEED_INSTANCEID)
 uint instanceID : INSTANCEID_SEMANTIC;
#endif
};
struct Varyings
{
 float4 positionCS : SV_POSITION;
 float3 positionWS;
 float3 normalWS;
 float4 texCoord0;
 float4 texCoord1;
 float4 texCoord2;
 float4 color;
#if !defined(LIGHTMAP_ON)
 float3 sh;
#endif
#if defined(USE_APV_PROBE_OCCLUSION)
 float4 probeOcclusion;
#endif
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
 uint instanceID : CUSTOM_INSTANCE_ID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
 uint stereoTargetEyeIndexAsBlendIdx0 : BLENDINDICES0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
 uint stereoTargetEyeIndexAsRTArrayIdx : SV_RenderTargetArrayIndex;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
 FRONT_FACE_TYPE cullFace : FRONT_FACE_SEMANTIC;
#endif
};
struct SurfaceDescriptionInputs
{
 float3 WorldSpacePosition;
 float4 ScreenPosition;
 float2 NDCPosition;
 float2 PixelPosition;
 float4 uv0;
 float4 uv1;
 float4 uv2;
 float4 VertexColor;
 float3 TimeParameters;
};
struct VertexDescriptionInputs
{
 float3 ObjectSpaceNormal;
 float3 ObjectSpaceTangent;
 float3 ObjectSpacePosition;
};
struct PackedVaryings
{
 float4 positionCS : SV_POSITION;
#if !defined(LIGHTMAP_ON)
 float3 sh : INTERP0;
#endif
#if defined(USE_APV_PROBE_OCCLUSION)
 float4 probeOcclusion : INTERP1;
#endif
 float4 texCoord0 : INTERP2;
 float4 texCoord1 : INTERP3;
 float4 texCoord2 : INTERP4;
 float4 color : INTERP5;
 float3 positionWS : INTERP6;
 float3 normalWS : INTERP7;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
 uint instanceID : CUSTOM_INSTANCE_ID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
 uint stereoTargetEyeIndexAsBlendIdx0 : BLENDINDICES0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
 uint stereoTargetEyeIndexAsRTArrayIdx : SV_RenderTargetArrayIndex;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
 FRONT_FACE_TYPE cullFace : FRONT_FACE_SEMANTIC;
#endif
};

PackedVaryings PackVaryings (Varyings input)
{
PackedVaryings output;
ZERO_INITIALIZE(PackedVaryings, output);
output.positionCS = input.positionCS;
#if !defined(LIGHTMAP_ON)
output.sh = input.sh;
#endif
#if defined(USE_APV_PROBE_OCCLUSION)
output.probeOcclusion = input.probeOcclusion;
#endif
output.texCoord0.xyzw = input.texCoord0;
output.texCoord1.xyzw = input.texCoord1;
output.texCoord2.xyzw = input.texCoord2;
output.color.xyzw = input.color;
output.positionWS.xyz = input.positionWS;
output.normalWS.xyz = input.normalWS;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
output.instanceID = input.instanceID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
output.stereoTargetEyeIndexAsBlendIdx0 = input.stereoTargetEyeIndexAsBlendIdx0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
output.stereoTargetEyeIndexAsRTArrayIdx = input.stereoTargetEyeIndexAsRTArrayIdx;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
output.cullFace = input.cullFace;
#endif
return output;
}

Varyings UnpackVaryings (PackedVaryings input)
{
Varyings output;
output.positionCS = input.positionCS;
#if !defined(LIGHTMAP_ON)
output.sh = input.sh;
#endif
#if defined(USE_APV_PROBE_OCCLUSION)
output.probeOcclusion = input.probeOcclusion;
#endif
output.texCoord0 = input.texCoord0.xyzw;
output.texCoord1 = input.texCoord1.xyzw;
output.texCoord2 = input.texCoord2.xyzw;
output.color = input.color.xyzw;
output.positionWS = input.positionWS.xyz;
output.normalWS = input.normalWS.xyz;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
output.instanceID = input.instanceID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
output.stereoTargetEyeIndexAsBlendIdx0 = input.stereoTargetEyeIndexAsBlendIdx0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
output.stereoTargetEyeIndexAsRTArrayIdx = input.stereoTargetEyeIndexAsRTArrayIdx;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
output.cullFace = input.cullFace;
#endif
return output;
}


// --------------------------------------------------
// Graph

// Graph Properties
CBUFFER_START(UnityPerMaterial)
float4 Texture2D_3df04dddeab4420c8fa2aaeef72bcb87_TexelSize;
float _Emission;
float2 _MainTexTiling;
float2 _SubmaskScroll;
float _Dissolve_Falloff;
float2 _SubmaskOffset;
float4 _DissolveTex_TexelSize;
float2 _Dissolve_Scroll;
float2 _Dissolve_Tiling;
float _Use_Gradient_Mask;
float4 _GradientTex_TexelSize;
float2 _Gradient_Offset;
float2 _Gradient_tiling;
float _Rotation;
float _Use_Dissolve_Tex;
float _Simple_Noise_Scale;
float2 _Scroll;
float4 _MaskTex_TexelSize;
float2 _Offset;
float _OneMinus;
float _MainTexRotation;
float _Dissolve_Tex_Oneminus;
float2 _MainTexOffset;
float _MaskTexRot;
float _UseCustomdata_Color;
float _GradientMaskPower;
float _MaskPower;
float _Opacity;
float _UseSoftParticle;
float _SoftParticlePow;
float _DissovleTexRot;
float _DissolveStr;
float _Toon;
float _Toonstep;
float2 _MaskScroll;
float4 _SubmaskTex_TexelSize;
float _SubmaskRot;
float _UseCustomdataOffset;
float _EdgeWidth;
float4 _EdgeCol;
float _UseAlphaChannel;
UNITY_TEXTURE_STREAMING_DEBUG_VARS;
       float4 _VfxStyleTint;
    float _VfxStyleBrightness, _VfxStyleSaturation, _VfxStyleStrength, _VfxBands;
    float _VfxEdgeThreshold, _VfxEdgeSoftness, _VfxGlow, _VfxRingWidth, _VfxPulse;
CBUFFER_END
#include "Assets/09.VisualEffects/Styling/Shaders/VfxGraphic.hlsl"


// Object and Global properties
SAMPLER(SamplerState_Linear_Repeat);
TEXTURE2D(Texture2D_3df04dddeab4420c8fa2aaeef72bcb87);
SAMPLER(samplerTexture2D_3df04dddeab4420c8fa2aaeef72bcb87);
TEXTURE2D(_DissolveTex);
SAMPLER(sampler_DissolveTex);
TEXTURE2D(_GradientTex);
SAMPLER(sampler_GradientTex);
TEXTURE2D(_MaskTex);
SAMPLER(sampler_MaskTex);
TEXTURE2D(_SubmaskTex);
SAMPLER(sampler_SubmaskTex);

// Graph Includes
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Hashes.hlsl"

// -- Property used by ScenePickingPass
#ifdef SCENEPICKINGPASS
float4 _SelectionID;
#endif

// -- Properties used by SceneSelectionPass
#ifdef SCENESELECTIONPASS
int _ObjectId;
int _PassValue;
#endif

// Graph Functions

void Unity_Branch_float4(float Predicate, float4 True, float4 False, out float4 Out)
{
    Out = Predicate ? True : False;
}

void Unity_Rotate_Degrees_float(float2 UV, float2 Center, float Rotation, out float2 Out)
{
    Rotation = Rotation * (3.1415926f/180.0f);
    UV -= Center;
    float s, c;
    sincos(Rotation, s, c);
    float3 r3 = float3(-s, c, s);
    float2 r1;
    r1.y = dot(UV, r3.xy);
    r1.x = dot(UV, r3.yz);
    Out = r1 + Center;
}

void Unity_Multiply_float2_float2(float2 A, float2 B, out float2 Out)
{
Out = A * B;
}

void Unity_TilingAndOffset_float(float2 UV, float2 Tiling, float2 Offset, out float2 Out)
{
    Out = UV * Tiling + Offset;
}

void Unity_Branch_float2(float Predicate, float2 True, float2 False, out float2 Out)
{
    Out = Predicate ? True : False;
}

void Unity_Add_float2(float2 A, float2 B, out float2 Out)
{
    Out = A + B;
}

void Unity_Multiply_float4_float4(float4 A, float4 B, out float4 Out)
{
Out = A * B;
}

void Unity_Add_float4(float4 A, float4 B, out float4 Out)
{
    Out = A + B;
}

void Unity_Subtract_float4(float4 A, float4 B, out float4 Out)
{
    Out = A - B;
}

void Unity_Saturate_float4(float4 In, out float4 Out)
{
    Out = saturate(In);
}

void Unity_Add_float(float A, float B, out float Out)
{
    Out = A + B;
}

void Unity_Power_float4(float4 A, float4 B, out float4 Out)
{
    Out = pow(A, B);
}

void Unity_Posterize_float(float In, float Steps, out float Out)
{
    Out = floor(In * Steps) / Steps;
}

void Unity_ColorspaceConversion_Linear_RGB_float(float3 In, out float3 Out)
{
    float3 sRGBLo = In * 12.92;
    float3 sRGBHi = (pow(max(abs(In), 1.192092896e-07), float3(1.0 / 2.4, 1.0 / 2.4, 1.0 / 2.4)) * 1.055) - 0.055;
    Out = float3(In <= 0.0031308) ? sRGBLo : sRGBHi;
}

void Unity_Branch_float3(float Predicate, float3 True, float3 False, out float3 Out)
{
    Out = Predicate ? True : False;
}

void Unity_Multiply_float3_float3(float3 A, float3 B, out float3 Out)
{
Out = A * B;
}

void Unity_OneMinus_float4(float4 In, out float4 Out)
{
    Out = 1 - In;
}

float Unity_SimpleNoise_ValueNoise_LegacySine_float (float2 uv)
{
float2 i = floor(uv);
float2 f = frac(uv);
f = f * f * (3.0 - 2.0 * f);
uv = abs(frac(uv) - 0.5);
float2 c0 = i + float2(0.0, 0.0);
float2 c1 = i + float2(1.0, 0.0);
float2 c2 = i + float2(0.0, 1.0);
float2 c3 = i + float2(1.0, 1.0);
float r0; Hash_LegacySine_2_1_float(c0, r0);
float r1; Hash_LegacySine_2_1_float(c1, r1);
float r2; Hash_LegacySine_2_1_float(c2, r2);
float r3; Hash_LegacySine_2_1_float(c3, r3);
float bottomOfGrid = lerp(r0, r1, f.x);
float topOfGrid = lerp(r2, r3, f.x);
float t = lerp(bottomOfGrid, topOfGrid, f.y);
return t;
}

void Unity_SimpleNoise_LegacySine_float(float2 UV, float Scale, out float Out)
{
float freq, amp;
Out = 0.0f;
freq = pow(2.0, float(0));
amp = pow(0.5, float(3-0));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
freq = pow(2.0, float(1));
amp = pow(0.5, float(3-1));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
freq = pow(2.0, float(2));
amp = pow(0.5, float(3-2));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
}

void Unity_Remap_float4(float4 In, float2 InMinMax, float2 OutMinMax, out float4 Out)
{
    Out = OutMinMax.x + (In - InMinMax.x) * (OutMinMax.y - OutMinMax.x) / (InMinMax.y - InMinMax.x);
}

void Unity_OneMinus_float(float In, out float Out)
{
    Out = 1 - In;
}

void Unity_Subtract_float(float A, float B, out float Out)
{
    Out = A - B;
}

void Unity_Remap_float(float In, float2 InMinMax, float2 OutMinMax, out float Out)
{
    Out = OutMinMax.x + (In - InMinMax.x) * (OutMinMax.y - OutMinMax.x) / (InMinMax.y - InMinMax.x);
}

void Unity_Smoothstep_float(float Edge1, float Edge2, float In, out float Out)
{
    Out = smoothstep(Edge1, Edge2, In);
}

struct Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float
{
};

void SG_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float(float _In, float _Falloff, float _Dissolve_Amount, Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float IN, out float Out_1)
{
float _Property_eeee8a2874344100a20b0b4ea6f4baf7_Out_0_Float = _Dissolve_Amount;
float _Property_717f2d0a8b7548eba2a5c2d0682014a1_Out_0_Float = _Falloff;
float _Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float;
Unity_Subtract_float(float(0), _Property_717f2d0a8b7548eba2a5c2d0682014a1_Out_0_Float, _Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float);
float2 _Vector2_c594585d26104f1ebe2f74b30c3ddb15_Out_0_Vector2 = float2(_Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float, float(1));
float _Remap_b80cca194eed47779f695ee884a85873_Out_3_Float;
Unity_Remap_float(_Property_eeee8a2874344100a20b0b4ea6f4baf7_Out_0_Float, float2 (0, 1), _Vector2_c594585d26104f1ebe2f74b30c3ddb15_Out_0_Vector2, _Remap_b80cca194eed47779f695ee884a85873_Out_3_Float);
float _Property_5b830bd97ed34d2e88f77a80085ac278_Out_0_Float = _Falloff;
float _Add_482a802368b0454faa11641076ab77d1_Out_2_Float;
Unity_Add_float(_Remap_b80cca194eed47779f695ee884a85873_Out_3_Float, _Property_5b830bd97ed34d2e88f77a80085ac278_Out_0_Float, _Add_482a802368b0454faa11641076ab77d1_Out_2_Float);
float _Property_e26c36e394fc4b46b5ea2114eb5a6ec7_Out_0_Float = _In;
float _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float;
Unity_Smoothstep_float(_Remap_b80cca194eed47779f695ee884a85873_Out_3_Float, _Add_482a802368b0454faa11641076ab77d1_Out_2_Float, _Property_e26c36e394fc4b46b5ea2114eb5a6ec7_Out_0_Float, _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float);
Out_1 = _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float;
}

void Unity_Add_float3(float3 A, float3 B, out float3 Out)
{
    Out = A + B;
}

void Unity_SceneDepth_Linear01_float(float4 UV, out float Out)
{
    Out = Linear01Depth(SHADERGRAPH_SAMPLE_SCENE_DEPTH(UV.xy), _ZBufferParams);
}

void Unity_Multiply_float_float(float A, float B, out float Out)
{
Out = A * B;
}

void Unity_Saturate_float(float In, out float Out)
{
    Out = saturate(In);
}

// Custom interpolators pre vertex
/* WARNING: $splice Could not find named fragment 'CustomInterpolatorPreVertex' */

// Graph Vertex
struct VertexDescription
{
float3 Position;
float3 Normal;
float3 Tangent;
};

VertexDescription VertexDescriptionFunction(VertexDescriptionInputs IN)
{
VertexDescription description = (VertexDescription)0;
description.Position = IN.ObjectSpacePosition;
description.Normal = IN.ObjectSpaceNormal;
description.Tangent = IN.ObjectSpaceTangent;
return description;
}

// Custom interpolators, pre surface
#ifdef FEATURES_GRAPH_VERTEX
Varyings CustomInterpolatorPassThroughFunc(inout Varyings output, VertexDescription input)
{
return output;
}
#define CUSTOMINTERPOLATOR_VARYPASSTHROUGH_FUNC
#endif

// Graph Pixel
struct SurfaceDescription
{
float3 BaseColor;
float Alpha;
float AlphaClipThreshold;
};

SurfaceDescription SurfaceDescriptionFunction(SurfaceDescriptionInputs IN)
{
SurfaceDescription surface = (SurfaceDescription)0;
float Boolean_675cbb4c03e34d9995b41ee5774a70cf = 0;
float _Property_21d826a222d74a1a955da1f10c9ee4dc_Out_0_Boolean = _UseCustomdata_Color;
float4 _UV_002ecb90ef904b5bb2b09e93640a43f0_Out_0_Vector4 = IN.uv1;
float4 _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4;
Unity_Branch_float4(_Property_21d826a222d74a1a955da1f10c9ee4dc_Out_0_Boolean, _UV_002ecb90ef904b5bb2b09e93640a43f0_Out_0_Vector4, IN.VertexColor, _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4);
float _Property_c377ab22cf2f48c8abf31b2672a1acc4_Out_0_Boolean = _Toon;
UnityTexture2D _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_MaskTex, sampler_MaskTex, _MaskTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_d017a47dbf4e47e3aabb8221f86e5f24_Out_0_Float = _MaskTexRot;
float2 _Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_d017a47dbf4e47e3aabb8221f86e5f24_Out_0_Float, _Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2);
float2 _Property_2588eefa81294092a6174b97eda30aa0_Out_0_Vector2 = _MaskScroll;
float2 _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_2588eefa81294092a6174b97eda30aa0_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2);
float2 _TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2, float2 (1, 1), _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2, _TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2);
float _Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean = _UseCustomdataOffset;
float4 _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4 = IN.uv2;
float _Split_1b9ffeef96544725af034fe0699fffc5_R_1_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[0];
float _Split_1b9ffeef96544725af034fe0699fffc5_G_2_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[1];
float _Split_1b9ffeef96544725af034fe0699fffc5_B_3_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[2];
float _Split_1b9ffeef96544725af034fe0699fffc5_A_4_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[3];
float2 _Vector2_f4e0efdb2d6c4bd280661b52bf21530a_Out_0_Vector2 = float2(_Split_1b9ffeef96544725af034fe0699fffc5_R_1_Float, _Split_1b9ffeef96544725af034fe0699fffc5_G_2_Float);
float2 _Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2;
Unity_Branch_float2(_Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean, _Vector2_f4e0efdb2d6c4bd280661b52bf21530a_Out_0_Vector2, float2(0, 0), _Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2);
float2 _Property_02b1275544464aa081b810145f8d9590_Out_0_Vector2 = _Offset;
float2 _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2;
Unity_Add_float2(_Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2, _Property_02b1275544464aa081b810145f8d9590_Out_0_Vector2, _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2);
float2 _TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2;
Unity_TilingAndOffset_float(_TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2, float2 (1, 1), _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2, _TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2);
float4 _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.tex, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.samplerstate, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2) );
if (_Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_R_4_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.r;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_G_5_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.g;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_B_6_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.b;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_A_7_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.a;
UnityTexture2D _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_SubmaskTex, sampler_SubmaskTex, _SubmaskTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_378014711c614e6ba1a5b59df6bf6657_Out_0_Float = _SubmaskRot;
float2 _Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_378014711c614e6ba1a5b59df6bf6657_Out_0_Float, _Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2);
float2 _Property_836b556b993247a998702deac2e7c531_Out_0_Vector2 = _SubmaskScroll;
float2 _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_836b556b993247a998702deac2e7c531_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2);
float2 _TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2, float2 (1, 1), _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2, _TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2);
float2 _Property_1ea177c0f63942b88e51f81212bc5bb6_Out_0_Vector2 = _SubmaskOffset;
float2 _Vector2_cb72f534165e4b70b2b89d8954e2ec05_Out_0_Vector2 = float2(_Split_1b9ffeef96544725af034fe0699fffc5_B_3_Float, _Split_1b9ffeef96544725af034fe0699fffc5_A_4_Float);
float2 _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2;
Unity_Branch_float2(_Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean, _Vector2_cb72f534165e4b70b2b89d8954e2ec05_Out_0_Vector2, float2(0, 0), _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2);
float2 _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2;
Unity_Add_float2(_Property_1ea177c0f63942b88e51f81212bc5bb6_Out_0_Vector2, _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2, _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2);
float2 _TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2;
Unity_TilingAndOffset_float(_TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2, float2 (1, 1), _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2, _TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2);
float4 _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.tex, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.samplerstate, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2) );
if (_Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_R_4_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.r;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_G_5_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.g;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_B_6_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.b;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_A_7_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.a;
float4 _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4;
Unity_Multiply_float4_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4);
float4 _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4;
Unity_Add_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4);
float4 _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4;
Unity_Subtract_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4);
#if defined(_BLENDBETWEENMASK_MULTIPLY)
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4;
#elif defined(_BLENDBETWEENMASK_ADD)
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4;
#else
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4;
#endif
float4 _Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4;
Unity_Saturate_float4(_BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4, _Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4);
float _Property_7423ef7feb044b2687c32b7754590106_Out_0_Float = _MaskPower;
float _Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float;
Unity_Add_float(_Property_7423ef7feb044b2687c32b7754590106_Out_0_Float, float(1), _Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float);
float4 _Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4;
Unity_Power_float4(_Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4, (_Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float.xxxx), _Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4);
float4 _Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4;
Unity_Saturate_float4(_Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4, _Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4);
UnityTexture2D _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D = UnityBuildTexture2DStructInternal(Texture2D_3df04dddeab4420c8fa2aaeef72bcb87, samplerTexture2D_3df04dddeab4420c8fa2aaeef72bcb87, Texture2D_3df04dddeab4420c8fa2aaeef72bcb87_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float2 _Property_7f5e82079e1e49bea5f5356fdf062f04_Out_0_Vector2 = _Scroll;
float2 _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_7f5e82079e1e49bea5f5356fdf062f04_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2);
float2 _TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2;
Unity_TilingAndOffset_float(IN.uv0.xy, float2 (1, 1), _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2, _TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2);
float _Property_dd88f0652b1448bd8b052955022cc986_Out_0_Float = _MainTexRotation;
float2 _Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2;
Unity_Rotate_Degrees_float(_TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2, float2 (0.5, 0.5), _Property_dd88f0652b1448bd8b052955022cc986_Out_0_Float, _Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2);
float2 _Property_44f61f7ccb41402796dfc20f9c35e89e_Out_0_Vector2 = _MainTexTiling;
float2 _Property_ac4592a5cc424fb98f7b8da25a7b6f20_Out_0_Vector2 = _MainTexOffset;
float2 _TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2, _Property_44f61f7ccb41402796dfc20f9c35e89e_Out_0_Vector2, _Property_ac4592a5cc424fb98f7b8da25a7b6f20_Out_0_Vector2, _TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2);
float4 _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.tex, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.samplerstate, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2) );
if (_Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_R_4_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.r;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_G_5_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.g;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_B_6_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.b;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_A_7_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.a;
float4 _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4;
Unity_Multiply_float4_float4(_Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4, _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4, _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4);
float _Split_653e4b7cde284a78b94cf0079077ca09_R_1_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[0];
float _Split_653e4b7cde284a78b94cf0079077ca09_G_2_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[1];
float _Split_653e4b7cde284a78b94cf0079077ca09_B_3_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[2];
float _Split_653e4b7cde284a78b94cf0079077ca09_A_4_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[3];
float _Property_69f24095e2334d82986d6b05968d2ef7_Out_0_Float = _Toonstep;
float _Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float;
Unity_Posterize_float(_Split_653e4b7cde284a78b94cf0079077ca09_R_1_Float, _Property_69f24095e2334d82986d6b05968d2ef7_Out_0_Float, _Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float);
float4 _Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4;
Unity_Branch_float4(_Property_c377ab22cf2f48c8abf31b2672a1acc4_Out_0_Boolean, (_Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float.xxxx), _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4, _Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4);
float4 _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4;
Unity_Saturate_float4(_Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4, _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4);
float4 _Multiply_11ba66f672494745b5820645df80ab37_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4, _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4, _Multiply_11ba66f672494745b5820645df80ab37_Out_2_Vector4);
float3 _ColorspaceConversion_3e1efa90572a477a8a1db74ace41d826_Out_1_Vector3;
Unity_ColorspaceConversion_Linear_RGB_float((_Multiply_11ba66f672494745b5820645df80ab37_Out_2_Vector4.xyz), _ColorspaceConversion_3e1efa90572a477a8a1db74ace41d826_Out_1_Vector3);
float3 _Branch_7612f020176344949b3b18d30aa1e7aa_Out_3_Vector3;
Unity_Branch_float3(Boolean_675cbb4c03e34d9995b41ee5774a70cf, _ColorspaceConversion_3e1efa90572a477a8a1db74ace41d826_Out_1_Vector3, (_Multiply_11ba66f672494745b5820645df80ab37_Out_2_Vector4.xyz), _Branch_7612f020176344949b3b18d30aa1e7aa_Out_3_Vector3);
float _Property_735ccd0803a746a6bb004c6843003754_Out_0_Float = _Emission;
float _Add_657009aa91984cb5a67f7a3cd3e3d3be_Out_2_Float;
Unity_Add_float(_Property_735ccd0803a746a6bb004c6843003754_Out_0_Float, float(1), _Add_657009aa91984cb5a67f7a3cd3e3d3be_Out_2_Float);
float3 _Multiply_f315a0d4a350460cac800d610e97f940_Out_2_Vector3;
Unity_Multiply_float3_float3(_Branch_7612f020176344949b3b18d30aa1e7aa_Out_3_Vector3, (_Add_657009aa91984cb5a67f7a3cd3e3d3be_Out_2_Float.xxx), _Multiply_f315a0d4a350460cac800d610e97f940_Out_2_Vector3);
float _Property_4b0c67c7105f4f0e83e12e082532a857_Out_0_Boolean = _Use_Gradient_Mask;
float _Property_5f65b13c50194581b82fcadceb6d56c1_Out_0_Float = _DissolveStr;
float _Property_8a8b8fa7eb644e639f11fcd4fb4ed084_Out_0_Boolean = _Use_Dissolve_Tex;
float _Property_30c9ef22356f487b846873e7de53ae2b_Out_0_Boolean = _Dissolve_Tex_Oneminus;
UnityTexture2D _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_DissolveTex, sampler_DissolveTex, _DissolveTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_19e97d6d8b6749a8a1b96eccfa2d0759_Out_0_Float = _DissovleTexRot;
float2 _Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_19e97d6d8b6749a8a1b96eccfa2d0759_Out_0_Float, _Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2);
float2 _Property_3a64af798e3b4e4ca408f03fc819cecd_Out_0_Vector2 = _Dissolve_Tiling;
float2 _Property_47120f0871f147faa98c3721be37e752_Out_0_Vector2 = _Dissolve_Scroll;
float2 _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2;
Unity_Multiply_float2_float2((IN.TimeParameters.x.xx), _Property_47120f0871f147faa98c3721be37e752_Out_0_Vector2, _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2);
float2 _TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2, _Property_3a64af798e3b4e4ca408f03fc819cecd_Out_0_Vector2, _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2, _TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2);
float4 _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.tex, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.samplerstate, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2) );
if (_Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_R_4_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.r;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_G_5_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.g;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_B_6_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.b;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_A_7_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.a;
float4 _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4;
Unity_OneMinus_float4(_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4);
float4 _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4;
Unity_Branch_float4(_Property_30c9ef22356f487b846873e7de53ae2b_Out_0_Boolean, _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4, _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4);
float _Property_f99515c608734f36846c4e926e9306af_Out_0_Float = _Simple_Noise_Scale;
float _SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float;
Unity_SimpleNoise_LegacySine_float(_TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2, _Property_f99515c608734f36846c4e926e9306af_Out_0_Float, _SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float);
float4 _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4;
Unity_Branch_float4(_Property_8a8b8fa7eb644e639f11fcd4fb4ed084_Out_0_Boolean, _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4, (_SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float.xxxx), _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4);
float4 _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4;
Unity_Multiply_float4_float4((_Property_5f65b13c50194581b82fcadceb6d56c1_Out_0_Float.xxxx), _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4, _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4);
float _Property_ab2f79898b7e4d1c80725a69010751cd_Out_0_Boolean = _OneMinus;
UnityTexture2D _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_GradientTex, sampler_GradientTex, _GradientTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_f7fc5ac30ced494baa7f02e22d333281_Out_0_Float = _Rotation;
float2 _Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_f7fc5ac30ced494baa7f02e22d333281_Out_0_Float, _Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2);
float2 _Property_fb375985bd0c4fb7ba567320235aabd1_Out_0_Vector2 = _Gradient_tiling;
float2 _Property_52e37ebec4b749e8a130a3cf927fbe97_Out_0_Vector2 = _Gradient_Offset;
float2 _TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2, _Property_fb375985bd0c4fb7ba567320235aabd1_Out_0_Vector2, _Property_52e37ebec4b749e8a130a3cf927fbe97_Out_0_Vector2, _TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2);
float4 _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.tex, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.samplerstate, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2) );
if (_Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_R_4_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.r;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_G_5_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.g;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_B_6_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.b;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_A_7_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.a;
float4 _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4;
Unity_OneMinus_float4(_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4);
float4 _Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4;
Unity_Branch_float4(_Property_ab2f79898b7e4d1c80725a69010751cd_Out_0_Boolean, _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4, _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4);
float _Property_9fba70ce4dc9465a81f0e5d4ec154bd9_Out_0_Float = _GradientMaskPower;
float _Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float;
Unity_Add_float(_Property_9fba70ce4dc9465a81f0e5d4ec154bd9_Out_0_Float, float(1), _Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float);
float4 _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4;
Unity_Power_float4(_Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4, (_Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float.xxxx), _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4);
float4 _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4;
Unity_Multiply_float4_float4(_Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4, _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4, _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4);
float4 _Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4;
Unity_Branch_float4(_Property_4b0c67c7105f4f0e83e12e082532a857_Out_0_Boolean, _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4, _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4, _Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4);
float4 _Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4;
Unity_Remap_float4(_Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4, float2 (0, 1), float2 (0.2, 0.9), _Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4);
float _Property_bea78371b0af460686de3fef26bf3909_Out_0_Float = _EdgeWidth;
float4 _Subtract_f03cad6d9be04fbe886454e776e358f3_Out_2_Vector4;
Unity_Subtract_float4(_Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4, (_Property_bea78371b0af460686de3fef26bf3909_Out_0_Float.xxxx), _Subtract_f03cad6d9be04fbe886454e776e358f3_Out_2_Vector4);
float4 _Saturate_730a8651455c49f1a2ffef43527f3166_Out_1_Vector4;
Unity_Saturate_float4(_Subtract_f03cad6d9be04fbe886454e776e358f3_Out_2_Vector4, _Saturate_730a8651455c49f1a2ffef43527f3166_Out_1_Vector4);
float _Property_8c09dd5e25c243a2bb85094a1882ff8a_Out_0_Float = _Dissolve_Falloff;
float _Split_b3c01ec7b87b479899d21e41a78e7b89_R_1_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[0];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_G_2_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[1];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_B_3_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[2];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[3];
float _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float;
Unity_OneMinus_float(_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float, _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float);
Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float _DissolveFunction_f2e25459dd4b4191a2560d4dec69ea4d;
float _DissolveFunction_f2e25459dd4b4191a2560d4dec69ea4d_Out_1_Float;
SG_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float((_Saturate_730a8651455c49f1a2ffef43527f3166_Out_1_Vector4).x, _Property_8c09dd5e25c243a2bb85094a1882ff8a_Out_0_Float, _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float, _DissolveFunction_f2e25459dd4b4191a2560d4dec69ea4d, _DissolveFunction_f2e25459dd4b4191a2560d4dec69ea4d_Out_1_Float);
#if defined(_ALPHA_USEALPHAFADE)
float _Alpha_44b99eb84dd14e90b29479735ce12a2f_Out_0_Float = float(1);
#elif defined(_ALPHA_USEDISSOLVE)
float _Alpha_44b99eb84dd14e90b29479735ce12a2f_Out_0_Float = _DissolveFunction_f2e25459dd4b4191a2560d4dec69ea4d_Out_1_Float;
#else
float _Alpha_44b99eb84dd14e90b29479735ce12a2f_Out_0_Float = _DissolveFunction_f2e25459dd4b4191a2560d4dec69ea4d_Out_1_Float;
#endif
float3 _Multiply_b81e78107c1348568e2ca460ecfa1bf5_Out_2_Vector3;
Unity_Multiply_float3_float3(_Multiply_f315a0d4a350460cac800d610e97f940_Out_2_Vector3, (_Alpha_44b99eb84dd14e90b29479735ce12a2f_Out_0_Float.xxx), _Multiply_b81e78107c1348568e2ca460ecfa1bf5_Out_2_Vector3);
Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839;
float _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float;
SG_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float((_Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4).x, _Property_8c09dd5e25c243a2bb85094a1882ff8a_Out_0_Float, _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float, _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839, _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float);
float _Subtract_cde39acec3bd42bd9fd515093f563668_Out_2_Float;
Unity_Subtract_float(_DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float, _DissolveFunction_f2e25459dd4b4191a2560d4dec69ea4d_Out_1_Float, _Subtract_cde39acec3bd42bd9fd515093f563668_Out_2_Float);
float4 _Property_9e95c279011f4df8936fd5af6c6fbabd_Out_0_Vector4 = IsGammaSpace() ? LinearToSRGB(_EdgeCol) : _EdgeCol;
float4 _Multiply_c9fb8d409f774482a7fa55430ceeb0b3_Out_2_Vector4;
Unity_Multiply_float4_float4((_Subtract_cde39acec3bd42bd9fd515093f563668_Out_2_Float.xxxx), _Property_9e95c279011f4df8936fd5af6c6fbabd_Out_0_Vector4, _Multiply_c9fb8d409f774482a7fa55430ceeb0b3_Out_2_Vector4);
#if defined(_ALPHA_USEALPHAFADE)
float4 _Alpha_0750097e4b8d4a74b3cf79f11fd5e4c9_Out_0_Vector4 = float4(0, 0, 0, 0);
#elif defined(_ALPHA_USEDISSOLVE)
float4 _Alpha_0750097e4b8d4a74b3cf79f11fd5e4c9_Out_0_Vector4 = _Multiply_c9fb8d409f774482a7fa55430ceeb0b3_Out_2_Vector4;
#else
float4 _Alpha_0750097e4b8d4a74b3cf79f11fd5e4c9_Out_0_Vector4 = _Multiply_c9fb8d409f774482a7fa55430ceeb0b3_Out_2_Vector4;
#endif
float3 _Add_d1a4a928fa4c41cab002baeea611cd11_Out_2_Vector3;
Unity_Add_float3(_Multiply_b81e78107c1348568e2ca460ecfa1bf5_Out_2_Vector3, (_Alpha_0750097e4b8d4a74b3cf79f11fd5e4c9_Out_0_Vector4.xyz), _Add_d1a4a928fa4c41cab002baeea611cd11_Out_2_Vector3);
float _Property_74bea09b6c0a4e5586f5e2d00e200623_Out_0_Boolean = _UseSoftParticle;
float _Property_61904ec801494966be93ba27127fce7e_Out_0_Float = _SoftParticlePow;
float _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float;
Unity_SceneDepth_Linear01_float(float4(IN.NDCPosition.xy, 0, 0), _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float);
float _Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float;
Unity_Multiply_float_float(_ProjectionParams.z, _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float, _Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float);
float4 _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4 = IN.ScreenPosition;
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_R_1_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[0];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_G_2_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[1];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_B_3_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[2];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_A_4_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[3];
float _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float;
Unity_Subtract_float(_Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float, _Split_f77cd0d2d4f64678b52b7adc02d420b0_A_4_Float, _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float);
float _Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float;
Unity_Multiply_float_float(_Property_61904ec801494966be93ba27127fce7e_Out_0_Float, _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float, _Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float);
float _Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float;
Unity_Saturate_float(_Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float, _Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float);
float _Property_98dc79c8e12a428eaf567711ed6f86f7_Out_0_Boolean = _Use_Gradient_Mask;
float _Property_a7554ab79dc8436ba68dfdd6f54cad7f_Out_0_Boolean = _UseAlphaChannel;
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_R_1_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[0];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_G_2_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[1];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_B_3_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[2];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_A_4_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[3];
float4 _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4;
Unity_Branch_float4(_Property_a7554ab79dc8436ba68dfdd6f54cad7f_Out_0_Boolean, (_Split_e63cbbf3368745b49b3db5ebfefabbeb_A_4_Float.xxxx), _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4, _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4);
float4 _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4, _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4);
float4 _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4;
Unity_Multiply_float4_float4((_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float.xxxx), _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4, _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4);
float4 _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4;
Unity_Multiply_float4_float4((_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float.xxxx), _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4);
float4 _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4;
Unity_Branch_float4(_Property_98dc79c8e12a428eaf567711ed6f86f7_Out_0_Boolean, _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4, _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4, _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4);
float4 _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, (_DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float.xxxx), _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4);
float4 _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4, _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4, _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4);
#if defined(_ALPHA_USEALPHAFADE)
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4;
#elif defined(_ALPHA_USEDISSOLVE)
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4;
#else
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4;
#endif
float4 _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4;
Unity_Multiply_float4_float4((_Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float.xxxx), _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4, _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4);
float4 _Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4;
Unity_Branch_float4(_Property_74bea09b6c0a4e5586f5e2d00e200623_Out_0_Boolean, _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4, _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4, _Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4);
float _Property_0485d8daa98d40448b661182c4136d83_Out_0_Float = _Opacity;
float4 _Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4, (_Property_0485d8daa98d40448b661182c4136d83_Out_0_Float.xxxx), _Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4);
float4 _Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4;
Unity_Saturate_float4(_Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4, _Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4);
surface.BaseColor = _Add_d1a4a928fa4c41cab002baeea611cd11_Out_2_Vector3;
surface.Alpha = (_Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4).x;
surface.AlphaClipThreshold = float(0);
surface.BaseColor = VfxGraphicRGB(surface.BaseColor);
return surface;
}

// --------------------------------------------------
// Build Graph Inputs
#ifdef HAVE_VFX_MODIFICATION
#define VFX_SRP_ATTRIBUTES Attributes
#define VFX_SRP_VARYINGS Varyings
#define VFX_SRP_SURFACE_INPUTS SurfaceDescriptionInputs
#endif
VertexDescriptionInputs BuildVertexDescriptionInputs(Attributes input)
{
    VertexDescriptionInputs output;
    ZERO_INITIALIZE(VertexDescriptionInputs, output);

    output.ObjectSpaceNormal =                          input.normalOS;
    output.ObjectSpaceTangent =                         input.tangentOS.xyz;
    output.ObjectSpacePosition =                        input.positionOS;
#if UNITY_ANY_INSTANCING_ENABLED
#else // TODO: XR support for procedural instancing because in this case UNITY_ANY_INSTANCING_ENABLED is not defined and instanceID is incorrect.
#endif

    return output;
}
SurfaceDescriptionInputs BuildSurfaceDescriptionInputs(Varyings input)
{
    SurfaceDescriptionInputs output;
    ZERO_INITIALIZE(SurfaceDescriptionInputs, output);

#ifdef HAVE_VFX_MODIFICATION
#if VFX_USE_GRAPH_VALUES
    uint instanceActiveIndex = asuint(UNITY_ACCESS_INSTANCED_PROP(PerInstance, _InstanceActiveIndex));
    /* WARNING: $splice Could not find named fragment 'VFXLoadGraphValues' */
#endif
    /* WARNING: $splice Could not find named fragment 'VFXSetFragInputs' */

#endif

    





    output.WorldSpacePosition = input.positionWS;
    output.ScreenPosition = ComputeScreenPos(TransformWorldToHClip(input.positionWS), _ProjectionParams.x);

    #if UNITY_UV_STARTS_AT_TOP
    output.PixelPosition = float2(input.positionCS.x, (_ProjectionParams.x < 0) ? (_ScaledScreenParams.y - input.positionCS.y) : input.positionCS.y);
    #else
    output.PixelPosition = float2(input.positionCS.x, (_ProjectionParams.x > 0) ? (_ScaledScreenParams.y - input.positionCS.y) : input.positionCS.y);
    #endif

    output.NDCPosition = output.PixelPosition.xy / _ScaledScreenParams.xy;
    output.NDCPosition.y = 1.0f - output.NDCPosition.y;

    output.uv0 = input.texCoord0;
    output.uv1 = input.texCoord1;
    output.uv2 = input.texCoord2;
    output.VertexColor = input.color;
#if UNITY_ANY_INSTANCING_ENABLED
#else // TODO: XR support for procedural instancing because in this case UNITY_ANY_INSTANCING_ENABLED is not defined and instanceID is incorrect.
#endif
    output.TimeParameters = _TimeParameters.xyz; // This is mainly for LW as HD overwrite this value
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
#define BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN output.FaceSign =                    IS_FRONT_VFACE(input.cullFace, true, false);
#else
#define BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN
#endif
#undef BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN

        return output;
}

// --------------------------------------------------
// Main

#include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/Varyings.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/UnlitGBufferPass.hlsl"
#include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/GBufferOutputFormat.hlsl"

// --------------------------------------------------
// Visual Effect Vertex Invocations
#ifdef HAVE_VFX_MODIFICATION
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/VisualEffectVertex.hlsl"
#endif

ENDHLSL
}
Pass
{
    Name "SceneSelectionPass"
    Tags
    {
        "LightMode" = "SceneSelectionPass"
    }

// Render State
Cull Off

// Debug
// <None>

// --------------------------------------------------
// Pass

HLSLPROGRAM

// Pragmas
#pragma target 2.0
#pragma vertex vert
#pragma fragment frag

// Keywords
// PassKeywords: <None>
#pragma shader_feature_local _ALPHA_USEALPHAFADE _ALPHA_USEDISSOLVE _ALPHA_USEBOTH
#pragma shader_feature_local _BLENDBETWEENMASK_MULTIPLY _BLENDBETWEENMASK_ADD _BLENDBETWEENMASK_SUBTRACT

#if defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_0
#elif defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_1
#elif defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_SUBTRACT)
#define KEYWORD_PERMUTATION_2
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_3
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_4
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_SUBTRACT)
#define KEYWORD_PERMUTATION_5
#elif defined(_ALPHA_USEBOTH) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_6
#elif defined(_ALPHA_USEBOTH) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_7
#else
#define KEYWORD_PERMUTATION_8
#endif


// Defines

#define ATTRIBUTES_NEED_NORMAL
#define ATTRIBUTES_NEED_TANGENT
#define ATTRIBUTES_NEED_TEXCOORD0
#define ATTRIBUTES_NEED_TEXCOORD1
#define ATTRIBUTES_NEED_TEXCOORD2
#define ATTRIBUTES_NEED_COLOR
#define FEATURES_GRAPH_VERTEX_NORMAL_OUTPUT
#define FEATURES_GRAPH_VERTEX_TANGENT_OUTPUT
#define VARYINGS_NEED_POSITION_WS
#define VARYINGS_NEED_TEXCOORD0
#define VARYINGS_NEED_TEXCOORD1
#define VARYINGS_NEED_TEXCOORD2
#define VARYINGS_NEED_COLOR
#define FEATURES_GRAPH_VERTEX
/* WARNING: $splice Could not find named fragment 'PassInstancing' */
#define SHADERPASS SHADERPASS_DEPTHONLY
#define SCENESELECTIONPASS 1
#define ALPHA_CLIP_THRESHOLD 1
#define _ALPHATEST_ON 1
#define REQUIRE_DEPTH_TEXTURE


// custom interpolator pre-include
/* WARNING: $splice Could not find named fragment 'sgci_CustomInterpolatorPreInclude' */

// Includes
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Texture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include_with_pragmas "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRenderingKeywords.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRendering.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Input.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/TextureStack.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/DebugMipmapStreamingMacros.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ShaderGraphFunctions.hlsl"
#include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/ShaderPass.hlsl"

// --------------------------------------------------
// Structs and Packing

// custom interpolators pre packing
/* WARNING: $splice Could not find named fragment 'CustomInterpolatorPrePacking' */

struct Attributes
{
 float3 positionOS : POSITION;
 float3 normalOS : NORMAL;
 float4 tangentOS : TANGENT;
 float4 uv0 : TEXCOORD0;
 float4 uv1 : TEXCOORD1;
 float4 uv2 : TEXCOORD2;
 float4 color : COLOR;
#if UNITY_ANY_INSTANCING_ENABLED || defined(ATTRIBUTES_NEED_INSTANCEID)
 uint instanceID : INSTANCEID_SEMANTIC;
#endif
};
struct Varyings
{
 float4 positionCS : SV_POSITION;
 float3 positionWS;
 float4 texCoord0;
 float4 texCoord1;
 float4 texCoord2;
 float4 color;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
 uint instanceID : CUSTOM_INSTANCE_ID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
 uint stereoTargetEyeIndexAsBlendIdx0 : BLENDINDICES0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
 uint stereoTargetEyeIndexAsRTArrayIdx : SV_RenderTargetArrayIndex;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
 FRONT_FACE_TYPE cullFace : FRONT_FACE_SEMANTIC;
#endif
};
struct SurfaceDescriptionInputs
{
 float3 WorldSpacePosition;
 float4 ScreenPosition;
 float2 NDCPosition;
 float2 PixelPosition;
 float4 uv0;
 float4 uv1;
 float4 uv2;
 float4 VertexColor;
 float3 TimeParameters;
};
struct VertexDescriptionInputs
{
 float3 ObjectSpaceNormal;
 float3 ObjectSpaceTangent;
 float3 ObjectSpacePosition;
};
struct PackedVaryings
{
 float4 positionCS : SV_POSITION;
 float4 texCoord0 : INTERP0;
 float4 texCoord1 : INTERP1;
 float4 texCoord2 : INTERP2;
 float4 color : INTERP3;
 float3 positionWS : INTERP4;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
 uint instanceID : CUSTOM_INSTANCE_ID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
 uint stereoTargetEyeIndexAsBlendIdx0 : BLENDINDICES0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
 uint stereoTargetEyeIndexAsRTArrayIdx : SV_RenderTargetArrayIndex;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
 FRONT_FACE_TYPE cullFace : FRONT_FACE_SEMANTIC;
#endif
};

PackedVaryings PackVaryings (Varyings input)
{
PackedVaryings output;
ZERO_INITIALIZE(PackedVaryings, output);
output.positionCS = input.positionCS;
output.texCoord0.xyzw = input.texCoord0;
output.texCoord1.xyzw = input.texCoord1;
output.texCoord2.xyzw = input.texCoord2;
output.color.xyzw = input.color;
output.positionWS.xyz = input.positionWS;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
output.instanceID = input.instanceID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
output.stereoTargetEyeIndexAsBlendIdx0 = input.stereoTargetEyeIndexAsBlendIdx0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
output.stereoTargetEyeIndexAsRTArrayIdx = input.stereoTargetEyeIndexAsRTArrayIdx;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
output.cullFace = input.cullFace;
#endif
return output;
}

Varyings UnpackVaryings (PackedVaryings input)
{
Varyings output;
output.positionCS = input.positionCS;
output.texCoord0 = input.texCoord0.xyzw;
output.texCoord1 = input.texCoord1.xyzw;
output.texCoord2 = input.texCoord2.xyzw;
output.color = input.color.xyzw;
output.positionWS = input.positionWS.xyz;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
output.instanceID = input.instanceID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
output.stereoTargetEyeIndexAsBlendIdx0 = input.stereoTargetEyeIndexAsBlendIdx0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
output.stereoTargetEyeIndexAsRTArrayIdx = input.stereoTargetEyeIndexAsRTArrayIdx;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
output.cullFace = input.cullFace;
#endif
return output;
}


// --------------------------------------------------
// Graph

// Graph Properties
CBUFFER_START(UnityPerMaterial)
float4 Texture2D_3df04dddeab4420c8fa2aaeef72bcb87_TexelSize;
float _Emission;
float2 _MainTexTiling;
float2 _SubmaskScroll;
float _Dissolve_Falloff;
float2 _SubmaskOffset;
float4 _DissolveTex_TexelSize;
float2 _Dissolve_Scroll;
float2 _Dissolve_Tiling;
float _Use_Gradient_Mask;
float4 _GradientTex_TexelSize;
float2 _Gradient_Offset;
float2 _Gradient_tiling;
float _Rotation;
float _Use_Dissolve_Tex;
float _Simple_Noise_Scale;
float2 _Scroll;
float4 _MaskTex_TexelSize;
float2 _Offset;
float _OneMinus;
float _MainTexRotation;
float _Dissolve_Tex_Oneminus;
float2 _MainTexOffset;
float _MaskTexRot;
float _UseCustomdata_Color;
float _GradientMaskPower;
float _MaskPower;
float _Opacity;
float _UseSoftParticle;
float _SoftParticlePow;
float _DissovleTexRot;
float _DissolveStr;
float _Toon;
float _Toonstep;
float2 _MaskScroll;
float4 _SubmaskTex_TexelSize;
float _SubmaskRot;
float _UseCustomdataOffset;
float _EdgeWidth;
float4 _EdgeCol;
float _UseAlphaChannel;
UNITY_TEXTURE_STREAMING_DEBUG_VARS;
       float4 _VfxStyleTint;
    float _VfxStyleBrightness, _VfxStyleSaturation, _VfxStyleStrength, _VfxBands;
    float _VfxEdgeThreshold, _VfxEdgeSoftness, _VfxGlow, _VfxRingWidth, _VfxPulse;
CBUFFER_END
#include "Assets/09.VisualEffects/Styling/Shaders/VfxGraphic.hlsl"


// Object and Global properties
SAMPLER(SamplerState_Linear_Repeat);
TEXTURE2D(Texture2D_3df04dddeab4420c8fa2aaeef72bcb87);
SAMPLER(samplerTexture2D_3df04dddeab4420c8fa2aaeef72bcb87);
TEXTURE2D(_DissolveTex);
SAMPLER(sampler_DissolveTex);
TEXTURE2D(_GradientTex);
SAMPLER(sampler_GradientTex);
TEXTURE2D(_MaskTex);
SAMPLER(sampler_MaskTex);
TEXTURE2D(_SubmaskTex);
SAMPLER(sampler_SubmaskTex);

// Graph Includes
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Hashes.hlsl"

// -- Property used by ScenePickingPass
#ifdef SCENEPICKINGPASS
float4 _SelectionID;
#endif

// -- Properties used by SceneSelectionPass
#ifdef SCENESELECTIONPASS
int _ObjectId;
int _PassValue;
#endif

// Graph Functions

void Unity_SceneDepth_Linear01_float(float4 UV, out float Out)
{
    Out = Linear01Depth(SHADERGRAPH_SAMPLE_SCENE_DEPTH(UV.xy), _ZBufferParams);
}

void Unity_Multiply_float_float(float A, float B, out float Out)
{
Out = A * B;
}

void Unity_Subtract_float(float A, float B, out float Out)
{
    Out = A - B;
}

void Unity_Saturate_float(float In, out float Out)
{
    Out = saturate(In);
}

void Unity_Branch_float4(float Predicate, float4 True, float4 False, out float4 Out)
{
    Out = Predicate ? True : False;
}

void Unity_Rotate_Degrees_float(float2 UV, float2 Center, float Rotation, out float2 Out)
{
    Rotation = Rotation * (3.1415926f/180.0f);
    UV -= Center;
    float s, c;
    sincos(Rotation, s, c);
    float3 r3 = float3(-s, c, s);
    float2 r1;
    r1.y = dot(UV, r3.xy);
    r1.x = dot(UV, r3.yz);
    Out = r1 + Center;
}

void Unity_Multiply_float2_float2(float2 A, float2 B, out float2 Out)
{
Out = A * B;
}

void Unity_TilingAndOffset_float(float2 UV, float2 Tiling, float2 Offset, out float2 Out)
{
    Out = UV * Tiling + Offset;
}

void Unity_Branch_float2(float Predicate, float2 True, float2 False, out float2 Out)
{
    Out = Predicate ? True : False;
}

void Unity_Add_float2(float2 A, float2 B, out float2 Out)
{
    Out = A + B;
}

void Unity_Multiply_float4_float4(float4 A, float4 B, out float4 Out)
{
Out = A * B;
}

void Unity_Add_float4(float4 A, float4 B, out float4 Out)
{
    Out = A + B;
}

void Unity_Subtract_float4(float4 A, float4 B, out float4 Out)
{
    Out = A - B;
}

void Unity_Saturate_float4(float4 In, out float4 Out)
{
    Out = saturate(In);
}

void Unity_Add_float(float A, float B, out float Out)
{
    Out = A + B;
}

void Unity_Power_float4(float4 A, float4 B, out float4 Out)
{
    Out = pow(A, B);
}

void Unity_Posterize_float(float In, float Steps, out float Out)
{
    Out = floor(In * Steps) / Steps;
}

void Unity_OneMinus_float4(float4 In, out float4 Out)
{
    Out = 1 - In;
}

float Unity_SimpleNoise_ValueNoise_LegacySine_float (float2 uv)
{
float2 i = floor(uv);
float2 f = frac(uv);
f = f * f * (3.0 - 2.0 * f);
uv = abs(frac(uv) - 0.5);
float2 c0 = i + float2(0.0, 0.0);
float2 c1 = i + float2(1.0, 0.0);
float2 c2 = i + float2(0.0, 1.0);
float2 c3 = i + float2(1.0, 1.0);
float r0; Hash_LegacySine_2_1_float(c0, r0);
float r1; Hash_LegacySine_2_1_float(c1, r1);
float r2; Hash_LegacySine_2_1_float(c2, r2);
float r3; Hash_LegacySine_2_1_float(c3, r3);
float bottomOfGrid = lerp(r0, r1, f.x);
float topOfGrid = lerp(r2, r3, f.x);
float t = lerp(bottomOfGrid, topOfGrid, f.y);
return t;
}

void Unity_SimpleNoise_LegacySine_float(float2 UV, float Scale, out float Out)
{
float freq, amp;
Out = 0.0f;
freq = pow(2.0, float(0));
amp = pow(0.5, float(3-0));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
freq = pow(2.0, float(1));
amp = pow(0.5, float(3-1));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
freq = pow(2.0, float(2));
amp = pow(0.5, float(3-2));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
}

void Unity_Remap_float4(float4 In, float2 InMinMax, float2 OutMinMax, out float4 Out)
{
    Out = OutMinMax.x + (In - InMinMax.x) * (OutMinMax.y - OutMinMax.x) / (InMinMax.y - InMinMax.x);
}

void Unity_OneMinus_float(float In, out float Out)
{
    Out = 1 - In;
}

void Unity_Remap_float(float In, float2 InMinMax, float2 OutMinMax, out float Out)
{
    Out = OutMinMax.x + (In - InMinMax.x) * (OutMinMax.y - OutMinMax.x) / (InMinMax.y - InMinMax.x);
}

void Unity_Smoothstep_float(float Edge1, float Edge2, float In, out float Out)
{
    Out = smoothstep(Edge1, Edge2, In);
}

struct Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float
{
};

void SG_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float(float _In, float _Falloff, float _Dissolve_Amount, Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float IN, out float Out_1)
{
float _Property_eeee8a2874344100a20b0b4ea6f4baf7_Out_0_Float = _Dissolve_Amount;
float _Property_717f2d0a8b7548eba2a5c2d0682014a1_Out_0_Float = _Falloff;
float _Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float;
Unity_Subtract_float(float(0), _Property_717f2d0a8b7548eba2a5c2d0682014a1_Out_0_Float, _Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float);
float2 _Vector2_c594585d26104f1ebe2f74b30c3ddb15_Out_0_Vector2 = float2(_Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float, float(1));
float _Remap_b80cca194eed47779f695ee884a85873_Out_3_Float;
Unity_Remap_float(_Property_eeee8a2874344100a20b0b4ea6f4baf7_Out_0_Float, float2 (0, 1), _Vector2_c594585d26104f1ebe2f74b30c3ddb15_Out_0_Vector2, _Remap_b80cca194eed47779f695ee884a85873_Out_3_Float);
float _Property_5b830bd97ed34d2e88f77a80085ac278_Out_0_Float = _Falloff;
float _Add_482a802368b0454faa11641076ab77d1_Out_2_Float;
Unity_Add_float(_Remap_b80cca194eed47779f695ee884a85873_Out_3_Float, _Property_5b830bd97ed34d2e88f77a80085ac278_Out_0_Float, _Add_482a802368b0454faa11641076ab77d1_Out_2_Float);
float _Property_e26c36e394fc4b46b5ea2114eb5a6ec7_Out_0_Float = _In;
float _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float;
Unity_Smoothstep_float(_Remap_b80cca194eed47779f695ee884a85873_Out_3_Float, _Add_482a802368b0454faa11641076ab77d1_Out_2_Float, _Property_e26c36e394fc4b46b5ea2114eb5a6ec7_Out_0_Float, _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float);
Out_1 = _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float;
}

// Custom interpolators pre vertex
/* WARNING: $splice Could not find named fragment 'CustomInterpolatorPreVertex' */

// Graph Vertex
struct VertexDescription
{
float3 Position;
float3 Normal;
float3 Tangent;
};

VertexDescription VertexDescriptionFunction(VertexDescriptionInputs IN)
{
VertexDescription description = (VertexDescription)0;
description.Position = IN.ObjectSpacePosition;
description.Normal = IN.ObjectSpaceNormal;
description.Tangent = IN.ObjectSpaceTangent;
return description;
}

// Custom interpolators, pre surface
#ifdef FEATURES_GRAPH_VERTEX
Varyings CustomInterpolatorPassThroughFunc(inout Varyings output, VertexDescription input)
{
return output;
}
#define CUSTOMINTERPOLATOR_VARYPASSTHROUGH_FUNC
#endif

// Graph Pixel
struct SurfaceDescription
{
float Alpha;
float AlphaClipThreshold;
};

SurfaceDescription SurfaceDescriptionFunction(SurfaceDescriptionInputs IN)
{
SurfaceDescription surface = (SurfaceDescription)0;
float _Property_74bea09b6c0a4e5586f5e2d00e200623_Out_0_Boolean = _UseSoftParticle;
float _Property_61904ec801494966be93ba27127fce7e_Out_0_Float = _SoftParticlePow;
float _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float;
Unity_SceneDepth_Linear01_float(float4(IN.NDCPosition.xy, 0, 0), _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float);
float _Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float;
Unity_Multiply_float_float(_ProjectionParams.z, _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float, _Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float);
float4 _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4 = IN.ScreenPosition;
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_R_1_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[0];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_G_2_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[1];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_B_3_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[2];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_A_4_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[3];
float _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float;
Unity_Subtract_float(_Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float, _Split_f77cd0d2d4f64678b52b7adc02d420b0_A_4_Float, _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float);
float _Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float;
Unity_Multiply_float_float(_Property_61904ec801494966be93ba27127fce7e_Out_0_Float, _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float, _Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float);
float _Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float;
Unity_Saturate_float(_Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float, _Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float);
float _Property_98dc79c8e12a428eaf567711ed6f86f7_Out_0_Boolean = _Use_Gradient_Mask;
float _Property_21d826a222d74a1a955da1f10c9ee4dc_Out_0_Boolean = _UseCustomdata_Color;
float4 _UV_002ecb90ef904b5bb2b09e93640a43f0_Out_0_Vector4 = IN.uv1;
float4 _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4;
Unity_Branch_float4(_Property_21d826a222d74a1a955da1f10c9ee4dc_Out_0_Boolean, _UV_002ecb90ef904b5bb2b09e93640a43f0_Out_0_Vector4, IN.VertexColor, _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4);
float _Split_b3c01ec7b87b479899d21e41a78e7b89_R_1_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[0];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_G_2_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[1];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_B_3_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[2];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[3];
float _Property_a7554ab79dc8436ba68dfdd6f54cad7f_Out_0_Boolean = _UseAlphaChannel;
float _Property_c377ab22cf2f48c8abf31b2672a1acc4_Out_0_Boolean = _Toon;
UnityTexture2D _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_MaskTex, sampler_MaskTex, _MaskTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_d017a47dbf4e47e3aabb8221f86e5f24_Out_0_Float = _MaskTexRot;
float2 _Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_d017a47dbf4e47e3aabb8221f86e5f24_Out_0_Float, _Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2);
float2 _Property_2588eefa81294092a6174b97eda30aa0_Out_0_Vector2 = _MaskScroll;
float2 _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_2588eefa81294092a6174b97eda30aa0_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2);
float2 _TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2, float2 (1, 1), _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2, _TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2);
float _Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean = _UseCustomdataOffset;
float4 _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4 = IN.uv2;
float _Split_1b9ffeef96544725af034fe0699fffc5_R_1_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[0];
float _Split_1b9ffeef96544725af034fe0699fffc5_G_2_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[1];
float _Split_1b9ffeef96544725af034fe0699fffc5_B_3_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[2];
float _Split_1b9ffeef96544725af034fe0699fffc5_A_4_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[3];
float2 _Vector2_f4e0efdb2d6c4bd280661b52bf21530a_Out_0_Vector2 = float2(_Split_1b9ffeef96544725af034fe0699fffc5_R_1_Float, _Split_1b9ffeef96544725af034fe0699fffc5_G_2_Float);
float2 _Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2;
Unity_Branch_float2(_Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean, _Vector2_f4e0efdb2d6c4bd280661b52bf21530a_Out_0_Vector2, float2(0, 0), _Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2);
float2 _Property_02b1275544464aa081b810145f8d9590_Out_0_Vector2 = _Offset;
float2 _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2;
Unity_Add_float2(_Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2, _Property_02b1275544464aa081b810145f8d9590_Out_0_Vector2, _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2);
float2 _TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2;
Unity_TilingAndOffset_float(_TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2, float2 (1, 1), _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2, _TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2);
float4 _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.tex, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.samplerstate, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2) );
if (_Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_R_4_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.r;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_G_5_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.g;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_B_6_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.b;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_A_7_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.a;
UnityTexture2D _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_SubmaskTex, sampler_SubmaskTex, _SubmaskTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_378014711c614e6ba1a5b59df6bf6657_Out_0_Float = _SubmaskRot;
float2 _Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_378014711c614e6ba1a5b59df6bf6657_Out_0_Float, _Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2);
float2 _Property_836b556b993247a998702deac2e7c531_Out_0_Vector2 = _SubmaskScroll;
float2 _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_836b556b993247a998702deac2e7c531_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2);
float2 _TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2, float2 (1, 1), _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2, _TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2);
float2 _Property_1ea177c0f63942b88e51f81212bc5bb6_Out_0_Vector2 = _SubmaskOffset;
float2 _Vector2_cb72f534165e4b70b2b89d8954e2ec05_Out_0_Vector2 = float2(_Split_1b9ffeef96544725af034fe0699fffc5_B_3_Float, _Split_1b9ffeef96544725af034fe0699fffc5_A_4_Float);
float2 _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2;
Unity_Branch_float2(_Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean, _Vector2_cb72f534165e4b70b2b89d8954e2ec05_Out_0_Vector2, float2(0, 0), _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2);
float2 _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2;
Unity_Add_float2(_Property_1ea177c0f63942b88e51f81212bc5bb6_Out_0_Vector2, _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2, _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2);
float2 _TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2;
Unity_TilingAndOffset_float(_TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2, float2 (1, 1), _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2, _TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2);
float4 _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.tex, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.samplerstate, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2) );
if (_Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_R_4_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.r;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_G_5_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.g;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_B_6_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.b;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_A_7_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.a;
float4 _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4;
Unity_Multiply_float4_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4);
float4 _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4;
Unity_Add_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4);
float4 _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4;
Unity_Subtract_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4);
#if defined(_BLENDBETWEENMASK_MULTIPLY)
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4;
#elif defined(_BLENDBETWEENMASK_ADD)
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4;
#else
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4;
#endif
float4 _Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4;
Unity_Saturate_float4(_BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4, _Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4);
float _Property_7423ef7feb044b2687c32b7754590106_Out_0_Float = _MaskPower;
float _Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float;
Unity_Add_float(_Property_7423ef7feb044b2687c32b7754590106_Out_0_Float, float(1), _Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float);
float4 _Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4;
Unity_Power_float4(_Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4, (_Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float.xxxx), _Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4);
float4 _Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4;
Unity_Saturate_float4(_Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4, _Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4);
UnityTexture2D _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D = UnityBuildTexture2DStructInternal(Texture2D_3df04dddeab4420c8fa2aaeef72bcb87, samplerTexture2D_3df04dddeab4420c8fa2aaeef72bcb87, Texture2D_3df04dddeab4420c8fa2aaeef72bcb87_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float2 _Property_7f5e82079e1e49bea5f5356fdf062f04_Out_0_Vector2 = _Scroll;
float2 _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_7f5e82079e1e49bea5f5356fdf062f04_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2);
float2 _TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2;
Unity_TilingAndOffset_float(IN.uv0.xy, float2 (1, 1), _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2, _TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2);
float _Property_dd88f0652b1448bd8b052955022cc986_Out_0_Float = _MainTexRotation;
float2 _Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2;
Unity_Rotate_Degrees_float(_TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2, float2 (0.5, 0.5), _Property_dd88f0652b1448bd8b052955022cc986_Out_0_Float, _Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2);
float2 _Property_44f61f7ccb41402796dfc20f9c35e89e_Out_0_Vector2 = _MainTexTiling;
float2 _Property_ac4592a5cc424fb98f7b8da25a7b6f20_Out_0_Vector2 = _MainTexOffset;
float2 _TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2, _Property_44f61f7ccb41402796dfc20f9c35e89e_Out_0_Vector2, _Property_ac4592a5cc424fb98f7b8da25a7b6f20_Out_0_Vector2, _TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2);
float4 _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.tex, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.samplerstate, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2) );
if (_Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_R_4_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.r;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_G_5_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.g;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_B_6_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.b;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_A_7_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.a;
float4 _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4;
Unity_Multiply_float4_float4(_Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4, _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4, _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4);
float _Split_653e4b7cde284a78b94cf0079077ca09_R_1_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[0];
float _Split_653e4b7cde284a78b94cf0079077ca09_G_2_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[1];
float _Split_653e4b7cde284a78b94cf0079077ca09_B_3_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[2];
float _Split_653e4b7cde284a78b94cf0079077ca09_A_4_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[3];
float _Property_69f24095e2334d82986d6b05968d2ef7_Out_0_Float = _Toonstep;
float _Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float;
Unity_Posterize_float(_Split_653e4b7cde284a78b94cf0079077ca09_R_1_Float, _Property_69f24095e2334d82986d6b05968d2ef7_Out_0_Float, _Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float);
float4 _Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4;
Unity_Branch_float4(_Property_c377ab22cf2f48c8abf31b2672a1acc4_Out_0_Boolean, (_Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float.xxxx), _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4, _Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4);
float4 _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4;
Unity_Saturate_float4(_Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4, _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4);
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_R_1_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[0];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_G_2_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[1];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_B_3_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[2];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_A_4_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[3];
float4 _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4;
Unity_Branch_float4(_Property_a7554ab79dc8436ba68dfdd6f54cad7f_Out_0_Boolean, (_Split_e63cbbf3368745b49b3db5ebfefabbeb_A_4_Float.xxxx), _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4, _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4);
float _Property_ab2f79898b7e4d1c80725a69010751cd_Out_0_Boolean = _OneMinus;
UnityTexture2D _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_GradientTex, sampler_GradientTex, _GradientTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_f7fc5ac30ced494baa7f02e22d333281_Out_0_Float = _Rotation;
float2 _Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_f7fc5ac30ced494baa7f02e22d333281_Out_0_Float, _Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2);
float2 _Property_fb375985bd0c4fb7ba567320235aabd1_Out_0_Vector2 = _Gradient_tiling;
float2 _Property_52e37ebec4b749e8a130a3cf927fbe97_Out_0_Vector2 = _Gradient_Offset;
float2 _TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2, _Property_fb375985bd0c4fb7ba567320235aabd1_Out_0_Vector2, _Property_52e37ebec4b749e8a130a3cf927fbe97_Out_0_Vector2, _TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2);
float4 _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.tex, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.samplerstate, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2) );
if (_Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_R_4_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.r;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_G_5_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.g;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_B_6_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.b;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_A_7_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.a;
float4 _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4;
Unity_OneMinus_float4(_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4);
float4 _Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4;
Unity_Branch_float4(_Property_ab2f79898b7e4d1c80725a69010751cd_Out_0_Boolean, _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4, _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4);
float _Property_9fba70ce4dc9465a81f0e5d4ec154bd9_Out_0_Float = _GradientMaskPower;
float _Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float;
Unity_Add_float(_Property_9fba70ce4dc9465a81f0e5d4ec154bd9_Out_0_Float, float(1), _Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float);
float4 _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4;
Unity_Power_float4(_Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4, (_Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float.xxxx), _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4);
float4 _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4, _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4);
float4 _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4;
Unity_Multiply_float4_float4((_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float.xxxx), _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4, _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4);
float4 _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4;
Unity_Multiply_float4_float4((_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float.xxxx), _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4);
float4 _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4;
Unity_Branch_float4(_Property_98dc79c8e12a428eaf567711ed6f86f7_Out_0_Boolean, _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4, _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4, _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4);
float _Property_4b0c67c7105f4f0e83e12e082532a857_Out_0_Boolean = _Use_Gradient_Mask;
float _Property_5f65b13c50194581b82fcadceb6d56c1_Out_0_Float = _DissolveStr;
float _Property_8a8b8fa7eb644e639f11fcd4fb4ed084_Out_0_Boolean = _Use_Dissolve_Tex;
float _Property_30c9ef22356f487b846873e7de53ae2b_Out_0_Boolean = _Dissolve_Tex_Oneminus;
UnityTexture2D _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_DissolveTex, sampler_DissolveTex, _DissolveTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_19e97d6d8b6749a8a1b96eccfa2d0759_Out_0_Float = _DissovleTexRot;
float2 _Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_19e97d6d8b6749a8a1b96eccfa2d0759_Out_0_Float, _Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2);
float2 _Property_3a64af798e3b4e4ca408f03fc819cecd_Out_0_Vector2 = _Dissolve_Tiling;
float2 _Property_47120f0871f147faa98c3721be37e752_Out_0_Vector2 = _Dissolve_Scroll;
float2 _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2;
Unity_Multiply_float2_float2((IN.TimeParameters.x.xx), _Property_47120f0871f147faa98c3721be37e752_Out_0_Vector2, _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2);
float2 _TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2, _Property_3a64af798e3b4e4ca408f03fc819cecd_Out_0_Vector2, _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2, _TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2);
float4 _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.tex, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.samplerstate, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2) );
if (_Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_R_4_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.r;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_G_5_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.g;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_B_6_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.b;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_A_7_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.a;
float4 _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4;
Unity_OneMinus_float4(_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4);
float4 _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4;
Unity_Branch_float4(_Property_30c9ef22356f487b846873e7de53ae2b_Out_0_Boolean, _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4, _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4);
float _Property_f99515c608734f36846c4e926e9306af_Out_0_Float = _Simple_Noise_Scale;
float _SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float;
Unity_SimpleNoise_LegacySine_float(_TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2, _Property_f99515c608734f36846c4e926e9306af_Out_0_Float, _SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float);
float4 _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4;
Unity_Branch_float4(_Property_8a8b8fa7eb644e639f11fcd4fb4ed084_Out_0_Boolean, _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4, (_SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float.xxxx), _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4);
float4 _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4;
Unity_Multiply_float4_float4((_Property_5f65b13c50194581b82fcadceb6d56c1_Out_0_Float.xxxx), _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4, _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4);
float4 _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4;
Unity_Multiply_float4_float4(_Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4, _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4, _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4);
float4 _Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4;
Unity_Branch_float4(_Property_4b0c67c7105f4f0e83e12e082532a857_Out_0_Boolean, _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4, _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4, _Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4);
float4 _Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4;
Unity_Remap_float4(_Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4, float2 (0, 1), float2 (0.2, 0.9), _Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4);
float _Property_8c09dd5e25c243a2bb85094a1882ff8a_Out_0_Float = _Dissolve_Falloff;
float _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float;
Unity_OneMinus_float(_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float, _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float);
Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839;
float _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float;
SG_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float((_Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4).x, _Property_8c09dd5e25c243a2bb85094a1882ff8a_Out_0_Float, _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float, _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839, _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float);
float4 _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, (_DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float.xxxx), _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4);
float4 _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4, _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4, _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4);
#if defined(_ALPHA_USEALPHAFADE)
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4;
#elif defined(_ALPHA_USEDISSOLVE)
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4;
#else
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4;
#endif
float4 _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4;
Unity_Multiply_float4_float4((_Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float.xxxx), _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4, _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4);
float4 _Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4;
Unity_Branch_float4(_Property_74bea09b6c0a4e5586f5e2d00e200623_Out_0_Boolean, _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4, _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4, _Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4);
float _Property_0485d8daa98d40448b661182c4136d83_Out_0_Float = _Opacity;
float4 _Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4, (_Property_0485d8daa98d40448b661182c4136d83_Out_0_Float.xxxx), _Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4);
float4 _Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4;
Unity_Saturate_float4(_Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4, _Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4);
surface.Alpha = (_Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4).x;
surface.AlphaClipThreshold = float(0);
return surface;
}

// --------------------------------------------------
// Build Graph Inputs
#ifdef HAVE_VFX_MODIFICATION
#define VFX_SRP_ATTRIBUTES Attributes
#define VFX_SRP_VARYINGS Varyings
#define VFX_SRP_SURFACE_INPUTS SurfaceDescriptionInputs
#endif
VertexDescriptionInputs BuildVertexDescriptionInputs(Attributes input)
{
    VertexDescriptionInputs output;
    ZERO_INITIALIZE(VertexDescriptionInputs, output);

    output.ObjectSpaceNormal =                          input.normalOS;
    output.ObjectSpaceTangent =                         input.tangentOS.xyz;
    output.ObjectSpacePosition =                        input.positionOS;
#if UNITY_ANY_INSTANCING_ENABLED
#else // TODO: XR support for procedural instancing because in this case UNITY_ANY_INSTANCING_ENABLED is not defined and instanceID is incorrect.
#endif

    return output;
}
SurfaceDescriptionInputs BuildSurfaceDescriptionInputs(Varyings input)
{
    SurfaceDescriptionInputs output;
    ZERO_INITIALIZE(SurfaceDescriptionInputs, output);

#ifdef HAVE_VFX_MODIFICATION
#if VFX_USE_GRAPH_VALUES
    uint instanceActiveIndex = asuint(UNITY_ACCESS_INSTANCED_PROP(PerInstance, _InstanceActiveIndex));
    /* WARNING: $splice Could not find named fragment 'VFXLoadGraphValues' */
#endif
    /* WARNING: $splice Could not find named fragment 'VFXSetFragInputs' */

#endif

    





    output.WorldSpacePosition = input.positionWS;
    output.ScreenPosition = ComputeScreenPos(TransformWorldToHClip(input.positionWS), _ProjectionParams.x);

    #if UNITY_UV_STARTS_AT_TOP
    output.PixelPosition = float2(input.positionCS.x, (_ProjectionParams.x < 0) ? (_ScaledScreenParams.y - input.positionCS.y) : input.positionCS.y);
    #else
    output.PixelPosition = float2(input.positionCS.x, (_ProjectionParams.x > 0) ? (_ScaledScreenParams.y - input.positionCS.y) : input.positionCS.y);
    #endif

    output.NDCPosition = output.PixelPosition.xy / _ScaledScreenParams.xy;
    output.NDCPosition.y = 1.0f - output.NDCPosition.y;

    output.uv0 = input.texCoord0;
    output.uv1 = input.texCoord1;
    output.uv2 = input.texCoord2;
    output.VertexColor = input.color;
#if UNITY_ANY_INSTANCING_ENABLED
#else // TODO: XR support for procedural instancing because in this case UNITY_ANY_INSTANCING_ENABLED is not defined and instanceID is incorrect.
#endif
    output.TimeParameters = _TimeParameters.xyz; // This is mainly for LW as HD overwrite this value
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
#define BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN output.FaceSign =                    IS_FRONT_VFACE(input.cullFace, true, false);
#else
#define BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN
#endif
#undef BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN

        return output;
}

// --------------------------------------------------
// Main

#include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/Varyings.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/SelectionPickingPass.hlsl"

// --------------------------------------------------
// Visual Effect Vertex Invocations
#ifdef HAVE_VFX_MODIFICATION
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/VisualEffectVertex.hlsl"
#endif

ENDHLSL
}
Pass
{
    Name "ScenePickingPass"
    Tags
    {
        "LightMode" = "Picking"
    }

// Render State
Cull Off

// Debug
// <None>

// --------------------------------------------------
// Pass

HLSLPROGRAM

// Pragmas
#pragma target 2.0
#pragma vertex vert
#pragma fragment frag

// Keywords
// PassKeywords: <None>
#pragma shader_feature_local _ALPHA_USEALPHAFADE _ALPHA_USEDISSOLVE _ALPHA_USEBOTH
#pragma shader_feature_local _BLENDBETWEENMASK_MULTIPLY _BLENDBETWEENMASK_ADD _BLENDBETWEENMASK_SUBTRACT

#if defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_0
#elif defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_1
#elif defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_SUBTRACT)
#define KEYWORD_PERMUTATION_2
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_3
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_4
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_SUBTRACT)
#define KEYWORD_PERMUTATION_5
#elif defined(_ALPHA_USEBOTH) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_6
#elif defined(_ALPHA_USEBOTH) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_7
#else
#define KEYWORD_PERMUTATION_8
#endif


// Defines

#define ATTRIBUTES_NEED_NORMAL
#define ATTRIBUTES_NEED_TANGENT
#define ATTRIBUTES_NEED_TEXCOORD0
#define ATTRIBUTES_NEED_TEXCOORD1
#define ATTRIBUTES_NEED_TEXCOORD2
#define ATTRIBUTES_NEED_COLOR
#define FEATURES_GRAPH_VERTEX_NORMAL_OUTPUT
#define FEATURES_GRAPH_VERTEX_TANGENT_OUTPUT
#define VARYINGS_NEED_POSITION_WS
#define VARYINGS_NEED_TEXCOORD0
#define VARYINGS_NEED_TEXCOORD1
#define VARYINGS_NEED_TEXCOORD2
#define VARYINGS_NEED_COLOR
#define FEATURES_GRAPH_VERTEX
/* WARNING: $splice Could not find named fragment 'PassInstancing' */
#define SHADERPASS SHADERPASS_DEPTHONLY
#define SCENEPICKINGPASS 1
#define ALPHA_CLIP_THRESHOLD 1
#define _ALPHATEST_ON 1
#define REQUIRE_DEPTH_TEXTURE


// custom interpolator pre-include
/* WARNING: $splice Could not find named fragment 'sgci_CustomInterpolatorPreInclude' */

// Includes
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Texture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include_with_pragmas "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRenderingKeywords.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRendering.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Input.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/TextureStack.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/DebugMipmapStreamingMacros.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ShaderGraphFunctions.hlsl"
#include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/ShaderPass.hlsl"

// --------------------------------------------------
// Structs and Packing

// custom interpolators pre packing
/* WARNING: $splice Could not find named fragment 'CustomInterpolatorPrePacking' */

struct Attributes
{
 float3 positionOS : POSITION;
 float3 normalOS : NORMAL;
 float4 tangentOS : TANGENT;
 float4 uv0 : TEXCOORD0;
 float4 uv1 : TEXCOORD1;
 float4 uv2 : TEXCOORD2;
 float4 color : COLOR;
#if UNITY_ANY_INSTANCING_ENABLED || defined(ATTRIBUTES_NEED_INSTANCEID)
 uint instanceID : INSTANCEID_SEMANTIC;
#endif
};
struct Varyings
{
 float4 positionCS : SV_POSITION;
 float3 positionWS;
 float4 texCoord0;
 float4 texCoord1;
 float4 texCoord2;
 float4 color;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
 uint instanceID : CUSTOM_INSTANCE_ID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
 uint stereoTargetEyeIndexAsBlendIdx0 : BLENDINDICES0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
 uint stereoTargetEyeIndexAsRTArrayIdx : SV_RenderTargetArrayIndex;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
 FRONT_FACE_TYPE cullFace : FRONT_FACE_SEMANTIC;
#endif
};
struct SurfaceDescriptionInputs
{
 float3 WorldSpacePosition;
 float4 ScreenPosition;
 float2 NDCPosition;
 float2 PixelPosition;
 float4 uv0;
 float4 uv1;
 float4 uv2;
 float4 VertexColor;
 float3 TimeParameters;
};
struct VertexDescriptionInputs
{
 float3 ObjectSpaceNormal;
 float3 ObjectSpaceTangent;
 float3 ObjectSpacePosition;
};
struct PackedVaryings
{
 float4 positionCS : SV_POSITION;
 float4 texCoord0 : INTERP0;
 float4 texCoord1 : INTERP1;
 float4 texCoord2 : INTERP2;
 float4 color : INTERP3;
 float3 positionWS : INTERP4;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
 uint instanceID : CUSTOM_INSTANCE_ID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
 uint stereoTargetEyeIndexAsBlendIdx0 : BLENDINDICES0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
 uint stereoTargetEyeIndexAsRTArrayIdx : SV_RenderTargetArrayIndex;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
 FRONT_FACE_TYPE cullFace : FRONT_FACE_SEMANTIC;
#endif
};

PackedVaryings PackVaryings (Varyings input)
{
PackedVaryings output;
ZERO_INITIALIZE(PackedVaryings, output);
output.positionCS = input.positionCS;
output.texCoord0.xyzw = input.texCoord0;
output.texCoord1.xyzw = input.texCoord1;
output.texCoord2.xyzw = input.texCoord2;
output.color.xyzw = input.color;
output.positionWS.xyz = input.positionWS;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
output.instanceID = input.instanceID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
output.stereoTargetEyeIndexAsBlendIdx0 = input.stereoTargetEyeIndexAsBlendIdx0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
output.stereoTargetEyeIndexAsRTArrayIdx = input.stereoTargetEyeIndexAsRTArrayIdx;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
output.cullFace = input.cullFace;
#endif
return output;
}

Varyings UnpackVaryings (PackedVaryings input)
{
Varyings output;
output.positionCS = input.positionCS;
output.texCoord0 = input.texCoord0.xyzw;
output.texCoord1 = input.texCoord1.xyzw;
output.texCoord2 = input.texCoord2.xyzw;
output.color = input.color.xyzw;
output.positionWS = input.positionWS.xyz;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
output.instanceID = input.instanceID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
output.stereoTargetEyeIndexAsBlendIdx0 = input.stereoTargetEyeIndexAsBlendIdx0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
output.stereoTargetEyeIndexAsRTArrayIdx = input.stereoTargetEyeIndexAsRTArrayIdx;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
output.cullFace = input.cullFace;
#endif
return output;
}


// --------------------------------------------------
// Graph

// Graph Properties
CBUFFER_START(UnityPerMaterial)
float4 Texture2D_3df04dddeab4420c8fa2aaeef72bcb87_TexelSize;
float _Emission;
float2 _MainTexTiling;
float2 _SubmaskScroll;
float _Dissolve_Falloff;
float2 _SubmaskOffset;
float4 _DissolveTex_TexelSize;
float2 _Dissolve_Scroll;
float2 _Dissolve_Tiling;
float _Use_Gradient_Mask;
float4 _GradientTex_TexelSize;
float2 _Gradient_Offset;
float2 _Gradient_tiling;
float _Rotation;
float _Use_Dissolve_Tex;
float _Simple_Noise_Scale;
float2 _Scroll;
float4 _MaskTex_TexelSize;
float2 _Offset;
float _OneMinus;
float _MainTexRotation;
float _Dissolve_Tex_Oneminus;
float2 _MainTexOffset;
float _MaskTexRot;
float _UseCustomdata_Color;
float _GradientMaskPower;
float _MaskPower;
float _Opacity;
float _UseSoftParticle;
float _SoftParticlePow;
float _DissovleTexRot;
float _DissolveStr;
float _Toon;
float _Toonstep;
float2 _MaskScroll;
float4 _SubmaskTex_TexelSize;
float _SubmaskRot;
float _UseCustomdataOffset;
float _EdgeWidth;
float4 _EdgeCol;
float _UseAlphaChannel;
UNITY_TEXTURE_STREAMING_DEBUG_VARS;
       float4 _VfxStyleTint;
    float _VfxStyleBrightness, _VfxStyleSaturation, _VfxStyleStrength, _VfxBands;
    float _VfxEdgeThreshold, _VfxEdgeSoftness, _VfxGlow, _VfxRingWidth, _VfxPulse;
CBUFFER_END
#include "Assets/09.VisualEffects/Styling/Shaders/VfxGraphic.hlsl"


// Object and Global properties
SAMPLER(SamplerState_Linear_Repeat);
TEXTURE2D(Texture2D_3df04dddeab4420c8fa2aaeef72bcb87);
SAMPLER(samplerTexture2D_3df04dddeab4420c8fa2aaeef72bcb87);
TEXTURE2D(_DissolveTex);
SAMPLER(sampler_DissolveTex);
TEXTURE2D(_GradientTex);
SAMPLER(sampler_GradientTex);
TEXTURE2D(_MaskTex);
SAMPLER(sampler_MaskTex);
TEXTURE2D(_SubmaskTex);
SAMPLER(sampler_SubmaskTex);

// Graph Includes
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Hashes.hlsl"

// -- Property used by ScenePickingPass
#ifdef SCENEPICKINGPASS
float4 _SelectionID;
#endif

// -- Properties used by SceneSelectionPass
#ifdef SCENESELECTIONPASS
int _ObjectId;
int _PassValue;
#endif

// Graph Functions

void Unity_Branch_float4(float Predicate, float4 True, float4 False, out float4 Out)
{
    Out = Predicate ? True : False;
}

void Unity_Rotate_Degrees_float(float2 UV, float2 Center, float Rotation, out float2 Out)
{
    Rotation = Rotation * (3.1415926f/180.0f);
    UV -= Center;
    float s, c;
    sincos(Rotation, s, c);
    float3 r3 = float3(-s, c, s);
    float2 r1;
    r1.y = dot(UV, r3.xy);
    r1.x = dot(UV, r3.yz);
    Out = r1 + Center;
}

void Unity_Multiply_float2_float2(float2 A, float2 B, out float2 Out)
{
Out = A * B;
}

void Unity_TilingAndOffset_float(float2 UV, float2 Tiling, float2 Offset, out float2 Out)
{
    Out = UV * Tiling + Offset;
}

void Unity_Branch_float2(float Predicate, float2 True, float2 False, out float2 Out)
{
    Out = Predicate ? True : False;
}

void Unity_Add_float2(float2 A, float2 B, out float2 Out)
{
    Out = A + B;
}

void Unity_Multiply_float4_float4(float4 A, float4 B, out float4 Out)
{
Out = A * B;
}

void Unity_Add_float4(float4 A, float4 B, out float4 Out)
{
    Out = A + B;
}

void Unity_Subtract_float4(float4 A, float4 B, out float4 Out)
{
    Out = A - B;
}

void Unity_Saturate_float4(float4 In, out float4 Out)
{
    Out = saturate(In);
}

void Unity_Add_float(float A, float B, out float Out)
{
    Out = A + B;
}

void Unity_Power_float4(float4 A, float4 B, out float4 Out)
{
    Out = pow(A, B);
}

void Unity_Posterize_float(float In, float Steps, out float Out)
{
    Out = floor(In * Steps) / Steps;
}

void Unity_ColorspaceConversion_Linear_RGB_float(float3 In, out float3 Out)
{
    float3 sRGBLo = In * 12.92;
    float3 sRGBHi = (pow(max(abs(In), 1.192092896e-07), float3(1.0 / 2.4, 1.0 / 2.4, 1.0 / 2.4)) * 1.055) - 0.055;
    Out = float3(In <= 0.0031308) ? sRGBLo : sRGBHi;
}

void Unity_Branch_float3(float Predicate, float3 True, float3 False, out float3 Out)
{
    Out = Predicate ? True : False;
}

void Unity_Multiply_float3_float3(float3 A, float3 B, out float3 Out)
{
Out = A * B;
}

void Unity_OneMinus_float4(float4 In, out float4 Out)
{
    Out = 1 - In;
}

float Unity_SimpleNoise_ValueNoise_LegacySine_float (float2 uv)
{
float2 i = floor(uv);
float2 f = frac(uv);
f = f * f * (3.0 - 2.0 * f);
uv = abs(frac(uv) - 0.5);
float2 c0 = i + float2(0.0, 0.0);
float2 c1 = i + float2(1.0, 0.0);
float2 c2 = i + float2(0.0, 1.0);
float2 c3 = i + float2(1.0, 1.0);
float r0; Hash_LegacySine_2_1_float(c0, r0);
float r1; Hash_LegacySine_2_1_float(c1, r1);
float r2; Hash_LegacySine_2_1_float(c2, r2);
float r3; Hash_LegacySine_2_1_float(c3, r3);
float bottomOfGrid = lerp(r0, r1, f.x);
float topOfGrid = lerp(r2, r3, f.x);
float t = lerp(bottomOfGrid, topOfGrid, f.y);
return t;
}

void Unity_SimpleNoise_LegacySine_float(float2 UV, float Scale, out float Out)
{
float freq, amp;
Out = 0.0f;
freq = pow(2.0, float(0));
amp = pow(0.5, float(3-0));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
freq = pow(2.0, float(1));
amp = pow(0.5, float(3-1));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
freq = pow(2.0, float(2));
amp = pow(0.5, float(3-2));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
}

void Unity_Remap_float4(float4 In, float2 InMinMax, float2 OutMinMax, out float4 Out)
{
    Out = OutMinMax.x + (In - InMinMax.x) * (OutMinMax.y - OutMinMax.x) / (InMinMax.y - InMinMax.x);
}

void Unity_OneMinus_float(float In, out float Out)
{
    Out = 1 - In;
}

void Unity_Subtract_float(float A, float B, out float Out)
{
    Out = A - B;
}

void Unity_Remap_float(float In, float2 InMinMax, float2 OutMinMax, out float Out)
{
    Out = OutMinMax.x + (In - InMinMax.x) * (OutMinMax.y - OutMinMax.x) / (InMinMax.y - InMinMax.x);
}

void Unity_Smoothstep_float(float Edge1, float Edge2, float In, out float Out)
{
    Out = smoothstep(Edge1, Edge2, In);
}

struct Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float
{
};

void SG_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float(float _In, float _Falloff, float _Dissolve_Amount, Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float IN, out float Out_1)
{
float _Property_eeee8a2874344100a20b0b4ea6f4baf7_Out_0_Float = _Dissolve_Amount;
float _Property_717f2d0a8b7548eba2a5c2d0682014a1_Out_0_Float = _Falloff;
float _Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float;
Unity_Subtract_float(float(0), _Property_717f2d0a8b7548eba2a5c2d0682014a1_Out_0_Float, _Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float);
float2 _Vector2_c594585d26104f1ebe2f74b30c3ddb15_Out_0_Vector2 = float2(_Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float, float(1));
float _Remap_b80cca194eed47779f695ee884a85873_Out_3_Float;
Unity_Remap_float(_Property_eeee8a2874344100a20b0b4ea6f4baf7_Out_0_Float, float2 (0, 1), _Vector2_c594585d26104f1ebe2f74b30c3ddb15_Out_0_Vector2, _Remap_b80cca194eed47779f695ee884a85873_Out_3_Float);
float _Property_5b830bd97ed34d2e88f77a80085ac278_Out_0_Float = _Falloff;
float _Add_482a802368b0454faa11641076ab77d1_Out_2_Float;
Unity_Add_float(_Remap_b80cca194eed47779f695ee884a85873_Out_3_Float, _Property_5b830bd97ed34d2e88f77a80085ac278_Out_0_Float, _Add_482a802368b0454faa11641076ab77d1_Out_2_Float);
float _Property_e26c36e394fc4b46b5ea2114eb5a6ec7_Out_0_Float = _In;
float _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float;
Unity_Smoothstep_float(_Remap_b80cca194eed47779f695ee884a85873_Out_3_Float, _Add_482a802368b0454faa11641076ab77d1_Out_2_Float, _Property_e26c36e394fc4b46b5ea2114eb5a6ec7_Out_0_Float, _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float);
Out_1 = _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float;
}

void Unity_Add_float3(float3 A, float3 B, out float3 Out)
{
    Out = A + B;
}

void Unity_SceneDepth_Linear01_float(float4 UV, out float Out)
{
    Out = Linear01Depth(SHADERGRAPH_SAMPLE_SCENE_DEPTH(UV.xy), _ZBufferParams);
}

void Unity_Multiply_float_float(float A, float B, out float Out)
{
Out = A * B;
}

void Unity_Saturate_float(float In, out float Out)
{
    Out = saturate(In);
}

// Custom interpolators pre vertex
/* WARNING: $splice Could not find named fragment 'CustomInterpolatorPreVertex' */

// Graph Vertex
struct VertexDescription
{
float3 Position;
float3 Normal;
float3 Tangent;
};

VertexDescription VertexDescriptionFunction(VertexDescriptionInputs IN)
{
VertexDescription description = (VertexDescription)0;
description.Position = IN.ObjectSpacePosition;
description.Normal = IN.ObjectSpaceNormal;
description.Tangent = IN.ObjectSpaceTangent;
return description;
}

// Custom interpolators, pre surface
#ifdef FEATURES_GRAPH_VERTEX
Varyings CustomInterpolatorPassThroughFunc(inout Varyings output, VertexDescription input)
{
return output;
}
#define CUSTOMINTERPOLATOR_VARYPASSTHROUGH_FUNC
#endif

// Graph Pixel
struct SurfaceDescription
{
float3 BaseColor;
float Alpha;
float AlphaClipThreshold;
};

SurfaceDescription SurfaceDescriptionFunction(SurfaceDescriptionInputs IN)
{
SurfaceDescription surface = (SurfaceDescription)0;
float Boolean_675cbb4c03e34d9995b41ee5774a70cf = 0;
float _Property_21d826a222d74a1a955da1f10c9ee4dc_Out_0_Boolean = _UseCustomdata_Color;
float4 _UV_002ecb90ef904b5bb2b09e93640a43f0_Out_0_Vector4 = IN.uv1;
float4 _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4;
Unity_Branch_float4(_Property_21d826a222d74a1a955da1f10c9ee4dc_Out_0_Boolean, _UV_002ecb90ef904b5bb2b09e93640a43f0_Out_0_Vector4, IN.VertexColor, _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4);
float _Property_c377ab22cf2f48c8abf31b2672a1acc4_Out_0_Boolean = _Toon;
UnityTexture2D _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_MaskTex, sampler_MaskTex, _MaskTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_d017a47dbf4e47e3aabb8221f86e5f24_Out_0_Float = _MaskTexRot;
float2 _Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_d017a47dbf4e47e3aabb8221f86e5f24_Out_0_Float, _Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2);
float2 _Property_2588eefa81294092a6174b97eda30aa0_Out_0_Vector2 = _MaskScroll;
float2 _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_2588eefa81294092a6174b97eda30aa0_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2);
float2 _TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2, float2 (1, 1), _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2, _TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2);
float _Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean = _UseCustomdataOffset;
float4 _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4 = IN.uv2;
float _Split_1b9ffeef96544725af034fe0699fffc5_R_1_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[0];
float _Split_1b9ffeef96544725af034fe0699fffc5_G_2_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[1];
float _Split_1b9ffeef96544725af034fe0699fffc5_B_3_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[2];
float _Split_1b9ffeef96544725af034fe0699fffc5_A_4_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[3];
float2 _Vector2_f4e0efdb2d6c4bd280661b52bf21530a_Out_0_Vector2 = float2(_Split_1b9ffeef96544725af034fe0699fffc5_R_1_Float, _Split_1b9ffeef96544725af034fe0699fffc5_G_2_Float);
float2 _Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2;
Unity_Branch_float2(_Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean, _Vector2_f4e0efdb2d6c4bd280661b52bf21530a_Out_0_Vector2, float2(0, 0), _Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2);
float2 _Property_02b1275544464aa081b810145f8d9590_Out_0_Vector2 = _Offset;
float2 _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2;
Unity_Add_float2(_Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2, _Property_02b1275544464aa081b810145f8d9590_Out_0_Vector2, _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2);
float2 _TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2;
Unity_TilingAndOffset_float(_TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2, float2 (1, 1), _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2, _TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2);
float4 _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.tex, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.samplerstate, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2) );
if (_Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_R_4_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.r;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_G_5_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.g;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_B_6_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.b;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_A_7_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.a;
UnityTexture2D _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_SubmaskTex, sampler_SubmaskTex, _SubmaskTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_378014711c614e6ba1a5b59df6bf6657_Out_0_Float = _SubmaskRot;
float2 _Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_378014711c614e6ba1a5b59df6bf6657_Out_0_Float, _Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2);
float2 _Property_836b556b993247a998702deac2e7c531_Out_0_Vector2 = _SubmaskScroll;
float2 _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_836b556b993247a998702deac2e7c531_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2);
float2 _TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2, float2 (1, 1), _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2, _TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2);
float2 _Property_1ea177c0f63942b88e51f81212bc5bb6_Out_0_Vector2 = _SubmaskOffset;
float2 _Vector2_cb72f534165e4b70b2b89d8954e2ec05_Out_0_Vector2 = float2(_Split_1b9ffeef96544725af034fe0699fffc5_B_3_Float, _Split_1b9ffeef96544725af034fe0699fffc5_A_4_Float);
float2 _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2;
Unity_Branch_float2(_Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean, _Vector2_cb72f534165e4b70b2b89d8954e2ec05_Out_0_Vector2, float2(0, 0), _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2);
float2 _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2;
Unity_Add_float2(_Property_1ea177c0f63942b88e51f81212bc5bb6_Out_0_Vector2, _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2, _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2);
float2 _TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2;
Unity_TilingAndOffset_float(_TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2, float2 (1, 1), _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2, _TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2);
float4 _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.tex, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.samplerstate, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2) );
if (_Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_R_4_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.r;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_G_5_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.g;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_B_6_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.b;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_A_7_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.a;
float4 _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4;
Unity_Multiply_float4_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4);
float4 _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4;
Unity_Add_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4);
float4 _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4;
Unity_Subtract_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4);
#if defined(_BLENDBETWEENMASK_MULTIPLY)
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4;
#elif defined(_BLENDBETWEENMASK_ADD)
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4;
#else
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4;
#endif
float4 _Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4;
Unity_Saturate_float4(_BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4, _Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4);
float _Property_7423ef7feb044b2687c32b7754590106_Out_0_Float = _MaskPower;
float _Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float;
Unity_Add_float(_Property_7423ef7feb044b2687c32b7754590106_Out_0_Float, float(1), _Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float);
float4 _Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4;
Unity_Power_float4(_Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4, (_Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float.xxxx), _Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4);
float4 _Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4;
Unity_Saturate_float4(_Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4, _Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4);
UnityTexture2D _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D = UnityBuildTexture2DStructInternal(Texture2D_3df04dddeab4420c8fa2aaeef72bcb87, samplerTexture2D_3df04dddeab4420c8fa2aaeef72bcb87, Texture2D_3df04dddeab4420c8fa2aaeef72bcb87_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float2 _Property_7f5e82079e1e49bea5f5356fdf062f04_Out_0_Vector2 = _Scroll;
float2 _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_7f5e82079e1e49bea5f5356fdf062f04_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2);
float2 _TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2;
Unity_TilingAndOffset_float(IN.uv0.xy, float2 (1, 1), _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2, _TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2);
float _Property_dd88f0652b1448bd8b052955022cc986_Out_0_Float = _MainTexRotation;
float2 _Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2;
Unity_Rotate_Degrees_float(_TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2, float2 (0.5, 0.5), _Property_dd88f0652b1448bd8b052955022cc986_Out_0_Float, _Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2);
float2 _Property_44f61f7ccb41402796dfc20f9c35e89e_Out_0_Vector2 = _MainTexTiling;
float2 _Property_ac4592a5cc424fb98f7b8da25a7b6f20_Out_0_Vector2 = _MainTexOffset;
float2 _TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2, _Property_44f61f7ccb41402796dfc20f9c35e89e_Out_0_Vector2, _Property_ac4592a5cc424fb98f7b8da25a7b6f20_Out_0_Vector2, _TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2);
float4 _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.tex, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.samplerstate, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2) );
if (_Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_R_4_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.r;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_G_5_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.g;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_B_6_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.b;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_A_7_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.a;
float4 _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4;
Unity_Multiply_float4_float4(_Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4, _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4, _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4);
float _Split_653e4b7cde284a78b94cf0079077ca09_R_1_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[0];
float _Split_653e4b7cde284a78b94cf0079077ca09_G_2_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[1];
float _Split_653e4b7cde284a78b94cf0079077ca09_B_3_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[2];
float _Split_653e4b7cde284a78b94cf0079077ca09_A_4_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[3];
float _Property_69f24095e2334d82986d6b05968d2ef7_Out_0_Float = _Toonstep;
float _Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float;
Unity_Posterize_float(_Split_653e4b7cde284a78b94cf0079077ca09_R_1_Float, _Property_69f24095e2334d82986d6b05968d2ef7_Out_0_Float, _Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float);
float4 _Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4;
Unity_Branch_float4(_Property_c377ab22cf2f48c8abf31b2672a1acc4_Out_0_Boolean, (_Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float.xxxx), _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4, _Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4);
float4 _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4;
Unity_Saturate_float4(_Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4, _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4);
float4 _Multiply_11ba66f672494745b5820645df80ab37_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4, _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4, _Multiply_11ba66f672494745b5820645df80ab37_Out_2_Vector4);
float3 _ColorspaceConversion_3e1efa90572a477a8a1db74ace41d826_Out_1_Vector3;
Unity_ColorspaceConversion_Linear_RGB_float((_Multiply_11ba66f672494745b5820645df80ab37_Out_2_Vector4.xyz), _ColorspaceConversion_3e1efa90572a477a8a1db74ace41d826_Out_1_Vector3);
float3 _Branch_7612f020176344949b3b18d30aa1e7aa_Out_3_Vector3;
Unity_Branch_float3(Boolean_675cbb4c03e34d9995b41ee5774a70cf, _ColorspaceConversion_3e1efa90572a477a8a1db74ace41d826_Out_1_Vector3, (_Multiply_11ba66f672494745b5820645df80ab37_Out_2_Vector4.xyz), _Branch_7612f020176344949b3b18d30aa1e7aa_Out_3_Vector3);
float _Property_735ccd0803a746a6bb004c6843003754_Out_0_Float = _Emission;
float _Add_657009aa91984cb5a67f7a3cd3e3d3be_Out_2_Float;
Unity_Add_float(_Property_735ccd0803a746a6bb004c6843003754_Out_0_Float, float(1), _Add_657009aa91984cb5a67f7a3cd3e3d3be_Out_2_Float);
float3 _Multiply_f315a0d4a350460cac800d610e97f940_Out_2_Vector3;
Unity_Multiply_float3_float3(_Branch_7612f020176344949b3b18d30aa1e7aa_Out_3_Vector3, (_Add_657009aa91984cb5a67f7a3cd3e3d3be_Out_2_Float.xxx), _Multiply_f315a0d4a350460cac800d610e97f940_Out_2_Vector3);
float _Property_4b0c67c7105f4f0e83e12e082532a857_Out_0_Boolean = _Use_Gradient_Mask;
float _Property_5f65b13c50194581b82fcadceb6d56c1_Out_0_Float = _DissolveStr;
float _Property_8a8b8fa7eb644e639f11fcd4fb4ed084_Out_0_Boolean = _Use_Dissolve_Tex;
float _Property_30c9ef22356f487b846873e7de53ae2b_Out_0_Boolean = _Dissolve_Tex_Oneminus;
UnityTexture2D _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_DissolveTex, sampler_DissolveTex, _DissolveTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_19e97d6d8b6749a8a1b96eccfa2d0759_Out_0_Float = _DissovleTexRot;
float2 _Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_19e97d6d8b6749a8a1b96eccfa2d0759_Out_0_Float, _Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2);
float2 _Property_3a64af798e3b4e4ca408f03fc819cecd_Out_0_Vector2 = _Dissolve_Tiling;
float2 _Property_47120f0871f147faa98c3721be37e752_Out_0_Vector2 = _Dissolve_Scroll;
float2 _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2;
Unity_Multiply_float2_float2((IN.TimeParameters.x.xx), _Property_47120f0871f147faa98c3721be37e752_Out_0_Vector2, _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2);
float2 _TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2, _Property_3a64af798e3b4e4ca408f03fc819cecd_Out_0_Vector2, _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2, _TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2);
float4 _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.tex, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.samplerstate, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2) );
if (_Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_R_4_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.r;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_G_5_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.g;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_B_6_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.b;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_A_7_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.a;
float4 _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4;
Unity_OneMinus_float4(_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4);
float4 _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4;
Unity_Branch_float4(_Property_30c9ef22356f487b846873e7de53ae2b_Out_0_Boolean, _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4, _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4);
float _Property_f99515c608734f36846c4e926e9306af_Out_0_Float = _Simple_Noise_Scale;
float _SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float;
Unity_SimpleNoise_LegacySine_float(_TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2, _Property_f99515c608734f36846c4e926e9306af_Out_0_Float, _SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float);
float4 _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4;
Unity_Branch_float4(_Property_8a8b8fa7eb644e639f11fcd4fb4ed084_Out_0_Boolean, _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4, (_SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float.xxxx), _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4);
float4 _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4;
Unity_Multiply_float4_float4((_Property_5f65b13c50194581b82fcadceb6d56c1_Out_0_Float.xxxx), _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4, _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4);
float _Property_ab2f79898b7e4d1c80725a69010751cd_Out_0_Boolean = _OneMinus;
UnityTexture2D _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_GradientTex, sampler_GradientTex, _GradientTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_f7fc5ac30ced494baa7f02e22d333281_Out_0_Float = _Rotation;
float2 _Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_f7fc5ac30ced494baa7f02e22d333281_Out_0_Float, _Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2);
float2 _Property_fb375985bd0c4fb7ba567320235aabd1_Out_0_Vector2 = _Gradient_tiling;
float2 _Property_52e37ebec4b749e8a130a3cf927fbe97_Out_0_Vector2 = _Gradient_Offset;
float2 _TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2, _Property_fb375985bd0c4fb7ba567320235aabd1_Out_0_Vector2, _Property_52e37ebec4b749e8a130a3cf927fbe97_Out_0_Vector2, _TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2);
float4 _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.tex, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.samplerstate, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2) );
if (_Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_R_4_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.r;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_G_5_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.g;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_B_6_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.b;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_A_7_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.a;
float4 _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4;
Unity_OneMinus_float4(_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4);
float4 _Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4;
Unity_Branch_float4(_Property_ab2f79898b7e4d1c80725a69010751cd_Out_0_Boolean, _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4, _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4);
float _Property_9fba70ce4dc9465a81f0e5d4ec154bd9_Out_0_Float = _GradientMaskPower;
float _Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float;
Unity_Add_float(_Property_9fba70ce4dc9465a81f0e5d4ec154bd9_Out_0_Float, float(1), _Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float);
float4 _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4;
Unity_Power_float4(_Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4, (_Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float.xxxx), _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4);
float4 _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4;
Unity_Multiply_float4_float4(_Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4, _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4, _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4);
float4 _Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4;
Unity_Branch_float4(_Property_4b0c67c7105f4f0e83e12e082532a857_Out_0_Boolean, _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4, _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4, _Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4);
float4 _Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4;
Unity_Remap_float4(_Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4, float2 (0, 1), float2 (0.2, 0.9), _Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4);
float _Property_bea78371b0af460686de3fef26bf3909_Out_0_Float = _EdgeWidth;
float4 _Subtract_f03cad6d9be04fbe886454e776e358f3_Out_2_Vector4;
Unity_Subtract_float4(_Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4, (_Property_bea78371b0af460686de3fef26bf3909_Out_0_Float.xxxx), _Subtract_f03cad6d9be04fbe886454e776e358f3_Out_2_Vector4);
float4 _Saturate_730a8651455c49f1a2ffef43527f3166_Out_1_Vector4;
Unity_Saturate_float4(_Subtract_f03cad6d9be04fbe886454e776e358f3_Out_2_Vector4, _Saturate_730a8651455c49f1a2ffef43527f3166_Out_1_Vector4);
float _Property_8c09dd5e25c243a2bb85094a1882ff8a_Out_0_Float = _Dissolve_Falloff;
float _Split_b3c01ec7b87b479899d21e41a78e7b89_R_1_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[0];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_G_2_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[1];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_B_3_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[2];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[3];
float _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float;
Unity_OneMinus_float(_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float, _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float);
Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float _DissolveFunction_f2e25459dd4b4191a2560d4dec69ea4d;
float _DissolveFunction_f2e25459dd4b4191a2560d4dec69ea4d_Out_1_Float;
SG_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float((_Saturate_730a8651455c49f1a2ffef43527f3166_Out_1_Vector4).x, _Property_8c09dd5e25c243a2bb85094a1882ff8a_Out_0_Float, _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float, _DissolveFunction_f2e25459dd4b4191a2560d4dec69ea4d, _DissolveFunction_f2e25459dd4b4191a2560d4dec69ea4d_Out_1_Float);
#if defined(_ALPHA_USEALPHAFADE)
float _Alpha_44b99eb84dd14e90b29479735ce12a2f_Out_0_Float = float(1);
#elif defined(_ALPHA_USEDISSOLVE)
float _Alpha_44b99eb84dd14e90b29479735ce12a2f_Out_0_Float = _DissolveFunction_f2e25459dd4b4191a2560d4dec69ea4d_Out_1_Float;
#else
float _Alpha_44b99eb84dd14e90b29479735ce12a2f_Out_0_Float = _DissolveFunction_f2e25459dd4b4191a2560d4dec69ea4d_Out_1_Float;
#endif
float3 _Multiply_b81e78107c1348568e2ca460ecfa1bf5_Out_2_Vector3;
Unity_Multiply_float3_float3(_Multiply_f315a0d4a350460cac800d610e97f940_Out_2_Vector3, (_Alpha_44b99eb84dd14e90b29479735ce12a2f_Out_0_Float.xxx), _Multiply_b81e78107c1348568e2ca460ecfa1bf5_Out_2_Vector3);
Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839;
float _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float;
SG_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float((_Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4).x, _Property_8c09dd5e25c243a2bb85094a1882ff8a_Out_0_Float, _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float, _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839, _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float);
float _Subtract_cde39acec3bd42bd9fd515093f563668_Out_2_Float;
Unity_Subtract_float(_DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float, _DissolveFunction_f2e25459dd4b4191a2560d4dec69ea4d_Out_1_Float, _Subtract_cde39acec3bd42bd9fd515093f563668_Out_2_Float);
float4 _Property_9e95c279011f4df8936fd5af6c6fbabd_Out_0_Vector4 = IsGammaSpace() ? LinearToSRGB(_EdgeCol) : _EdgeCol;
float4 _Multiply_c9fb8d409f774482a7fa55430ceeb0b3_Out_2_Vector4;
Unity_Multiply_float4_float4((_Subtract_cde39acec3bd42bd9fd515093f563668_Out_2_Float.xxxx), _Property_9e95c279011f4df8936fd5af6c6fbabd_Out_0_Vector4, _Multiply_c9fb8d409f774482a7fa55430ceeb0b3_Out_2_Vector4);
#if defined(_ALPHA_USEALPHAFADE)
float4 _Alpha_0750097e4b8d4a74b3cf79f11fd5e4c9_Out_0_Vector4 = float4(0, 0, 0, 0);
#elif defined(_ALPHA_USEDISSOLVE)
float4 _Alpha_0750097e4b8d4a74b3cf79f11fd5e4c9_Out_0_Vector4 = _Multiply_c9fb8d409f774482a7fa55430ceeb0b3_Out_2_Vector4;
#else
float4 _Alpha_0750097e4b8d4a74b3cf79f11fd5e4c9_Out_0_Vector4 = _Multiply_c9fb8d409f774482a7fa55430ceeb0b3_Out_2_Vector4;
#endif
float3 _Add_d1a4a928fa4c41cab002baeea611cd11_Out_2_Vector3;
Unity_Add_float3(_Multiply_b81e78107c1348568e2ca460ecfa1bf5_Out_2_Vector3, (_Alpha_0750097e4b8d4a74b3cf79f11fd5e4c9_Out_0_Vector4.xyz), _Add_d1a4a928fa4c41cab002baeea611cd11_Out_2_Vector3);
float _Property_74bea09b6c0a4e5586f5e2d00e200623_Out_0_Boolean = _UseSoftParticle;
float _Property_61904ec801494966be93ba27127fce7e_Out_0_Float = _SoftParticlePow;
float _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float;
Unity_SceneDepth_Linear01_float(float4(IN.NDCPosition.xy, 0, 0), _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float);
float _Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float;
Unity_Multiply_float_float(_ProjectionParams.z, _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float, _Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float);
float4 _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4 = IN.ScreenPosition;
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_R_1_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[0];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_G_2_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[1];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_B_3_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[2];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_A_4_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[3];
float _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float;
Unity_Subtract_float(_Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float, _Split_f77cd0d2d4f64678b52b7adc02d420b0_A_4_Float, _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float);
float _Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float;
Unity_Multiply_float_float(_Property_61904ec801494966be93ba27127fce7e_Out_0_Float, _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float, _Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float);
float _Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float;
Unity_Saturate_float(_Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float, _Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float);
float _Property_98dc79c8e12a428eaf567711ed6f86f7_Out_0_Boolean = _Use_Gradient_Mask;
float _Property_a7554ab79dc8436ba68dfdd6f54cad7f_Out_0_Boolean = _UseAlphaChannel;
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_R_1_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[0];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_G_2_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[1];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_B_3_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[2];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_A_4_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[3];
float4 _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4;
Unity_Branch_float4(_Property_a7554ab79dc8436ba68dfdd6f54cad7f_Out_0_Boolean, (_Split_e63cbbf3368745b49b3db5ebfefabbeb_A_4_Float.xxxx), _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4, _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4);
float4 _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4, _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4);
float4 _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4;
Unity_Multiply_float4_float4((_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float.xxxx), _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4, _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4);
float4 _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4;
Unity_Multiply_float4_float4((_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float.xxxx), _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4);
float4 _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4;
Unity_Branch_float4(_Property_98dc79c8e12a428eaf567711ed6f86f7_Out_0_Boolean, _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4, _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4, _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4);
float4 _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, (_DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float.xxxx), _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4);
float4 _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4, _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4, _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4);
#if defined(_ALPHA_USEALPHAFADE)
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4;
#elif defined(_ALPHA_USEDISSOLVE)
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4;
#else
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4;
#endif
float4 _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4;
Unity_Multiply_float4_float4((_Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float.xxxx), _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4, _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4);
float4 _Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4;
Unity_Branch_float4(_Property_74bea09b6c0a4e5586f5e2d00e200623_Out_0_Boolean, _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4, _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4, _Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4);
float _Property_0485d8daa98d40448b661182c4136d83_Out_0_Float = _Opacity;
float4 _Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4, (_Property_0485d8daa98d40448b661182c4136d83_Out_0_Float.xxxx), _Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4);
float4 _Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4;
Unity_Saturate_float4(_Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4, _Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4);
surface.BaseColor = _Add_d1a4a928fa4c41cab002baeea611cd11_Out_2_Vector3;
surface.Alpha = (_Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4).x;
surface.AlphaClipThreshold = float(0);
surface.BaseColor = VfxGraphicRGB(surface.BaseColor);
return surface;
}

// --------------------------------------------------
// Build Graph Inputs
#ifdef HAVE_VFX_MODIFICATION
#define VFX_SRP_ATTRIBUTES Attributes
#define VFX_SRP_VARYINGS Varyings
#define VFX_SRP_SURFACE_INPUTS SurfaceDescriptionInputs
#endif
VertexDescriptionInputs BuildVertexDescriptionInputs(Attributes input)
{
    VertexDescriptionInputs output;
    ZERO_INITIALIZE(VertexDescriptionInputs, output);

    output.ObjectSpaceNormal =                          input.normalOS;
    output.ObjectSpaceTangent =                         input.tangentOS.xyz;
    output.ObjectSpacePosition =                        input.positionOS;
#if UNITY_ANY_INSTANCING_ENABLED
#else // TODO: XR support for procedural instancing because in this case UNITY_ANY_INSTANCING_ENABLED is not defined and instanceID is incorrect.
#endif

    return output;
}
SurfaceDescriptionInputs BuildSurfaceDescriptionInputs(Varyings input)
{
    SurfaceDescriptionInputs output;
    ZERO_INITIALIZE(SurfaceDescriptionInputs, output);

#ifdef HAVE_VFX_MODIFICATION
#if VFX_USE_GRAPH_VALUES
    uint instanceActiveIndex = asuint(UNITY_ACCESS_INSTANCED_PROP(PerInstance, _InstanceActiveIndex));
    /* WARNING: $splice Could not find named fragment 'VFXLoadGraphValues' */
#endif
    /* WARNING: $splice Could not find named fragment 'VFXSetFragInputs' */

#endif

    





    output.WorldSpacePosition = input.positionWS;
    output.ScreenPosition = ComputeScreenPos(TransformWorldToHClip(input.positionWS), _ProjectionParams.x);

    #if UNITY_UV_STARTS_AT_TOP
    output.PixelPosition = float2(input.positionCS.x, (_ProjectionParams.x < 0) ? (_ScaledScreenParams.y - input.positionCS.y) : input.positionCS.y);
    #else
    output.PixelPosition = float2(input.positionCS.x, (_ProjectionParams.x > 0) ? (_ScaledScreenParams.y - input.positionCS.y) : input.positionCS.y);
    #endif

    output.NDCPosition = output.PixelPosition.xy / _ScaledScreenParams.xy;
    output.NDCPosition.y = 1.0f - output.NDCPosition.y;

    output.uv0 = input.texCoord0;
    output.uv1 = input.texCoord1;
    output.uv2 = input.texCoord2;
    output.VertexColor = input.color;
#if UNITY_ANY_INSTANCING_ENABLED
#else // TODO: XR support for procedural instancing because in this case UNITY_ANY_INSTANCING_ENABLED is not defined and instanceID is incorrect.
#endif
    output.TimeParameters = _TimeParameters.xyz; // This is mainly for LW as HD overwrite this value
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
#define BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN output.FaceSign =                    IS_FRONT_VFACE(input.cullFace, true, false);
#else
#define BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN
#endif
#undef BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN

        return output;
}

// --------------------------------------------------
// Main

#include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/Varyings.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/SelectionPickingPass.hlsl"

// --------------------------------------------------
// Visual Effect Vertex Invocations
#ifdef HAVE_VFX_MODIFICATION
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/VisualEffectVertex.hlsl"
#endif

ENDHLSL
}
}
SubShader
{
Tags
{
// RenderPipeline: <None>
"RenderType"="Transparent"
"BuiltInMaterialType" = "Unlit"
"Queue"="Transparent"
// DisableBatching: <None>
"ShaderGraphShader"="true"
"ShaderGraphTargetId"="BuiltInUnlitSubTarget"
}
Pass
{
    Name "Pass"
    Tags
    {
        "LightMode" = "ForwardBase"
    }

// Render State
Cull Off
Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
ZTest LEqual
ZWrite Off
ColorMask RGB

// Debug
// <None>

// --------------------------------------------------
// Pass

HLSLPROGRAM

// Pragmas
#pragma target 3.0
#pragma multi_compile_instancing
#pragma multi_compile_fog
#pragma multi_compile_fwdbase
#pragma vertex vert
#pragma fragment frag

// Keywords
// PassKeywords: <None>
#pragma shader_feature_local _ALPHA_USEALPHAFADE _ALPHA_USEDISSOLVE _ALPHA_USEBOTH
#pragma shader_feature_local _BLENDBETWEENMASK_MULTIPLY _BLENDBETWEENMASK_ADD _BLENDBETWEENMASK_SUBTRACT

#if defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_0
#elif defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_1
#elif defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_SUBTRACT)
#define KEYWORD_PERMUTATION_2
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_3
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_4
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_SUBTRACT)
#define KEYWORD_PERMUTATION_5
#elif defined(_ALPHA_USEBOTH) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_6
#elif defined(_ALPHA_USEBOTH) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_7
#else
#define KEYWORD_PERMUTATION_8
#endif


// Defines
#define ATTRIBUTES_NEED_NORMAL
#define ATTRIBUTES_NEED_TANGENT
#define ATTRIBUTES_NEED_TEXCOORD0
#define ATTRIBUTES_NEED_TEXCOORD1
#define ATTRIBUTES_NEED_TEXCOORD2
#define ATTRIBUTES_NEED_COLOR
#define VARYINGS_NEED_POSITION_WS
#define VARYINGS_NEED_TEXCOORD0
#define VARYINGS_NEED_TEXCOORD1
#define VARYINGS_NEED_TEXCOORD2
#define VARYINGS_NEED_COLOR
#define FEATURES_GRAPH_VERTEX
/* WARNING: $splice Could not find named fragment 'PassInstancing' */
#define SHADERPASS SHADERPASS_UNLIT
#define BUILTIN_TARGET_API 1
#define _BUILTIN_SURFACE_TYPE_TRANSPARENT 1
#define _BUILTIN_AlphaClip 1
#define _BUILTIN_ALPHATEST_ON 1
#define REQUIRE_DEPTH_TEXTURE
#ifdef _BUILTIN_SURFACE_TYPE_TRANSPARENT
#define _SURFACE_TYPE_TRANSPARENT _BUILTIN_SURFACE_TYPE_TRANSPARENT
#endif
#ifdef _BUILTIN_ALPHATEST_ON
#define _ALPHATEST_ON _BUILTIN_ALPHATEST_ON
#endif
#ifdef _BUILTIN_AlphaClip
#define _AlphaClip _BUILTIN_AlphaClip
#endif
#ifdef _BUILTIN_ALPHAPREMULTIPLY_ON
#define _ALPHAPREMULTIPLY_ON _BUILTIN_ALPHAPREMULTIPLY_ON
#endif


// custom interpolator pre-include
/* WARNING: $splice Could not find named fragment 'sgci_CustomInterpolatorPreInclude' */

// Includes
#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/ShaderLibrary/Shim/Shims.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Texture.hlsl"
#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/Editor/ShaderGraph/Includes/LegacySurfaceVertex.hlsl"
#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/ShaderLibrary/ShaderGraphFunctions.hlsl"

// --------------------------------------------------
// Structs and Packing

// custom interpolators pre packing
/* WARNING: $splice Could not find named fragment 'CustomInterpolatorPrePacking' */

struct Attributes
{
 float3 positionOS : POSITION;
 float3 normalOS : NORMAL;
 float4 tangentOS : TANGENT;
 float4 uv0 : TEXCOORD0;
 float4 uv1 : TEXCOORD1;
 float4 uv2 : TEXCOORD2;
 float4 color : COLOR;
#if UNITY_ANY_INSTANCING_ENABLED || defined(ATTRIBUTES_NEED_INSTANCEID)
 uint instanceID : INSTANCEID_SEMANTIC;
#endif
};
struct Varyings
{
 float4 positionCS : SV_POSITION;
 float3 positionWS;
 float4 texCoord0;
 float4 texCoord1;
 float4 texCoord2;
 float4 color;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
 uint instanceID : CUSTOM_INSTANCE_ID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
 uint stereoTargetEyeIndexAsBlendIdx0 : BLENDINDICES0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
 uint stereoTargetEyeIndexAsRTArrayIdx : SV_RenderTargetArrayIndex;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
 FRONT_FACE_TYPE cullFace : FRONT_FACE_SEMANTIC;
#endif
};
struct SurfaceDescriptionInputs
{
 float3 WorldSpacePosition;
 float4 ScreenPosition;
 float2 NDCPosition;
 float2 PixelPosition;
 float4 uv0;
 float4 uv1;
 float4 uv2;
 float4 VertexColor;
 float3 TimeParameters;
};
struct VertexDescriptionInputs
{
 float3 ObjectSpaceNormal;
 float3 ObjectSpaceTangent;
 float3 ObjectSpacePosition;
};
struct PackedVaryings
{
 float4 positionCS : SV_POSITION;
 float4 texCoord0 : INTERP0;
 float4 texCoord1 : INTERP1;
 float4 texCoord2 : INTERP2;
 float4 color : INTERP3;
 float3 positionWS : INTERP4;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
 uint instanceID : CUSTOM_INSTANCE_ID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
 uint stereoTargetEyeIndexAsBlendIdx0 : BLENDINDICES0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
 uint stereoTargetEyeIndexAsRTArrayIdx : SV_RenderTargetArrayIndex;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
 FRONT_FACE_TYPE cullFace : FRONT_FACE_SEMANTIC;
#endif
};

PackedVaryings PackVaryings (Varyings input)
{
PackedVaryings output;
ZERO_INITIALIZE(PackedVaryings, output);
output.positionCS = input.positionCS;
output.texCoord0.xyzw = input.texCoord0;
output.texCoord1.xyzw = input.texCoord1;
output.texCoord2.xyzw = input.texCoord2;
output.color.xyzw = input.color;
output.positionWS.xyz = input.positionWS;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
output.instanceID = input.instanceID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
output.stereoTargetEyeIndexAsBlendIdx0 = input.stereoTargetEyeIndexAsBlendIdx0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
output.stereoTargetEyeIndexAsRTArrayIdx = input.stereoTargetEyeIndexAsRTArrayIdx;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
output.cullFace = input.cullFace;
#endif
return output;
}

Varyings UnpackVaryings (PackedVaryings input)
{
Varyings output;
output.positionCS = input.positionCS;
output.texCoord0 = input.texCoord0.xyzw;
output.texCoord1 = input.texCoord1.xyzw;
output.texCoord2 = input.texCoord2.xyzw;
output.color = input.color.xyzw;
output.positionWS = input.positionWS.xyz;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
output.instanceID = input.instanceID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
output.stereoTargetEyeIndexAsBlendIdx0 = input.stereoTargetEyeIndexAsBlendIdx0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
output.stereoTargetEyeIndexAsRTArrayIdx = input.stereoTargetEyeIndexAsRTArrayIdx;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
output.cullFace = input.cullFace;
#endif
return output;
}


// --------------------------------------------------
// Graph

// Graph Properties
CBUFFER_START(UnityPerMaterial)
float4 Texture2D_3df04dddeab4420c8fa2aaeef72bcb87_TexelSize;
float _Emission;
float2 _MainTexTiling;
float2 _SubmaskScroll;
float _Dissolve_Falloff;
float2 _SubmaskOffset;
float4 _DissolveTex_TexelSize;
float2 _Dissolve_Scroll;
float2 _Dissolve_Tiling;
float _Use_Gradient_Mask;
float4 _GradientTex_TexelSize;
float2 _Gradient_Offset;
float2 _Gradient_tiling;
float _Rotation;
float _Use_Dissolve_Tex;
float _Simple_Noise_Scale;
float2 _Scroll;
float4 _MaskTex_TexelSize;
float2 _Offset;
float _OneMinus;
float _MainTexRotation;
float _Dissolve_Tex_Oneminus;
float2 _MainTexOffset;
float _MaskTexRot;
float _UseCustomdata_Color;
float _GradientMaskPower;
float _MaskPower;
float _Opacity;
float _UseSoftParticle;
float _SoftParticlePow;
float _DissovleTexRot;
float _DissolveStr;
float _Toon;
float _Toonstep;
float2 _MaskScroll;
float4 _SubmaskTex_TexelSize;
float _SubmaskRot;
float _UseCustomdataOffset;
float _EdgeWidth;
float4 _EdgeCol;
float _UseAlphaChannel;
       float4 _VfxStyleTint;
    float _VfxStyleBrightness, _VfxStyleSaturation, _VfxStyleStrength, _VfxBands;
    float _VfxEdgeThreshold, _VfxEdgeSoftness, _VfxGlow, _VfxRingWidth, _VfxPulse;
CBUFFER_END
#include "Assets/09.VisualEffects/Styling/Shaders/VfxGraphic.hlsl"


// Object and Global properties
SAMPLER(SamplerState_Linear_Repeat);
TEXTURE2D(Texture2D_3df04dddeab4420c8fa2aaeef72bcb87);
SAMPLER(samplerTexture2D_3df04dddeab4420c8fa2aaeef72bcb87);
TEXTURE2D(_DissolveTex);
SAMPLER(sampler_DissolveTex);
TEXTURE2D(_GradientTex);
SAMPLER(sampler_GradientTex);
TEXTURE2D(_MaskTex);
SAMPLER(sampler_MaskTex);
TEXTURE2D(_SubmaskTex);
SAMPLER(sampler_SubmaskTex);

// -- Property used by ScenePickingPass
#ifdef SCENEPICKINGPASS
float4 _SelectionID;
#endif

// -- Properties used by SceneSelectionPass
#ifdef SCENESELECTIONPASS
int _ObjectId;
int _PassValue;
#endif

// Graph Includes
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Hashes.hlsl"

// Graph Functions

void Unity_Branch_float4(float Predicate, float4 True, float4 False, out float4 Out)
{
    Out = Predicate ? True : False;
}

void Unity_Rotate_Degrees_float(float2 UV, float2 Center, float Rotation, out float2 Out)
{
    Rotation = Rotation * (3.1415926f/180.0f);
    UV -= Center;
    float s, c;
    sincos(Rotation, s, c);
    float3 r3 = float3(-s, c, s);
    float2 r1;
    r1.y = dot(UV, r3.xy);
    r1.x = dot(UV, r3.yz);
    Out = r1 + Center;
}

void Unity_Multiply_float2_float2(float2 A, float2 B, out float2 Out)
{
Out = A * B;
}

void Unity_TilingAndOffset_float(float2 UV, float2 Tiling, float2 Offset, out float2 Out)
{
    Out = UV * Tiling + Offset;
}

void Unity_Branch_float2(float Predicate, float2 True, float2 False, out float2 Out)
{
    Out = Predicate ? True : False;
}

void Unity_Add_float2(float2 A, float2 B, out float2 Out)
{
    Out = A + B;
}

void Unity_Multiply_float4_float4(float4 A, float4 B, out float4 Out)
{
Out = A * B;
}

void Unity_Add_float4(float4 A, float4 B, out float4 Out)
{
    Out = A + B;
}

void Unity_Subtract_float4(float4 A, float4 B, out float4 Out)
{
    Out = A - B;
}

void Unity_Saturate_float4(float4 In, out float4 Out)
{
    Out = saturate(In);
}

void Unity_Add_float(float A, float B, out float Out)
{
    Out = A + B;
}

void Unity_Power_float4(float4 A, float4 B, out float4 Out)
{
    Out = pow(A, B);
}

void Unity_Posterize_float(float In, float Steps, out float Out)
{
    Out = floor(In * Steps) / Steps;
}

void Unity_ColorspaceConversion_Linear_RGB_float(float3 In, out float3 Out)
{
    float3 sRGBLo = In * 12.92;
    float3 sRGBHi = (pow(max(abs(In), 1.192092896e-07), float3(1.0 / 2.4, 1.0 / 2.4, 1.0 / 2.4)) * 1.055) - 0.055;
    Out = float3(In <= 0.0031308) ? sRGBLo : sRGBHi;
}

void Unity_Branch_float3(float Predicate, float3 True, float3 False, out float3 Out)
{
    Out = Predicate ? True : False;
}

void Unity_Multiply_float3_float3(float3 A, float3 B, out float3 Out)
{
Out = A * B;
}

void Unity_OneMinus_float4(float4 In, out float4 Out)
{
    Out = 1 - In;
}

float Unity_SimpleNoise_ValueNoise_LegacySine_float (float2 uv)
{
float2 i = floor(uv);
float2 f = frac(uv);
f = f * f * (3.0 - 2.0 * f);
uv = abs(frac(uv) - 0.5);
float2 c0 = i + float2(0.0, 0.0);
float2 c1 = i + float2(1.0, 0.0);
float2 c2 = i + float2(0.0, 1.0);
float2 c3 = i + float2(1.0, 1.0);
float r0; Hash_LegacySine_2_1_float(c0, r0);
float r1; Hash_LegacySine_2_1_float(c1, r1);
float r2; Hash_LegacySine_2_1_float(c2, r2);
float r3; Hash_LegacySine_2_1_float(c3, r3);
float bottomOfGrid = lerp(r0, r1, f.x);
float topOfGrid = lerp(r2, r3, f.x);
float t = lerp(bottomOfGrid, topOfGrid, f.y);
return t;
}

void Unity_SimpleNoise_LegacySine_float(float2 UV, float Scale, out float Out)
{
float freq, amp;
Out = 0.0f;
freq = pow(2.0, float(0));
amp = pow(0.5, float(3-0));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
freq = pow(2.0, float(1));
amp = pow(0.5, float(3-1));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
freq = pow(2.0, float(2));
amp = pow(0.5, float(3-2));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
}

void Unity_Remap_float4(float4 In, float2 InMinMax, float2 OutMinMax, out float4 Out)
{
    Out = OutMinMax.x + (In - InMinMax.x) * (OutMinMax.y - OutMinMax.x) / (InMinMax.y - InMinMax.x);
}

void Unity_OneMinus_float(float In, out float Out)
{
    Out = 1 - In;
}

void Unity_Subtract_float(float A, float B, out float Out)
{
    Out = A - B;
}

void Unity_Remap_float(float In, float2 InMinMax, float2 OutMinMax, out float Out)
{
    Out = OutMinMax.x + (In - InMinMax.x) * (OutMinMax.y - OutMinMax.x) / (InMinMax.y - InMinMax.x);
}

void Unity_Smoothstep_float(float Edge1, float Edge2, float In, out float Out)
{
    Out = smoothstep(Edge1, Edge2, In);
}

struct Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float
{
};

void SG_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float(float _In, float _Falloff, float _Dissolve_Amount, Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float IN, out float Out_1)
{
float _Property_eeee8a2874344100a20b0b4ea6f4baf7_Out_0_Float = _Dissolve_Amount;
float _Property_717f2d0a8b7548eba2a5c2d0682014a1_Out_0_Float = _Falloff;
float _Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float;
Unity_Subtract_float(float(0), _Property_717f2d0a8b7548eba2a5c2d0682014a1_Out_0_Float, _Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float);
float2 _Vector2_c594585d26104f1ebe2f74b30c3ddb15_Out_0_Vector2 = float2(_Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float, float(1));
float _Remap_b80cca194eed47779f695ee884a85873_Out_3_Float;
Unity_Remap_float(_Property_eeee8a2874344100a20b0b4ea6f4baf7_Out_0_Float, float2 (0, 1), _Vector2_c594585d26104f1ebe2f74b30c3ddb15_Out_0_Vector2, _Remap_b80cca194eed47779f695ee884a85873_Out_3_Float);
float _Property_5b830bd97ed34d2e88f77a80085ac278_Out_0_Float = _Falloff;
float _Add_482a802368b0454faa11641076ab77d1_Out_2_Float;
Unity_Add_float(_Remap_b80cca194eed47779f695ee884a85873_Out_3_Float, _Property_5b830bd97ed34d2e88f77a80085ac278_Out_0_Float, _Add_482a802368b0454faa11641076ab77d1_Out_2_Float);
float _Property_e26c36e394fc4b46b5ea2114eb5a6ec7_Out_0_Float = _In;
float _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float;
Unity_Smoothstep_float(_Remap_b80cca194eed47779f695ee884a85873_Out_3_Float, _Add_482a802368b0454faa11641076ab77d1_Out_2_Float, _Property_e26c36e394fc4b46b5ea2114eb5a6ec7_Out_0_Float, _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float);
Out_1 = _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float;
}

void Unity_Add_float3(float3 A, float3 B, out float3 Out)
{
    Out = A + B;
}

void Unity_SceneDepth_Linear01_float(float4 UV, out float Out)
{
    Out = Linear01Depth(SHADERGRAPH_SAMPLE_SCENE_DEPTH(UV.xy), _ZBufferParams);
}

void Unity_Multiply_float_float(float A, float B, out float Out)
{
Out = A * B;
}

void Unity_Saturate_float(float In, out float Out)
{
    Out = saturate(In);
}

// Custom interpolators pre vertex
/* WARNING: $splice Could not find named fragment 'CustomInterpolatorPreVertex' */

// Graph Vertex
struct VertexDescription
{
float3 Position;
float3 Normal;
float3 Tangent;
};

VertexDescription VertexDescriptionFunction(VertexDescriptionInputs IN)
{
VertexDescription description = (VertexDescription)0;
description.Position = IN.ObjectSpacePosition;
description.Normal = IN.ObjectSpaceNormal;
description.Tangent = IN.ObjectSpaceTangent;
return description;
}

// Custom interpolators, pre surface
#ifdef FEATURES_GRAPH_VERTEX
Varyings CustomInterpolatorPassThroughFunc(inout Varyings output, VertexDescription input)
{
return output;
}
#define CUSTOMINTERPOLATOR_VARYPASSTHROUGH_FUNC
#endif

// Graph Pixel
struct SurfaceDescription
{
float3 BaseColor;
float Alpha;
float AlphaClipThreshold;
};

SurfaceDescription SurfaceDescriptionFunction(SurfaceDescriptionInputs IN)
{
SurfaceDescription surface = (SurfaceDescription)0;
float Boolean_675cbb4c03e34d9995b41ee5774a70cf = 0;
float _Property_21d826a222d74a1a955da1f10c9ee4dc_Out_0_Boolean = _UseCustomdata_Color;
float4 _UV_002ecb90ef904b5bb2b09e93640a43f0_Out_0_Vector4 = IN.uv1;
float4 _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4;
Unity_Branch_float4(_Property_21d826a222d74a1a955da1f10c9ee4dc_Out_0_Boolean, _UV_002ecb90ef904b5bb2b09e93640a43f0_Out_0_Vector4, IN.VertexColor, _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4);
float _Property_c377ab22cf2f48c8abf31b2672a1acc4_Out_0_Boolean = _Toon;
UnityTexture2D _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_MaskTex, sampler_MaskTex, _MaskTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_d017a47dbf4e47e3aabb8221f86e5f24_Out_0_Float = _MaskTexRot;
float2 _Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_d017a47dbf4e47e3aabb8221f86e5f24_Out_0_Float, _Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2);
float2 _Property_2588eefa81294092a6174b97eda30aa0_Out_0_Vector2 = _MaskScroll;
float2 _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_2588eefa81294092a6174b97eda30aa0_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2);
float2 _TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2, float2 (1, 1), _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2, _TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2);
float _Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean = _UseCustomdataOffset;
float4 _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4 = IN.uv2;
float _Split_1b9ffeef96544725af034fe0699fffc5_R_1_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[0];
float _Split_1b9ffeef96544725af034fe0699fffc5_G_2_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[1];
float _Split_1b9ffeef96544725af034fe0699fffc5_B_3_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[2];
float _Split_1b9ffeef96544725af034fe0699fffc5_A_4_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[3];
float2 _Vector2_f4e0efdb2d6c4bd280661b52bf21530a_Out_0_Vector2 = float2(_Split_1b9ffeef96544725af034fe0699fffc5_R_1_Float, _Split_1b9ffeef96544725af034fe0699fffc5_G_2_Float);
float2 _Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2;
Unity_Branch_float2(_Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean, _Vector2_f4e0efdb2d6c4bd280661b52bf21530a_Out_0_Vector2, float2(0, 0), _Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2);
float2 _Property_02b1275544464aa081b810145f8d9590_Out_0_Vector2 = _Offset;
float2 _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2;
Unity_Add_float2(_Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2, _Property_02b1275544464aa081b810145f8d9590_Out_0_Vector2, _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2);
float2 _TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2;
Unity_TilingAndOffset_float(_TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2, float2 (1, 1), _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2, _TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2);
float4 _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.tex, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.samplerstate, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2) );
if (_Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_R_4_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.r;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_G_5_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.g;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_B_6_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.b;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_A_7_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.a;
UnityTexture2D _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_SubmaskTex, sampler_SubmaskTex, _SubmaskTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_378014711c614e6ba1a5b59df6bf6657_Out_0_Float = _SubmaskRot;
float2 _Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_378014711c614e6ba1a5b59df6bf6657_Out_0_Float, _Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2);
float2 _Property_836b556b993247a998702deac2e7c531_Out_0_Vector2 = _SubmaskScroll;
float2 _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_836b556b993247a998702deac2e7c531_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2);
float2 _TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2, float2 (1, 1), _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2, _TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2);
float2 _Property_1ea177c0f63942b88e51f81212bc5bb6_Out_0_Vector2 = _SubmaskOffset;
float2 _Vector2_cb72f534165e4b70b2b89d8954e2ec05_Out_0_Vector2 = float2(_Split_1b9ffeef96544725af034fe0699fffc5_B_3_Float, _Split_1b9ffeef96544725af034fe0699fffc5_A_4_Float);
float2 _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2;
Unity_Branch_float2(_Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean, _Vector2_cb72f534165e4b70b2b89d8954e2ec05_Out_0_Vector2, float2(0, 0), _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2);
float2 _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2;
Unity_Add_float2(_Property_1ea177c0f63942b88e51f81212bc5bb6_Out_0_Vector2, _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2, _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2);
float2 _TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2;
Unity_TilingAndOffset_float(_TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2, float2 (1, 1), _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2, _TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2);
float4 _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.tex, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.samplerstate, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2) );
if (_Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_R_4_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.r;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_G_5_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.g;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_B_6_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.b;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_A_7_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.a;
float4 _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4;
Unity_Multiply_float4_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4);
float4 _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4;
Unity_Add_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4);
float4 _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4;
Unity_Subtract_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4);
#if defined(_BLENDBETWEENMASK_MULTIPLY)
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4;
#elif defined(_BLENDBETWEENMASK_ADD)
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4;
#else
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4;
#endif
float4 _Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4;
Unity_Saturate_float4(_BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4, _Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4);
float _Property_7423ef7feb044b2687c32b7754590106_Out_0_Float = _MaskPower;
float _Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float;
Unity_Add_float(_Property_7423ef7feb044b2687c32b7754590106_Out_0_Float, float(1), _Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float);
float4 _Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4;
Unity_Power_float4(_Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4, (_Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float.xxxx), _Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4);
float4 _Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4;
Unity_Saturate_float4(_Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4, _Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4);
UnityTexture2D _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D = UnityBuildTexture2DStructInternal(Texture2D_3df04dddeab4420c8fa2aaeef72bcb87, samplerTexture2D_3df04dddeab4420c8fa2aaeef72bcb87, Texture2D_3df04dddeab4420c8fa2aaeef72bcb87_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float2 _Property_7f5e82079e1e49bea5f5356fdf062f04_Out_0_Vector2 = _Scroll;
float2 _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_7f5e82079e1e49bea5f5356fdf062f04_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2);
float2 _TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2;
Unity_TilingAndOffset_float(IN.uv0.xy, float2 (1, 1), _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2, _TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2);
float _Property_dd88f0652b1448bd8b052955022cc986_Out_0_Float = _MainTexRotation;
float2 _Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2;
Unity_Rotate_Degrees_float(_TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2, float2 (0.5, 0.5), _Property_dd88f0652b1448bd8b052955022cc986_Out_0_Float, _Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2);
float2 _Property_44f61f7ccb41402796dfc20f9c35e89e_Out_0_Vector2 = _MainTexTiling;
float2 _Property_ac4592a5cc424fb98f7b8da25a7b6f20_Out_0_Vector2 = _MainTexOffset;
float2 _TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2, _Property_44f61f7ccb41402796dfc20f9c35e89e_Out_0_Vector2, _Property_ac4592a5cc424fb98f7b8da25a7b6f20_Out_0_Vector2, _TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2);
float4 _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.tex, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.samplerstate, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2) );
if (_Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_R_4_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.r;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_G_5_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.g;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_B_6_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.b;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_A_7_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.a;
float4 _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4;
Unity_Multiply_float4_float4(_Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4, _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4, _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4);
float _Split_653e4b7cde284a78b94cf0079077ca09_R_1_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[0];
float _Split_653e4b7cde284a78b94cf0079077ca09_G_2_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[1];
float _Split_653e4b7cde284a78b94cf0079077ca09_B_3_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[2];
float _Split_653e4b7cde284a78b94cf0079077ca09_A_4_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[3];
float _Property_69f24095e2334d82986d6b05968d2ef7_Out_0_Float = _Toonstep;
float _Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float;
Unity_Posterize_float(_Split_653e4b7cde284a78b94cf0079077ca09_R_1_Float, _Property_69f24095e2334d82986d6b05968d2ef7_Out_0_Float, _Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float);
float4 _Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4;
Unity_Branch_float4(_Property_c377ab22cf2f48c8abf31b2672a1acc4_Out_0_Boolean, (_Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float.xxxx), _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4, _Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4);
float4 _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4;
Unity_Saturate_float4(_Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4, _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4);
float4 _Multiply_11ba66f672494745b5820645df80ab37_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4, _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4, _Multiply_11ba66f672494745b5820645df80ab37_Out_2_Vector4);
float3 _ColorspaceConversion_3e1efa90572a477a8a1db74ace41d826_Out_1_Vector3;
Unity_ColorspaceConversion_Linear_RGB_float((_Multiply_11ba66f672494745b5820645df80ab37_Out_2_Vector4.xyz), _ColorspaceConversion_3e1efa90572a477a8a1db74ace41d826_Out_1_Vector3);
float3 _Branch_7612f020176344949b3b18d30aa1e7aa_Out_3_Vector3;
Unity_Branch_float3(Boolean_675cbb4c03e34d9995b41ee5774a70cf, _ColorspaceConversion_3e1efa90572a477a8a1db74ace41d826_Out_1_Vector3, (_Multiply_11ba66f672494745b5820645df80ab37_Out_2_Vector4.xyz), _Branch_7612f020176344949b3b18d30aa1e7aa_Out_3_Vector3);
float _Property_735ccd0803a746a6bb004c6843003754_Out_0_Float = _Emission;
float _Add_657009aa91984cb5a67f7a3cd3e3d3be_Out_2_Float;
Unity_Add_float(_Property_735ccd0803a746a6bb004c6843003754_Out_0_Float, float(1), _Add_657009aa91984cb5a67f7a3cd3e3d3be_Out_2_Float);
float3 _Multiply_f315a0d4a350460cac800d610e97f940_Out_2_Vector3;
Unity_Multiply_float3_float3(_Branch_7612f020176344949b3b18d30aa1e7aa_Out_3_Vector3, (_Add_657009aa91984cb5a67f7a3cd3e3d3be_Out_2_Float.xxx), _Multiply_f315a0d4a350460cac800d610e97f940_Out_2_Vector3);
float _Property_4b0c67c7105f4f0e83e12e082532a857_Out_0_Boolean = _Use_Gradient_Mask;
float _Property_5f65b13c50194581b82fcadceb6d56c1_Out_0_Float = _DissolveStr;
float _Property_8a8b8fa7eb644e639f11fcd4fb4ed084_Out_0_Boolean = _Use_Dissolve_Tex;
float _Property_30c9ef22356f487b846873e7de53ae2b_Out_0_Boolean = _Dissolve_Tex_Oneminus;
UnityTexture2D _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_DissolveTex, sampler_DissolveTex, _DissolveTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_19e97d6d8b6749a8a1b96eccfa2d0759_Out_0_Float = _DissovleTexRot;
float2 _Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_19e97d6d8b6749a8a1b96eccfa2d0759_Out_0_Float, _Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2);
float2 _Property_3a64af798e3b4e4ca408f03fc819cecd_Out_0_Vector2 = _Dissolve_Tiling;
float2 _Property_47120f0871f147faa98c3721be37e752_Out_0_Vector2 = _Dissolve_Scroll;
float2 _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2;
Unity_Multiply_float2_float2((IN.TimeParameters.x.xx), _Property_47120f0871f147faa98c3721be37e752_Out_0_Vector2, _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2);
float2 _TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2, _Property_3a64af798e3b4e4ca408f03fc819cecd_Out_0_Vector2, _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2, _TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2);
float4 _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.tex, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.samplerstate, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2) );
if (_Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_R_4_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.r;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_G_5_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.g;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_B_6_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.b;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_A_7_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.a;
float4 _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4;
Unity_OneMinus_float4(_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4);
float4 _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4;
Unity_Branch_float4(_Property_30c9ef22356f487b846873e7de53ae2b_Out_0_Boolean, _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4, _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4);
float _Property_f99515c608734f36846c4e926e9306af_Out_0_Float = _Simple_Noise_Scale;
float _SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float;
Unity_SimpleNoise_LegacySine_float(_TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2, _Property_f99515c608734f36846c4e926e9306af_Out_0_Float, _SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float);
float4 _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4;
Unity_Branch_float4(_Property_8a8b8fa7eb644e639f11fcd4fb4ed084_Out_0_Boolean, _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4, (_SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float.xxxx), _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4);
float4 _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4;
Unity_Multiply_float4_float4((_Property_5f65b13c50194581b82fcadceb6d56c1_Out_0_Float.xxxx), _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4, _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4);
float _Property_ab2f79898b7e4d1c80725a69010751cd_Out_0_Boolean = _OneMinus;
UnityTexture2D _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_GradientTex, sampler_GradientTex, _GradientTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_f7fc5ac30ced494baa7f02e22d333281_Out_0_Float = _Rotation;
float2 _Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_f7fc5ac30ced494baa7f02e22d333281_Out_0_Float, _Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2);
float2 _Property_fb375985bd0c4fb7ba567320235aabd1_Out_0_Vector2 = _Gradient_tiling;
float2 _Property_52e37ebec4b749e8a130a3cf927fbe97_Out_0_Vector2 = _Gradient_Offset;
float2 _TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2, _Property_fb375985bd0c4fb7ba567320235aabd1_Out_0_Vector2, _Property_52e37ebec4b749e8a130a3cf927fbe97_Out_0_Vector2, _TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2);
float4 _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.tex, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.samplerstate, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2) );
if (_Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_R_4_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.r;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_G_5_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.g;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_B_6_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.b;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_A_7_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.a;
float4 _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4;
Unity_OneMinus_float4(_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4);
float4 _Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4;
Unity_Branch_float4(_Property_ab2f79898b7e4d1c80725a69010751cd_Out_0_Boolean, _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4, _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4);
float _Property_9fba70ce4dc9465a81f0e5d4ec154bd9_Out_0_Float = _GradientMaskPower;
float _Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float;
Unity_Add_float(_Property_9fba70ce4dc9465a81f0e5d4ec154bd9_Out_0_Float, float(1), _Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float);
float4 _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4;
Unity_Power_float4(_Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4, (_Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float.xxxx), _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4);
float4 _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4;
Unity_Multiply_float4_float4(_Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4, _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4, _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4);
float4 _Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4;
Unity_Branch_float4(_Property_4b0c67c7105f4f0e83e12e082532a857_Out_0_Boolean, _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4, _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4, _Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4);
float4 _Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4;
Unity_Remap_float4(_Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4, float2 (0, 1), float2 (0.2, 0.9), _Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4);
float _Property_bea78371b0af460686de3fef26bf3909_Out_0_Float = _EdgeWidth;
float4 _Subtract_f03cad6d9be04fbe886454e776e358f3_Out_2_Vector4;
Unity_Subtract_float4(_Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4, (_Property_bea78371b0af460686de3fef26bf3909_Out_0_Float.xxxx), _Subtract_f03cad6d9be04fbe886454e776e358f3_Out_2_Vector4);
float4 _Saturate_730a8651455c49f1a2ffef43527f3166_Out_1_Vector4;
Unity_Saturate_float4(_Subtract_f03cad6d9be04fbe886454e776e358f3_Out_2_Vector4, _Saturate_730a8651455c49f1a2ffef43527f3166_Out_1_Vector4);
float _Property_8c09dd5e25c243a2bb85094a1882ff8a_Out_0_Float = _Dissolve_Falloff;
float _Split_b3c01ec7b87b479899d21e41a78e7b89_R_1_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[0];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_G_2_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[1];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_B_3_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[2];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[3];
float _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float;
Unity_OneMinus_float(_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float, _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float);
Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float _DissolveFunction_f2e25459dd4b4191a2560d4dec69ea4d;
float _DissolveFunction_f2e25459dd4b4191a2560d4dec69ea4d_Out_1_Float;
SG_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float((_Saturate_730a8651455c49f1a2ffef43527f3166_Out_1_Vector4).x, _Property_8c09dd5e25c243a2bb85094a1882ff8a_Out_0_Float, _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float, _DissolveFunction_f2e25459dd4b4191a2560d4dec69ea4d, _DissolveFunction_f2e25459dd4b4191a2560d4dec69ea4d_Out_1_Float);
#if defined(_ALPHA_USEALPHAFADE)
float _Alpha_44b99eb84dd14e90b29479735ce12a2f_Out_0_Float = float(1);
#elif defined(_ALPHA_USEDISSOLVE)
float _Alpha_44b99eb84dd14e90b29479735ce12a2f_Out_0_Float = _DissolveFunction_f2e25459dd4b4191a2560d4dec69ea4d_Out_1_Float;
#else
float _Alpha_44b99eb84dd14e90b29479735ce12a2f_Out_0_Float = _DissolveFunction_f2e25459dd4b4191a2560d4dec69ea4d_Out_1_Float;
#endif
float3 _Multiply_b81e78107c1348568e2ca460ecfa1bf5_Out_2_Vector3;
Unity_Multiply_float3_float3(_Multiply_f315a0d4a350460cac800d610e97f940_Out_2_Vector3, (_Alpha_44b99eb84dd14e90b29479735ce12a2f_Out_0_Float.xxx), _Multiply_b81e78107c1348568e2ca460ecfa1bf5_Out_2_Vector3);
Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839;
float _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float;
SG_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float((_Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4).x, _Property_8c09dd5e25c243a2bb85094a1882ff8a_Out_0_Float, _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float, _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839, _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float);
float _Subtract_cde39acec3bd42bd9fd515093f563668_Out_2_Float;
Unity_Subtract_float(_DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float, _DissolveFunction_f2e25459dd4b4191a2560d4dec69ea4d_Out_1_Float, _Subtract_cde39acec3bd42bd9fd515093f563668_Out_2_Float);
float4 _Property_9e95c279011f4df8936fd5af6c6fbabd_Out_0_Vector4 = IsGammaSpace() ? LinearToSRGB(_EdgeCol) : _EdgeCol;
float4 _Multiply_c9fb8d409f774482a7fa55430ceeb0b3_Out_2_Vector4;
Unity_Multiply_float4_float4((_Subtract_cde39acec3bd42bd9fd515093f563668_Out_2_Float.xxxx), _Property_9e95c279011f4df8936fd5af6c6fbabd_Out_0_Vector4, _Multiply_c9fb8d409f774482a7fa55430ceeb0b3_Out_2_Vector4);
#if defined(_ALPHA_USEALPHAFADE)
float4 _Alpha_0750097e4b8d4a74b3cf79f11fd5e4c9_Out_0_Vector4 = float4(0, 0, 0, 0);
#elif defined(_ALPHA_USEDISSOLVE)
float4 _Alpha_0750097e4b8d4a74b3cf79f11fd5e4c9_Out_0_Vector4 = _Multiply_c9fb8d409f774482a7fa55430ceeb0b3_Out_2_Vector4;
#else
float4 _Alpha_0750097e4b8d4a74b3cf79f11fd5e4c9_Out_0_Vector4 = _Multiply_c9fb8d409f774482a7fa55430ceeb0b3_Out_2_Vector4;
#endif
float3 _Add_d1a4a928fa4c41cab002baeea611cd11_Out_2_Vector3;
Unity_Add_float3(_Multiply_b81e78107c1348568e2ca460ecfa1bf5_Out_2_Vector3, (_Alpha_0750097e4b8d4a74b3cf79f11fd5e4c9_Out_0_Vector4.xyz), _Add_d1a4a928fa4c41cab002baeea611cd11_Out_2_Vector3);
float _Property_74bea09b6c0a4e5586f5e2d00e200623_Out_0_Boolean = _UseSoftParticle;
float _Property_61904ec801494966be93ba27127fce7e_Out_0_Float = _SoftParticlePow;
float _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float;
Unity_SceneDepth_Linear01_float(float4(IN.NDCPosition.xy, 0, 0), _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float);
float _Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float;
Unity_Multiply_float_float(_ProjectionParams.z, _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float, _Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float);
float4 _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4 = IN.ScreenPosition;
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_R_1_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[0];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_G_2_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[1];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_B_3_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[2];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_A_4_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[3];
float _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float;
Unity_Subtract_float(_Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float, _Split_f77cd0d2d4f64678b52b7adc02d420b0_A_4_Float, _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float);
float _Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float;
Unity_Multiply_float_float(_Property_61904ec801494966be93ba27127fce7e_Out_0_Float, _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float, _Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float);
float _Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float;
Unity_Saturate_float(_Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float, _Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float);
float _Property_98dc79c8e12a428eaf567711ed6f86f7_Out_0_Boolean = _Use_Gradient_Mask;
float _Property_a7554ab79dc8436ba68dfdd6f54cad7f_Out_0_Boolean = _UseAlphaChannel;
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_R_1_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[0];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_G_2_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[1];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_B_3_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[2];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_A_4_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[3];
float4 _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4;
Unity_Branch_float4(_Property_a7554ab79dc8436ba68dfdd6f54cad7f_Out_0_Boolean, (_Split_e63cbbf3368745b49b3db5ebfefabbeb_A_4_Float.xxxx), _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4, _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4);
float4 _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4, _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4);
float4 _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4;
Unity_Multiply_float4_float4((_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float.xxxx), _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4, _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4);
float4 _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4;
Unity_Multiply_float4_float4((_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float.xxxx), _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4);
float4 _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4;
Unity_Branch_float4(_Property_98dc79c8e12a428eaf567711ed6f86f7_Out_0_Boolean, _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4, _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4, _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4);
float4 _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, (_DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float.xxxx), _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4);
float4 _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4, _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4, _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4);
#if defined(_ALPHA_USEALPHAFADE)
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4;
#elif defined(_ALPHA_USEDISSOLVE)
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4;
#else
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4;
#endif
float4 _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4;
Unity_Multiply_float4_float4((_Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float.xxxx), _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4, _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4);
float4 _Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4;
Unity_Branch_float4(_Property_74bea09b6c0a4e5586f5e2d00e200623_Out_0_Boolean, _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4, _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4, _Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4);
float _Property_0485d8daa98d40448b661182c4136d83_Out_0_Float = _Opacity;
float4 _Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4, (_Property_0485d8daa98d40448b661182c4136d83_Out_0_Float.xxxx), _Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4);
float4 _Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4;
Unity_Saturate_float4(_Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4, _Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4);
surface.BaseColor = _Add_d1a4a928fa4c41cab002baeea611cd11_Out_2_Vector3;
surface.Alpha = (_Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4).x;
surface.AlphaClipThreshold = float(0);
surface.BaseColor = VfxGraphicRGB(surface.BaseColor);
return surface;
}

// --------------------------------------------------
// Build Graph Inputs

VertexDescriptionInputs BuildVertexDescriptionInputs(Attributes input)
{
    VertexDescriptionInputs output;
    ZERO_INITIALIZE(VertexDescriptionInputs, output);

    output.ObjectSpaceNormal =                          input.normalOS;
    output.ObjectSpaceTangent =                         input.tangentOS.xyz;
    output.ObjectSpacePosition =                        input.positionOS;
#if UNITY_ANY_INSTANCING_ENABLED
#else // TODO: XR support for procedural instancing because in this case UNITY_ANY_INSTANCING_ENABLED is not defined and instanceID is incorrect.
#endif

    return output;
}
SurfaceDescriptionInputs BuildSurfaceDescriptionInputs(Varyings input)
{
    SurfaceDescriptionInputs output;
    ZERO_INITIALIZE(SurfaceDescriptionInputs, output);

    





    output.WorldSpacePosition = input.positionWS;
    output.ScreenPosition = ComputeScreenPos(TransformWorldToHClip(input.positionWS), _ProjectionParams.x);

    #if UNITY_UV_STARTS_AT_TOP
    output.PixelPosition = float2(input.positionCS.x, (_ProjectionParams.x < 0) ? (_ScreenParams.y - input.positionCS.y) : input.positionCS.y);
    #else
    output.PixelPosition = float2(input.positionCS.x, (_ProjectionParams.x > 0) ? (_ScreenParams.y - input.positionCS.y) : input.positionCS.y);
    #endif

    output.NDCPosition = output.PixelPosition.xy / _ScreenParams.xy;
    output.NDCPosition.y = 1.0f - output.NDCPosition.y;

    output.uv0 = input.texCoord0;
    output.uv1 = input.texCoord1;
    output.uv2 = input.texCoord2;
    output.VertexColor = input.color;
#if UNITY_ANY_INSTANCING_ENABLED
#else // TODO: XR support for procedural instancing because in this case UNITY_ANY_INSTANCING_ENABLED is not defined and instanceID is incorrect.
#endif
    output.TimeParameters = _TimeParameters.xyz; // This is mainly for LW as HD overwrite this value
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
#define BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN output.FaceSign =                    IS_FRONT_VFACE(input.cullFace, true, false);
#else
#define BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN
#endif
#undef BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN

        return output;
}

void BuildAppDataFull(Attributes attributes, VertexDescription vertexDescription, inout appdata_full result)
{
    result.vertex     = float4(attributes.positionOS, 1);
    result.tangent    = attributes.tangentOS;
    result.normal     = attributes.normalOS;
    result.texcoord   = attributes.uv0;
    result.texcoord1  = attributes.uv1;
    result.texcoord2  = attributes.uv2;
    result.color      = attributes.color;
    result.vertex     = float4(vertexDescription.Position, 1);
    result.normal     = vertexDescription.Normal;
    result.tangent    = float4(vertexDescription.Tangent, 0);
    #if UNITY_ANY_INSTANCING_ENABLED
    #endif
}

void VaryingsToSurfaceVertex(Varyings varyings, inout v2f_surf result)
{
    result.pos = varyings.positionCS;
    result.worldPos = varyings.positionWS;
    // World Tangent isn't an available input on v2f_surf


    #if UNITY_ANY_INSTANCING_ENABLED
    #endif
    #if UNITY_SHOULD_SAMPLE_SH
    #if !defined(LIGHTMAP_ON)
    #endif
    #endif
    #if defined(LIGHTMAP_ON)
    #endif
    #ifdef VARYINGS_NEED_FOG_AND_VERTEX_LIGHT
        result.fogCoord = varyings.fogFactorAndVertexLight.x;
        COPY_TO_LIGHT_COORDS(result, varyings.fogFactorAndVertexLight.yzw);
    #endif

    DEFAULT_UNITY_TRANSFER_VERTEX_OUTPUT_STEREO(varyings, result);
}

void SurfaceVertexToVaryings(v2f_surf surfVertex, inout Varyings result)
{
    result.positionCS = surfVertex.pos;
    result.positionWS = surfVertex.worldPos;
    // viewDirectionWS is never filled out in the legacy pass' function. Always use the value computed by SRP
    // World Tangent isn't an available input on v2f_surf

    #if UNITY_ANY_INSTANCING_ENABLED
    #endif
    #if UNITY_SHOULD_SAMPLE_SH
    #if !defined(LIGHTMAP_ON)
    #endif
    #endif
    #if defined(LIGHTMAP_ON)
    #endif
    #ifdef VARYINGS_NEED_FOG_AND_VERTEX_LIGHT
        result.fogFactorAndVertexLight.x = surfVertex.fogCoord;
        COPY_FROM_LIGHT_COORDS(result.fogFactorAndVertexLight.yzw, surfVertex);
    #endif

    DEFAULT_UNITY_TRANSFER_VERTEX_OUTPUT_STEREO(surfVertex, result);
}

// --------------------------------------------------
// Main

#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/Editor/ShaderGraph/Includes/ShaderPass.hlsl"
#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/Editor/ShaderGraph/Includes/Varyings.hlsl"
#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/Editor/ShaderGraph/Includes/UnlitPass.hlsl"

ENDHLSL
}
Pass
{
    Name "ShadowCaster"
    Tags
    {
        "LightMode" = "ShadowCaster"
    }

// Render State
Cull Off
Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
ZTest LEqual
ZWrite On
ColorMask 0

// Debug
// <None>

// --------------------------------------------------
// Pass

HLSLPROGRAM

// Pragmas
#pragma target 3.0
#pragma multi_compile_shadowcaster
#pragma vertex vert
#pragma fragment frag

// Keywords
#pragma multi_compile _ _CASTING_PUNCTUAL_LIGHT_SHADOW
#pragma shader_feature_local _ALPHA_USEALPHAFADE _ALPHA_USEDISSOLVE _ALPHA_USEBOTH
#pragma shader_feature_local _BLENDBETWEENMASK_MULTIPLY _BLENDBETWEENMASK_ADD _BLENDBETWEENMASK_SUBTRACT

#if defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_0
#elif defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_1
#elif defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_SUBTRACT)
#define KEYWORD_PERMUTATION_2
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_3
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_4
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_SUBTRACT)
#define KEYWORD_PERMUTATION_5
#elif defined(_ALPHA_USEBOTH) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_6
#elif defined(_ALPHA_USEBOTH) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_7
#else
#define KEYWORD_PERMUTATION_8
#endif


// Defines
#define ATTRIBUTES_NEED_NORMAL
#define ATTRIBUTES_NEED_TANGENT
#define ATTRIBUTES_NEED_TEXCOORD0
#define ATTRIBUTES_NEED_TEXCOORD1
#define ATTRIBUTES_NEED_TEXCOORD2
#define ATTRIBUTES_NEED_COLOR
#define VARYINGS_NEED_POSITION_WS
#define VARYINGS_NEED_TEXCOORD0
#define VARYINGS_NEED_TEXCOORD1
#define VARYINGS_NEED_TEXCOORD2
#define VARYINGS_NEED_COLOR
#define FEATURES_GRAPH_VERTEX
/* WARNING: $splice Could not find named fragment 'PassInstancing' */
#define SHADERPASS SHADERPASS_SHADOWCASTER
#define BUILTIN_TARGET_API 1
#define _BUILTIN_SURFACE_TYPE_TRANSPARENT 1
#define _BUILTIN_AlphaClip 1
#define _BUILTIN_ALPHATEST_ON 1
#define REQUIRE_DEPTH_TEXTURE
#ifdef _BUILTIN_SURFACE_TYPE_TRANSPARENT
#define _SURFACE_TYPE_TRANSPARENT _BUILTIN_SURFACE_TYPE_TRANSPARENT
#endif
#ifdef _BUILTIN_ALPHATEST_ON
#define _ALPHATEST_ON _BUILTIN_ALPHATEST_ON
#endif
#ifdef _BUILTIN_AlphaClip
#define _AlphaClip _BUILTIN_AlphaClip
#endif
#ifdef _BUILTIN_ALPHAPREMULTIPLY_ON
#define _ALPHAPREMULTIPLY_ON _BUILTIN_ALPHAPREMULTIPLY_ON
#endif


// custom interpolator pre-include
/* WARNING: $splice Could not find named fragment 'sgci_CustomInterpolatorPreInclude' */

// Includes
#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/ShaderLibrary/Shim/Shims.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Texture.hlsl"
#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/Editor/ShaderGraph/Includes/LegacySurfaceVertex.hlsl"
#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/ShaderLibrary/ShaderGraphFunctions.hlsl"

// --------------------------------------------------
// Structs and Packing

// custom interpolators pre packing
/* WARNING: $splice Could not find named fragment 'CustomInterpolatorPrePacking' */

struct Attributes
{
 float3 positionOS : POSITION;
 float3 normalOS : NORMAL;
 float4 tangentOS : TANGENT;
 float4 uv0 : TEXCOORD0;
 float4 uv1 : TEXCOORD1;
 float4 uv2 : TEXCOORD2;
 float4 color : COLOR;
#if UNITY_ANY_INSTANCING_ENABLED || defined(ATTRIBUTES_NEED_INSTANCEID)
 uint instanceID : INSTANCEID_SEMANTIC;
#endif
};
struct Varyings
{
 float4 positionCS : SV_POSITION;
 float3 positionWS;
 float4 texCoord0;
 float4 texCoord1;
 float4 texCoord2;
 float4 color;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
 uint instanceID : CUSTOM_INSTANCE_ID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
 uint stereoTargetEyeIndexAsBlendIdx0 : BLENDINDICES0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
 uint stereoTargetEyeIndexAsRTArrayIdx : SV_RenderTargetArrayIndex;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
 FRONT_FACE_TYPE cullFace : FRONT_FACE_SEMANTIC;
#endif
};
struct SurfaceDescriptionInputs
{
 float3 WorldSpacePosition;
 float4 ScreenPosition;
 float2 NDCPosition;
 float2 PixelPosition;
 float4 uv0;
 float4 uv1;
 float4 uv2;
 float4 VertexColor;
 float3 TimeParameters;
};
struct VertexDescriptionInputs
{
 float3 ObjectSpaceNormal;
 float3 ObjectSpaceTangent;
 float3 ObjectSpacePosition;
};
struct PackedVaryings
{
 float4 positionCS : SV_POSITION;
 float4 texCoord0 : INTERP0;
 float4 texCoord1 : INTERP1;
 float4 texCoord2 : INTERP2;
 float4 color : INTERP3;
 float3 positionWS : INTERP4;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
 uint instanceID : CUSTOM_INSTANCE_ID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
 uint stereoTargetEyeIndexAsBlendIdx0 : BLENDINDICES0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
 uint stereoTargetEyeIndexAsRTArrayIdx : SV_RenderTargetArrayIndex;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
 FRONT_FACE_TYPE cullFace : FRONT_FACE_SEMANTIC;
#endif
};

PackedVaryings PackVaryings (Varyings input)
{
PackedVaryings output;
ZERO_INITIALIZE(PackedVaryings, output);
output.positionCS = input.positionCS;
output.texCoord0.xyzw = input.texCoord0;
output.texCoord1.xyzw = input.texCoord1;
output.texCoord2.xyzw = input.texCoord2;
output.color.xyzw = input.color;
output.positionWS.xyz = input.positionWS;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
output.instanceID = input.instanceID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
output.stereoTargetEyeIndexAsBlendIdx0 = input.stereoTargetEyeIndexAsBlendIdx0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
output.stereoTargetEyeIndexAsRTArrayIdx = input.stereoTargetEyeIndexAsRTArrayIdx;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
output.cullFace = input.cullFace;
#endif
return output;
}

Varyings UnpackVaryings (PackedVaryings input)
{
Varyings output;
output.positionCS = input.positionCS;
output.texCoord0 = input.texCoord0.xyzw;
output.texCoord1 = input.texCoord1.xyzw;
output.texCoord2 = input.texCoord2.xyzw;
output.color = input.color.xyzw;
output.positionWS = input.positionWS.xyz;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
output.instanceID = input.instanceID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
output.stereoTargetEyeIndexAsBlendIdx0 = input.stereoTargetEyeIndexAsBlendIdx0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
output.stereoTargetEyeIndexAsRTArrayIdx = input.stereoTargetEyeIndexAsRTArrayIdx;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
output.cullFace = input.cullFace;
#endif
return output;
}


// --------------------------------------------------
// Graph

// Graph Properties
CBUFFER_START(UnityPerMaterial)
float4 Texture2D_3df04dddeab4420c8fa2aaeef72bcb87_TexelSize;
float _Emission;
float2 _MainTexTiling;
float2 _SubmaskScroll;
float _Dissolve_Falloff;
float2 _SubmaskOffset;
float4 _DissolveTex_TexelSize;
float2 _Dissolve_Scroll;
float2 _Dissolve_Tiling;
float _Use_Gradient_Mask;
float4 _GradientTex_TexelSize;
float2 _Gradient_Offset;
float2 _Gradient_tiling;
float _Rotation;
float _Use_Dissolve_Tex;
float _Simple_Noise_Scale;
float2 _Scroll;
float4 _MaskTex_TexelSize;
float2 _Offset;
float _OneMinus;
float _MainTexRotation;
float _Dissolve_Tex_Oneminus;
float2 _MainTexOffset;
float _MaskTexRot;
float _UseCustomdata_Color;
float _GradientMaskPower;
float _MaskPower;
float _Opacity;
float _UseSoftParticle;
float _SoftParticlePow;
float _DissovleTexRot;
float _DissolveStr;
float _Toon;
float _Toonstep;
float2 _MaskScroll;
float4 _SubmaskTex_TexelSize;
float _SubmaskRot;
float _UseCustomdataOffset;
float _EdgeWidth;
float4 _EdgeCol;
float _UseAlphaChannel;
       float4 _VfxStyleTint;
    float _VfxStyleBrightness, _VfxStyleSaturation, _VfxStyleStrength, _VfxBands;
    float _VfxEdgeThreshold, _VfxEdgeSoftness, _VfxGlow, _VfxRingWidth, _VfxPulse;
CBUFFER_END
#include "Assets/09.VisualEffects/Styling/Shaders/VfxGraphic.hlsl"


// Object and Global properties
SAMPLER(SamplerState_Linear_Repeat);
TEXTURE2D(Texture2D_3df04dddeab4420c8fa2aaeef72bcb87);
SAMPLER(samplerTexture2D_3df04dddeab4420c8fa2aaeef72bcb87);
TEXTURE2D(_DissolveTex);
SAMPLER(sampler_DissolveTex);
TEXTURE2D(_GradientTex);
SAMPLER(sampler_GradientTex);
TEXTURE2D(_MaskTex);
SAMPLER(sampler_MaskTex);
TEXTURE2D(_SubmaskTex);
SAMPLER(sampler_SubmaskTex);

// -- Property used by ScenePickingPass
#ifdef SCENEPICKINGPASS
float4 _SelectionID;
#endif

// -- Properties used by SceneSelectionPass
#ifdef SCENESELECTIONPASS
int _ObjectId;
int _PassValue;
#endif

// Graph Includes
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Hashes.hlsl"

// Graph Functions

void Unity_SceneDepth_Linear01_float(float4 UV, out float Out)
{
    Out = Linear01Depth(SHADERGRAPH_SAMPLE_SCENE_DEPTH(UV.xy), _ZBufferParams);
}

void Unity_Multiply_float_float(float A, float B, out float Out)
{
Out = A * B;
}

void Unity_Subtract_float(float A, float B, out float Out)
{
    Out = A - B;
}

void Unity_Saturate_float(float In, out float Out)
{
    Out = saturate(In);
}

void Unity_Branch_float4(float Predicate, float4 True, float4 False, out float4 Out)
{
    Out = Predicate ? True : False;
}

void Unity_Rotate_Degrees_float(float2 UV, float2 Center, float Rotation, out float2 Out)
{
    Rotation = Rotation * (3.1415926f/180.0f);
    UV -= Center;
    float s, c;
    sincos(Rotation, s, c);
    float3 r3 = float3(-s, c, s);
    float2 r1;
    r1.y = dot(UV, r3.xy);
    r1.x = dot(UV, r3.yz);
    Out = r1 + Center;
}

void Unity_Multiply_float2_float2(float2 A, float2 B, out float2 Out)
{
Out = A * B;
}

void Unity_TilingAndOffset_float(float2 UV, float2 Tiling, float2 Offset, out float2 Out)
{
    Out = UV * Tiling + Offset;
}

void Unity_Branch_float2(float Predicate, float2 True, float2 False, out float2 Out)
{
    Out = Predicate ? True : False;
}

void Unity_Add_float2(float2 A, float2 B, out float2 Out)
{
    Out = A + B;
}

void Unity_Multiply_float4_float4(float4 A, float4 B, out float4 Out)
{
Out = A * B;
}

void Unity_Add_float4(float4 A, float4 B, out float4 Out)
{
    Out = A + B;
}

void Unity_Subtract_float4(float4 A, float4 B, out float4 Out)
{
    Out = A - B;
}

void Unity_Saturate_float4(float4 In, out float4 Out)
{
    Out = saturate(In);
}

void Unity_Add_float(float A, float B, out float Out)
{
    Out = A + B;
}

void Unity_Power_float4(float4 A, float4 B, out float4 Out)
{
    Out = pow(A, B);
}

void Unity_Posterize_float(float In, float Steps, out float Out)
{
    Out = floor(In * Steps) / Steps;
}

void Unity_OneMinus_float4(float4 In, out float4 Out)
{
    Out = 1 - In;
}

float Unity_SimpleNoise_ValueNoise_LegacySine_float (float2 uv)
{
float2 i = floor(uv);
float2 f = frac(uv);
f = f * f * (3.0 - 2.0 * f);
uv = abs(frac(uv) - 0.5);
float2 c0 = i + float2(0.0, 0.0);
float2 c1 = i + float2(1.0, 0.0);
float2 c2 = i + float2(0.0, 1.0);
float2 c3 = i + float2(1.0, 1.0);
float r0; Hash_LegacySine_2_1_float(c0, r0);
float r1; Hash_LegacySine_2_1_float(c1, r1);
float r2; Hash_LegacySine_2_1_float(c2, r2);
float r3; Hash_LegacySine_2_1_float(c3, r3);
float bottomOfGrid = lerp(r0, r1, f.x);
float topOfGrid = lerp(r2, r3, f.x);
float t = lerp(bottomOfGrid, topOfGrid, f.y);
return t;
}

void Unity_SimpleNoise_LegacySine_float(float2 UV, float Scale, out float Out)
{
float freq, amp;
Out = 0.0f;
freq = pow(2.0, float(0));
amp = pow(0.5, float(3-0));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
freq = pow(2.0, float(1));
amp = pow(0.5, float(3-1));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
freq = pow(2.0, float(2));
amp = pow(0.5, float(3-2));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
}

void Unity_Remap_float4(float4 In, float2 InMinMax, float2 OutMinMax, out float4 Out)
{
    Out = OutMinMax.x + (In - InMinMax.x) * (OutMinMax.y - OutMinMax.x) / (InMinMax.y - InMinMax.x);
}

void Unity_OneMinus_float(float In, out float Out)
{
    Out = 1 - In;
}

void Unity_Remap_float(float In, float2 InMinMax, float2 OutMinMax, out float Out)
{
    Out = OutMinMax.x + (In - InMinMax.x) * (OutMinMax.y - OutMinMax.x) / (InMinMax.y - InMinMax.x);
}

void Unity_Smoothstep_float(float Edge1, float Edge2, float In, out float Out)
{
    Out = smoothstep(Edge1, Edge2, In);
}

struct Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float
{
};

void SG_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float(float _In, float _Falloff, float _Dissolve_Amount, Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float IN, out float Out_1)
{
float _Property_eeee8a2874344100a20b0b4ea6f4baf7_Out_0_Float = _Dissolve_Amount;
float _Property_717f2d0a8b7548eba2a5c2d0682014a1_Out_0_Float = _Falloff;
float _Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float;
Unity_Subtract_float(float(0), _Property_717f2d0a8b7548eba2a5c2d0682014a1_Out_0_Float, _Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float);
float2 _Vector2_c594585d26104f1ebe2f74b30c3ddb15_Out_0_Vector2 = float2(_Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float, float(1));
float _Remap_b80cca194eed47779f695ee884a85873_Out_3_Float;
Unity_Remap_float(_Property_eeee8a2874344100a20b0b4ea6f4baf7_Out_0_Float, float2 (0, 1), _Vector2_c594585d26104f1ebe2f74b30c3ddb15_Out_0_Vector2, _Remap_b80cca194eed47779f695ee884a85873_Out_3_Float);
float _Property_5b830bd97ed34d2e88f77a80085ac278_Out_0_Float = _Falloff;
float _Add_482a802368b0454faa11641076ab77d1_Out_2_Float;
Unity_Add_float(_Remap_b80cca194eed47779f695ee884a85873_Out_3_Float, _Property_5b830bd97ed34d2e88f77a80085ac278_Out_0_Float, _Add_482a802368b0454faa11641076ab77d1_Out_2_Float);
float _Property_e26c36e394fc4b46b5ea2114eb5a6ec7_Out_0_Float = _In;
float _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float;
Unity_Smoothstep_float(_Remap_b80cca194eed47779f695ee884a85873_Out_3_Float, _Add_482a802368b0454faa11641076ab77d1_Out_2_Float, _Property_e26c36e394fc4b46b5ea2114eb5a6ec7_Out_0_Float, _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float);
Out_1 = _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float;
}

// Custom interpolators pre vertex
/* WARNING: $splice Could not find named fragment 'CustomInterpolatorPreVertex' */

// Graph Vertex
struct VertexDescription
{
float3 Position;
float3 Normal;
float3 Tangent;
};

VertexDescription VertexDescriptionFunction(VertexDescriptionInputs IN)
{
VertexDescription description = (VertexDescription)0;
description.Position = IN.ObjectSpacePosition;
description.Normal = IN.ObjectSpaceNormal;
description.Tangent = IN.ObjectSpaceTangent;
return description;
}

// Custom interpolators, pre surface
#ifdef FEATURES_GRAPH_VERTEX
Varyings CustomInterpolatorPassThroughFunc(inout Varyings output, VertexDescription input)
{
return output;
}
#define CUSTOMINTERPOLATOR_VARYPASSTHROUGH_FUNC
#endif

// Graph Pixel
struct SurfaceDescription
{
float Alpha;
float AlphaClipThreshold;
};

SurfaceDescription SurfaceDescriptionFunction(SurfaceDescriptionInputs IN)
{
SurfaceDescription surface = (SurfaceDescription)0;
float _Property_74bea09b6c0a4e5586f5e2d00e200623_Out_0_Boolean = _UseSoftParticle;
float _Property_61904ec801494966be93ba27127fce7e_Out_0_Float = _SoftParticlePow;
float _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float;
Unity_SceneDepth_Linear01_float(float4(IN.NDCPosition.xy, 0, 0), _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float);
float _Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float;
Unity_Multiply_float_float(_ProjectionParams.z, _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float, _Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float);
float4 _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4 = IN.ScreenPosition;
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_R_1_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[0];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_G_2_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[1];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_B_3_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[2];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_A_4_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[3];
float _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float;
Unity_Subtract_float(_Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float, _Split_f77cd0d2d4f64678b52b7adc02d420b0_A_4_Float, _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float);
float _Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float;
Unity_Multiply_float_float(_Property_61904ec801494966be93ba27127fce7e_Out_0_Float, _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float, _Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float);
float _Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float;
Unity_Saturate_float(_Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float, _Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float);
float _Property_98dc79c8e12a428eaf567711ed6f86f7_Out_0_Boolean = _Use_Gradient_Mask;
float _Property_21d826a222d74a1a955da1f10c9ee4dc_Out_0_Boolean = _UseCustomdata_Color;
float4 _UV_002ecb90ef904b5bb2b09e93640a43f0_Out_0_Vector4 = IN.uv1;
float4 _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4;
Unity_Branch_float4(_Property_21d826a222d74a1a955da1f10c9ee4dc_Out_0_Boolean, _UV_002ecb90ef904b5bb2b09e93640a43f0_Out_0_Vector4, IN.VertexColor, _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4);
float _Split_b3c01ec7b87b479899d21e41a78e7b89_R_1_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[0];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_G_2_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[1];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_B_3_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[2];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[3];
float _Property_a7554ab79dc8436ba68dfdd6f54cad7f_Out_0_Boolean = _UseAlphaChannel;
float _Property_c377ab22cf2f48c8abf31b2672a1acc4_Out_0_Boolean = _Toon;
UnityTexture2D _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_MaskTex, sampler_MaskTex, _MaskTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_d017a47dbf4e47e3aabb8221f86e5f24_Out_0_Float = _MaskTexRot;
float2 _Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_d017a47dbf4e47e3aabb8221f86e5f24_Out_0_Float, _Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2);
float2 _Property_2588eefa81294092a6174b97eda30aa0_Out_0_Vector2 = _MaskScroll;
float2 _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_2588eefa81294092a6174b97eda30aa0_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2);
float2 _TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2, float2 (1, 1), _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2, _TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2);
float _Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean = _UseCustomdataOffset;
float4 _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4 = IN.uv2;
float _Split_1b9ffeef96544725af034fe0699fffc5_R_1_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[0];
float _Split_1b9ffeef96544725af034fe0699fffc5_G_2_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[1];
float _Split_1b9ffeef96544725af034fe0699fffc5_B_3_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[2];
float _Split_1b9ffeef96544725af034fe0699fffc5_A_4_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[3];
float2 _Vector2_f4e0efdb2d6c4bd280661b52bf21530a_Out_0_Vector2 = float2(_Split_1b9ffeef96544725af034fe0699fffc5_R_1_Float, _Split_1b9ffeef96544725af034fe0699fffc5_G_2_Float);
float2 _Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2;
Unity_Branch_float2(_Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean, _Vector2_f4e0efdb2d6c4bd280661b52bf21530a_Out_0_Vector2, float2(0, 0), _Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2);
float2 _Property_02b1275544464aa081b810145f8d9590_Out_0_Vector2 = _Offset;
float2 _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2;
Unity_Add_float2(_Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2, _Property_02b1275544464aa081b810145f8d9590_Out_0_Vector2, _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2);
float2 _TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2;
Unity_TilingAndOffset_float(_TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2, float2 (1, 1), _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2, _TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2);
float4 _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.tex, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.samplerstate, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2) );
if (_Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_R_4_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.r;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_G_5_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.g;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_B_6_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.b;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_A_7_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.a;
UnityTexture2D _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_SubmaskTex, sampler_SubmaskTex, _SubmaskTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_378014711c614e6ba1a5b59df6bf6657_Out_0_Float = _SubmaskRot;
float2 _Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_378014711c614e6ba1a5b59df6bf6657_Out_0_Float, _Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2);
float2 _Property_836b556b993247a998702deac2e7c531_Out_0_Vector2 = _SubmaskScroll;
float2 _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_836b556b993247a998702deac2e7c531_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2);
float2 _TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2, float2 (1, 1), _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2, _TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2);
float2 _Property_1ea177c0f63942b88e51f81212bc5bb6_Out_0_Vector2 = _SubmaskOffset;
float2 _Vector2_cb72f534165e4b70b2b89d8954e2ec05_Out_0_Vector2 = float2(_Split_1b9ffeef96544725af034fe0699fffc5_B_3_Float, _Split_1b9ffeef96544725af034fe0699fffc5_A_4_Float);
float2 _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2;
Unity_Branch_float2(_Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean, _Vector2_cb72f534165e4b70b2b89d8954e2ec05_Out_0_Vector2, float2(0, 0), _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2);
float2 _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2;
Unity_Add_float2(_Property_1ea177c0f63942b88e51f81212bc5bb6_Out_0_Vector2, _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2, _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2);
float2 _TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2;
Unity_TilingAndOffset_float(_TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2, float2 (1, 1), _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2, _TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2);
float4 _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.tex, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.samplerstate, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2) );
if (_Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_R_4_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.r;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_G_5_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.g;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_B_6_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.b;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_A_7_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.a;
float4 _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4;
Unity_Multiply_float4_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4);
float4 _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4;
Unity_Add_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4);
float4 _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4;
Unity_Subtract_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4);
#if defined(_BLENDBETWEENMASK_MULTIPLY)
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4;
#elif defined(_BLENDBETWEENMASK_ADD)
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4;
#else
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4;
#endif
float4 _Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4;
Unity_Saturate_float4(_BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4, _Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4);
float _Property_7423ef7feb044b2687c32b7754590106_Out_0_Float = _MaskPower;
float _Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float;
Unity_Add_float(_Property_7423ef7feb044b2687c32b7754590106_Out_0_Float, float(1), _Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float);
float4 _Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4;
Unity_Power_float4(_Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4, (_Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float.xxxx), _Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4);
float4 _Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4;
Unity_Saturate_float4(_Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4, _Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4);
UnityTexture2D _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D = UnityBuildTexture2DStructInternal(Texture2D_3df04dddeab4420c8fa2aaeef72bcb87, samplerTexture2D_3df04dddeab4420c8fa2aaeef72bcb87, Texture2D_3df04dddeab4420c8fa2aaeef72bcb87_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float2 _Property_7f5e82079e1e49bea5f5356fdf062f04_Out_0_Vector2 = _Scroll;
float2 _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_7f5e82079e1e49bea5f5356fdf062f04_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2);
float2 _TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2;
Unity_TilingAndOffset_float(IN.uv0.xy, float2 (1, 1), _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2, _TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2);
float _Property_dd88f0652b1448bd8b052955022cc986_Out_0_Float = _MainTexRotation;
float2 _Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2;
Unity_Rotate_Degrees_float(_TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2, float2 (0.5, 0.5), _Property_dd88f0652b1448bd8b052955022cc986_Out_0_Float, _Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2);
float2 _Property_44f61f7ccb41402796dfc20f9c35e89e_Out_0_Vector2 = _MainTexTiling;
float2 _Property_ac4592a5cc424fb98f7b8da25a7b6f20_Out_0_Vector2 = _MainTexOffset;
float2 _TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2, _Property_44f61f7ccb41402796dfc20f9c35e89e_Out_0_Vector2, _Property_ac4592a5cc424fb98f7b8da25a7b6f20_Out_0_Vector2, _TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2);
float4 _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.tex, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.samplerstate, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2) );
if (_Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_R_4_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.r;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_G_5_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.g;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_B_6_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.b;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_A_7_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.a;
float4 _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4;
Unity_Multiply_float4_float4(_Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4, _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4, _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4);
float _Split_653e4b7cde284a78b94cf0079077ca09_R_1_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[0];
float _Split_653e4b7cde284a78b94cf0079077ca09_G_2_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[1];
float _Split_653e4b7cde284a78b94cf0079077ca09_B_3_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[2];
float _Split_653e4b7cde284a78b94cf0079077ca09_A_4_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[3];
float _Property_69f24095e2334d82986d6b05968d2ef7_Out_0_Float = _Toonstep;
float _Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float;
Unity_Posterize_float(_Split_653e4b7cde284a78b94cf0079077ca09_R_1_Float, _Property_69f24095e2334d82986d6b05968d2ef7_Out_0_Float, _Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float);
float4 _Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4;
Unity_Branch_float4(_Property_c377ab22cf2f48c8abf31b2672a1acc4_Out_0_Boolean, (_Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float.xxxx), _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4, _Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4);
float4 _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4;
Unity_Saturate_float4(_Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4, _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4);
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_R_1_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[0];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_G_2_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[1];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_B_3_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[2];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_A_4_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[3];
float4 _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4;
Unity_Branch_float4(_Property_a7554ab79dc8436ba68dfdd6f54cad7f_Out_0_Boolean, (_Split_e63cbbf3368745b49b3db5ebfefabbeb_A_4_Float.xxxx), _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4, _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4);
float _Property_ab2f79898b7e4d1c80725a69010751cd_Out_0_Boolean = _OneMinus;
UnityTexture2D _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_GradientTex, sampler_GradientTex, _GradientTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_f7fc5ac30ced494baa7f02e22d333281_Out_0_Float = _Rotation;
float2 _Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_f7fc5ac30ced494baa7f02e22d333281_Out_0_Float, _Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2);
float2 _Property_fb375985bd0c4fb7ba567320235aabd1_Out_0_Vector2 = _Gradient_tiling;
float2 _Property_52e37ebec4b749e8a130a3cf927fbe97_Out_0_Vector2 = _Gradient_Offset;
float2 _TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2, _Property_fb375985bd0c4fb7ba567320235aabd1_Out_0_Vector2, _Property_52e37ebec4b749e8a130a3cf927fbe97_Out_0_Vector2, _TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2);
float4 _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.tex, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.samplerstate, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2) );
if (_Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_R_4_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.r;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_G_5_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.g;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_B_6_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.b;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_A_7_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.a;
float4 _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4;
Unity_OneMinus_float4(_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4);
float4 _Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4;
Unity_Branch_float4(_Property_ab2f79898b7e4d1c80725a69010751cd_Out_0_Boolean, _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4, _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4);
float _Property_9fba70ce4dc9465a81f0e5d4ec154bd9_Out_0_Float = _GradientMaskPower;
float _Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float;
Unity_Add_float(_Property_9fba70ce4dc9465a81f0e5d4ec154bd9_Out_0_Float, float(1), _Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float);
float4 _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4;
Unity_Power_float4(_Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4, (_Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float.xxxx), _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4);
float4 _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4, _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4);
float4 _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4;
Unity_Multiply_float4_float4((_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float.xxxx), _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4, _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4);
float4 _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4;
Unity_Multiply_float4_float4((_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float.xxxx), _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4);
float4 _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4;
Unity_Branch_float4(_Property_98dc79c8e12a428eaf567711ed6f86f7_Out_0_Boolean, _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4, _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4, _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4);
float _Property_4b0c67c7105f4f0e83e12e082532a857_Out_0_Boolean = _Use_Gradient_Mask;
float _Property_5f65b13c50194581b82fcadceb6d56c1_Out_0_Float = _DissolveStr;
float _Property_8a8b8fa7eb644e639f11fcd4fb4ed084_Out_0_Boolean = _Use_Dissolve_Tex;
float _Property_30c9ef22356f487b846873e7de53ae2b_Out_0_Boolean = _Dissolve_Tex_Oneminus;
UnityTexture2D _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_DissolveTex, sampler_DissolveTex, _DissolveTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_19e97d6d8b6749a8a1b96eccfa2d0759_Out_0_Float = _DissovleTexRot;
float2 _Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_19e97d6d8b6749a8a1b96eccfa2d0759_Out_0_Float, _Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2);
float2 _Property_3a64af798e3b4e4ca408f03fc819cecd_Out_0_Vector2 = _Dissolve_Tiling;
float2 _Property_47120f0871f147faa98c3721be37e752_Out_0_Vector2 = _Dissolve_Scroll;
float2 _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2;
Unity_Multiply_float2_float2((IN.TimeParameters.x.xx), _Property_47120f0871f147faa98c3721be37e752_Out_0_Vector2, _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2);
float2 _TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2, _Property_3a64af798e3b4e4ca408f03fc819cecd_Out_0_Vector2, _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2, _TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2);
float4 _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.tex, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.samplerstate, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2) );
if (_Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_R_4_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.r;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_G_5_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.g;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_B_6_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.b;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_A_7_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.a;
float4 _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4;
Unity_OneMinus_float4(_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4);
float4 _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4;
Unity_Branch_float4(_Property_30c9ef22356f487b846873e7de53ae2b_Out_0_Boolean, _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4, _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4);
float _Property_f99515c608734f36846c4e926e9306af_Out_0_Float = _Simple_Noise_Scale;
float _SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float;
Unity_SimpleNoise_LegacySine_float(_TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2, _Property_f99515c608734f36846c4e926e9306af_Out_0_Float, _SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float);
float4 _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4;
Unity_Branch_float4(_Property_8a8b8fa7eb644e639f11fcd4fb4ed084_Out_0_Boolean, _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4, (_SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float.xxxx), _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4);
float4 _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4;
Unity_Multiply_float4_float4((_Property_5f65b13c50194581b82fcadceb6d56c1_Out_0_Float.xxxx), _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4, _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4);
float4 _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4;
Unity_Multiply_float4_float4(_Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4, _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4, _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4);
float4 _Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4;
Unity_Branch_float4(_Property_4b0c67c7105f4f0e83e12e082532a857_Out_0_Boolean, _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4, _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4, _Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4);
float4 _Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4;
Unity_Remap_float4(_Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4, float2 (0, 1), float2 (0.2, 0.9), _Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4);
float _Property_8c09dd5e25c243a2bb85094a1882ff8a_Out_0_Float = _Dissolve_Falloff;
float _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float;
Unity_OneMinus_float(_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float, _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float);
Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839;
float _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float;
SG_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float((_Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4).x, _Property_8c09dd5e25c243a2bb85094a1882ff8a_Out_0_Float, _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float, _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839, _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float);
float4 _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, (_DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float.xxxx), _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4);
float4 _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4, _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4, _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4);
#if defined(_ALPHA_USEALPHAFADE)
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4;
#elif defined(_ALPHA_USEDISSOLVE)
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4;
#else
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4;
#endif
float4 _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4;
Unity_Multiply_float4_float4((_Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float.xxxx), _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4, _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4);
float4 _Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4;
Unity_Branch_float4(_Property_74bea09b6c0a4e5586f5e2d00e200623_Out_0_Boolean, _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4, _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4, _Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4);
float _Property_0485d8daa98d40448b661182c4136d83_Out_0_Float = _Opacity;
float4 _Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4, (_Property_0485d8daa98d40448b661182c4136d83_Out_0_Float.xxxx), _Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4);
float4 _Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4;
Unity_Saturate_float4(_Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4, _Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4);
surface.Alpha = (_Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4).x;
surface.AlphaClipThreshold = float(0);
return surface;
}

// --------------------------------------------------
// Build Graph Inputs

VertexDescriptionInputs BuildVertexDescriptionInputs(Attributes input)
{
    VertexDescriptionInputs output;
    ZERO_INITIALIZE(VertexDescriptionInputs, output);

    output.ObjectSpaceNormal =                          input.normalOS;
    output.ObjectSpaceTangent =                         input.tangentOS.xyz;
    output.ObjectSpacePosition =                        input.positionOS;
#if UNITY_ANY_INSTANCING_ENABLED
#else // TODO: XR support for procedural instancing because in this case UNITY_ANY_INSTANCING_ENABLED is not defined and instanceID is incorrect.
#endif

    return output;
}
SurfaceDescriptionInputs BuildSurfaceDescriptionInputs(Varyings input)
{
    SurfaceDescriptionInputs output;
    ZERO_INITIALIZE(SurfaceDescriptionInputs, output);

    





    output.WorldSpacePosition = input.positionWS;
    output.ScreenPosition = ComputeScreenPos(TransformWorldToHClip(input.positionWS), _ProjectionParams.x);

    #if UNITY_UV_STARTS_AT_TOP
    output.PixelPosition = float2(input.positionCS.x, (_ProjectionParams.x < 0) ? (_ScreenParams.y - input.positionCS.y) : input.positionCS.y);
    #else
    output.PixelPosition = float2(input.positionCS.x, (_ProjectionParams.x > 0) ? (_ScreenParams.y - input.positionCS.y) : input.positionCS.y);
    #endif

    output.NDCPosition = output.PixelPosition.xy / _ScreenParams.xy;
    output.NDCPosition.y = 1.0f - output.NDCPosition.y;

    output.uv0 = input.texCoord0;
    output.uv1 = input.texCoord1;
    output.uv2 = input.texCoord2;
    output.VertexColor = input.color;
#if UNITY_ANY_INSTANCING_ENABLED
#else // TODO: XR support for procedural instancing because in this case UNITY_ANY_INSTANCING_ENABLED is not defined and instanceID is incorrect.
#endif
    output.TimeParameters = _TimeParameters.xyz; // This is mainly for LW as HD overwrite this value
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
#define BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN output.FaceSign =                    IS_FRONT_VFACE(input.cullFace, true, false);
#else
#define BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN
#endif
#undef BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN

        return output;
}

void BuildAppDataFull(Attributes attributes, VertexDescription vertexDescription, inout appdata_full result)
{
    result.vertex     = float4(attributes.positionOS, 1);
    result.tangent    = attributes.tangentOS;
    result.normal     = attributes.normalOS;
    result.texcoord   = attributes.uv0;
    result.texcoord1  = attributes.uv1;
    result.texcoord2  = attributes.uv2;
    result.color      = attributes.color;
    result.vertex     = float4(vertexDescription.Position, 1);
    result.normal     = vertexDescription.Normal;
    result.tangent    = float4(vertexDescription.Tangent, 0);
    #if UNITY_ANY_INSTANCING_ENABLED
    #endif
}

void VaryingsToSurfaceVertex(Varyings varyings, inout v2f_surf result)
{
    result.pos = varyings.positionCS;
    result.worldPos = varyings.positionWS;
    // World Tangent isn't an available input on v2f_surf


    #if UNITY_ANY_INSTANCING_ENABLED
    #endif
    #if UNITY_SHOULD_SAMPLE_SH
    #if !defined(LIGHTMAP_ON)
    #endif
    #endif
    #if defined(LIGHTMAP_ON)
    #endif
    #ifdef VARYINGS_NEED_FOG_AND_VERTEX_LIGHT
        result.fogCoord = varyings.fogFactorAndVertexLight.x;
        COPY_TO_LIGHT_COORDS(result, varyings.fogFactorAndVertexLight.yzw);
    #endif

    DEFAULT_UNITY_TRANSFER_VERTEX_OUTPUT_STEREO(varyings, result);
}

void SurfaceVertexToVaryings(v2f_surf surfVertex, inout Varyings result)
{
    result.positionCS = surfVertex.pos;
    result.positionWS = surfVertex.worldPos;
    // viewDirectionWS is never filled out in the legacy pass' function. Always use the value computed by SRP
    // World Tangent isn't an available input on v2f_surf

    #if UNITY_ANY_INSTANCING_ENABLED
    #endif
    #if UNITY_SHOULD_SAMPLE_SH
    #if !defined(LIGHTMAP_ON)
    #endif
    #endif
    #if defined(LIGHTMAP_ON)
    #endif
    #ifdef VARYINGS_NEED_FOG_AND_VERTEX_LIGHT
        result.fogFactorAndVertexLight.x = surfVertex.fogCoord;
        COPY_FROM_LIGHT_COORDS(result.fogFactorAndVertexLight.yzw, surfVertex);
    #endif

    DEFAULT_UNITY_TRANSFER_VERTEX_OUTPUT_STEREO(surfVertex, result);
}

// --------------------------------------------------
// Main

#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/Editor/ShaderGraph/Includes/ShaderPass.hlsl"
#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/Editor/ShaderGraph/Includes/Varyings.hlsl"
#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/Editor/ShaderGraph/Includes/ShadowCasterPass.hlsl"

ENDHLSL
}
Pass
{
    Name "SceneSelectionPass"
    Tags
    {
        "LightMode" = "SceneSelectionPass"
    }

// Render State
Cull Off

// Debug
// <None>

// --------------------------------------------------
// Pass

HLSLPROGRAM

// Pragmas
#pragma target 3.0
#pragma multi_compile_instancing
#pragma vertex vert
#pragma fragment frag

// Keywords
// PassKeywords: <None>
#pragma shader_feature_local _ALPHA_USEALPHAFADE _ALPHA_USEDISSOLVE _ALPHA_USEBOTH
#pragma shader_feature_local _BLENDBETWEENMASK_MULTIPLY _BLENDBETWEENMASK_ADD _BLENDBETWEENMASK_SUBTRACT

#if defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_0
#elif defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_1
#elif defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_SUBTRACT)
#define KEYWORD_PERMUTATION_2
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_3
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_4
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_SUBTRACT)
#define KEYWORD_PERMUTATION_5
#elif defined(_ALPHA_USEBOTH) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_6
#elif defined(_ALPHA_USEBOTH) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_7
#else
#define KEYWORD_PERMUTATION_8
#endif


// Defines
#define ATTRIBUTES_NEED_NORMAL
#define ATTRIBUTES_NEED_TANGENT
#define ATTRIBUTES_NEED_TEXCOORD0
#define ATTRIBUTES_NEED_TEXCOORD1
#define ATTRIBUTES_NEED_TEXCOORD2
#define ATTRIBUTES_NEED_COLOR
#define VARYINGS_NEED_POSITION_WS
#define VARYINGS_NEED_TEXCOORD0
#define VARYINGS_NEED_TEXCOORD1
#define VARYINGS_NEED_TEXCOORD2
#define VARYINGS_NEED_COLOR
#define FEATURES_GRAPH_VERTEX
/* WARNING: $splice Could not find named fragment 'PassInstancing' */
#define SHADERPASS SceneSelectionPass
#define BUILTIN_TARGET_API 1
#define SCENESELECTIONPASS 1
#define _BUILTIN_SURFACE_TYPE_TRANSPARENT 1
#define _BUILTIN_AlphaClip 1
#define _BUILTIN_ALPHATEST_ON 1
#define REQUIRE_DEPTH_TEXTURE
#ifdef _BUILTIN_SURFACE_TYPE_TRANSPARENT
#define _SURFACE_TYPE_TRANSPARENT _BUILTIN_SURFACE_TYPE_TRANSPARENT
#endif
#ifdef _BUILTIN_ALPHATEST_ON
#define _ALPHATEST_ON _BUILTIN_ALPHATEST_ON
#endif
#ifdef _BUILTIN_AlphaClip
#define _AlphaClip _BUILTIN_AlphaClip
#endif
#ifdef _BUILTIN_ALPHAPREMULTIPLY_ON
#define _ALPHAPREMULTIPLY_ON _BUILTIN_ALPHAPREMULTIPLY_ON
#endif


// custom interpolator pre-include
/* WARNING: $splice Could not find named fragment 'sgci_CustomInterpolatorPreInclude' */

// Includes
#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/ShaderLibrary/Shim/Shims.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Texture.hlsl"
#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/Editor/ShaderGraph/Includes/LegacySurfaceVertex.hlsl"
#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/ShaderLibrary/ShaderGraphFunctions.hlsl"

// --------------------------------------------------
// Structs and Packing

// custom interpolators pre packing
/* WARNING: $splice Could not find named fragment 'CustomInterpolatorPrePacking' */

struct Attributes
{
 float3 positionOS : POSITION;
 float3 normalOS : NORMAL;
 float4 tangentOS : TANGENT;
 float4 uv0 : TEXCOORD0;
 float4 uv1 : TEXCOORD1;
 float4 uv2 : TEXCOORD2;
 float4 color : COLOR;
#if UNITY_ANY_INSTANCING_ENABLED || defined(ATTRIBUTES_NEED_INSTANCEID)
 uint instanceID : INSTANCEID_SEMANTIC;
#endif
};
struct Varyings
{
 float4 positionCS : SV_POSITION;
 float3 positionWS;
 float4 texCoord0;
 float4 texCoord1;
 float4 texCoord2;
 float4 color;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
 uint instanceID : CUSTOM_INSTANCE_ID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
 uint stereoTargetEyeIndexAsBlendIdx0 : BLENDINDICES0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
 uint stereoTargetEyeIndexAsRTArrayIdx : SV_RenderTargetArrayIndex;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
 FRONT_FACE_TYPE cullFace : FRONT_FACE_SEMANTIC;
#endif
};
struct SurfaceDescriptionInputs
{
 float3 WorldSpacePosition;
 float4 ScreenPosition;
 float2 NDCPosition;
 float2 PixelPosition;
 float4 uv0;
 float4 uv1;
 float4 uv2;
 float4 VertexColor;
 float3 TimeParameters;
};
struct VertexDescriptionInputs
{
 float3 ObjectSpaceNormal;
 float3 ObjectSpaceTangent;
 float3 ObjectSpacePosition;
};
struct PackedVaryings
{
 float4 positionCS : SV_POSITION;
 float4 texCoord0 : INTERP0;
 float4 texCoord1 : INTERP1;
 float4 texCoord2 : INTERP2;
 float4 color : INTERP3;
 float3 positionWS : INTERP4;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
 uint instanceID : CUSTOM_INSTANCE_ID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
 uint stereoTargetEyeIndexAsBlendIdx0 : BLENDINDICES0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
 uint stereoTargetEyeIndexAsRTArrayIdx : SV_RenderTargetArrayIndex;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
 FRONT_FACE_TYPE cullFace : FRONT_FACE_SEMANTIC;
#endif
};

PackedVaryings PackVaryings (Varyings input)
{
PackedVaryings output;
ZERO_INITIALIZE(PackedVaryings, output);
output.positionCS = input.positionCS;
output.texCoord0.xyzw = input.texCoord0;
output.texCoord1.xyzw = input.texCoord1;
output.texCoord2.xyzw = input.texCoord2;
output.color.xyzw = input.color;
output.positionWS.xyz = input.positionWS;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
output.instanceID = input.instanceID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
output.stereoTargetEyeIndexAsBlendIdx0 = input.stereoTargetEyeIndexAsBlendIdx0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
output.stereoTargetEyeIndexAsRTArrayIdx = input.stereoTargetEyeIndexAsRTArrayIdx;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
output.cullFace = input.cullFace;
#endif
return output;
}

Varyings UnpackVaryings (PackedVaryings input)
{
Varyings output;
output.positionCS = input.positionCS;
output.texCoord0 = input.texCoord0.xyzw;
output.texCoord1 = input.texCoord1.xyzw;
output.texCoord2 = input.texCoord2.xyzw;
output.color = input.color.xyzw;
output.positionWS = input.positionWS.xyz;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
output.instanceID = input.instanceID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
output.stereoTargetEyeIndexAsBlendIdx0 = input.stereoTargetEyeIndexAsBlendIdx0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
output.stereoTargetEyeIndexAsRTArrayIdx = input.stereoTargetEyeIndexAsRTArrayIdx;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
output.cullFace = input.cullFace;
#endif
return output;
}


// --------------------------------------------------
// Graph

// Graph Properties
CBUFFER_START(UnityPerMaterial)
float4 Texture2D_3df04dddeab4420c8fa2aaeef72bcb87_TexelSize;
float _Emission;
float2 _MainTexTiling;
float2 _SubmaskScroll;
float _Dissolve_Falloff;
float2 _SubmaskOffset;
float4 _DissolveTex_TexelSize;
float2 _Dissolve_Scroll;
float2 _Dissolve_Tiling;
float _Use_Gradient_Mask;
float4 _GradientTex_TexelSize;
float2 _Gradient_Offset;
float2 _Gradient_tiling;
float _Rotation;
float _Use_Dissolve_Tex;
float _Simple_Noise_Scale;
float2 _Scroll;
float4 _MaskTex_TexelSize;
float2 _Offset;
float _OneMinus;
float _MainTexRotation;
float _Dissolve_Tex_Oneminus;
float2 _MainTexOffset;
float _MaskTexRot;
float _UseCustomdata_Color;
float _GradientMaskPower;
float _MaskPower;
float _Opacity;
float _UseSoftParticle;
float _SoftParticlePow;
float _DissovleTexRot;
float _DissolveStr;
float _Toon;
float _Toonstep;
float2 _MaskScroll;
float4 _SubmaskTex_TexelSize;
float _SubmaskRot;
float _UseCustomdataOffset;
float _EdgeWidth;
float4 _EdgeCol;
float _UseAlphaChannel;
       float4 _VfxStyleTint;
    float _VfxStyleBrightness, _VfxStyleSaturation, _VfxStyleStrength, _VfxBands;
    float _VfxEdgeThreshold, _VfxEdgeSoftness, _VfxGlow, _VfxRingWidth, _VfxPulse;
CBUFFER_END
#include "Assets/09.VisualEffects/Styling/Shaders/VfxGraphic.hlsl"


// Object and Global properties
SAMPLER(SamplerState_Linear_Repeat);
TEXTURE2D(Texture2D_3df04dddeab4420c8fa2aaeef72bcb87);
SAMPLER(samplerTexture2D_3df04dddeab4420c8fa2aaeef72bcb87);
TEXTURE2D(_DissolveTex);
SAMPLER(sampler_DissolveTex);
TEXTURE2D(_GradientTex);
SAMPLER(sampler_GradientTex);
TEXTURE2D(_MaskTex);
SAMPLER(sampler_MaskTex);
TEXTURE2D(_SubmaskTex);
SAMPLER(sampler_SubmaskTex);

// -- Property used by ScenePickingPass
#ifdef SCENEPICKINGPASS
float4 _SelectionID;
#endif

// -- Properties used by SceneSelectionPass
#ifdef SCENESELECTIONPASS
int _ObjectId;
int _PassValue;
#endif

// Graph Includes
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Hashes.hlsl"

// Graph Functions

void Unity_SceneDepth_Linear01_float(float4 UV, out float Out)
{
    Out = Linear01Depth(SHADERGRAPH_SAMPLE_SCENE_DEPTH(UV.xy), _ZBufferParams);
}

void Unity_Multiply_float_float(float A, float B, out float Out)
{
Out = A * B;
}

void Unity_Subtract_float(float A, float B, out float Out)
{
    Out = A - B;
}

void Unity_Saturate_float(float In, out float Out)
{
    Out = saturate(In);
}

void Unity_Branch_float4(float Predicate, float4 True, float4 False, out float4 Out)
{
    Out = Predicate ? True : False;
}

void Unity_Rotate_Degrees_float(float2 UV, float2 Center, float Rotation, out float2 Out)
{
    Rotation = Rotation * (3.1415926f/180.0f);
    UV -= Center;
    float s, c;
    sincos(Rotation, s, c);
    float3 r3 = float3(-s, c, s);
    float2 r1;
    r1.y = dot(UV, r3.xy);
    r1.x = dot(UV, r3.yz);
    Out = r1 + Center;
}

void Unity_Multiply_float2_float2(float2 A, float2 B, out float2 Out)
{
Out = A * B;
}

void Unity_TilingAndOffset_float(float2 UV, float2 Tiling, float2 Offset, out float2 Out)
{
    Out = UV * Tiling + Offset;
}

void Unity_Branch_float2(float Predicate, float2 True, float2 False, out float2 Out)
{
    Out = Predicate ? True : False;
}

void Unity_Add_float2(float2 A, float2 B, out float2 Out)
{
    Out = A + B;
}

void Unity_Multiply_float4_float4(float4 A, float4 B, out float4 Out)
{
Out = A * B;
}

void Unity_Add_float4(float4 A, float4 B, out float4 Out)
{
    Out = A + B;
}

void Unity_Subtract_float4(float4 A, float4 B, out float4 Out)
{
    Out = A - B;
}

void Unity_Saturate_float4(float4 In, out float4 Out)
{
    Out = saturate(In);
}

void Unity_Add_float(float A, float B, out float Out)
{
    Out = A + B;
}

void Unity_Power_float4(float4 A, float4 B, out float4 Out)
{
    Out = pow(A, B);
}

void Unity_Posterize_float(float In, float Steps, out float Out)
{
    Out = floor(In * Steps) / Steps;
}

void Unity_OneMinus_float4(float4 In, out float4 Out)
{
    Out = 1 - In;
}

float Unity_SimpleNoise_ValueNoise_LegacySine_float (float2 uv)
{
float2 i = floor(uv);
float2 f = frac(uv);
f = f * f * (3.0 - 2.0 * f);
uv = abs(frac(uv) - 0.5);
float2 c0 = i + float2(0.0, 0.0);
float2 c1 = i + float2(1.0, 0.0);
float2 c2 = i + float2(0.0, 1.0);
float2 c3 = i + float2(1.0, 1.0);
float r0; Hash_LegacySine_2_1_float(c0, r0);
float r1; Hash_LegacySine_2_1_float(c1, r1);
float r2; Hash_LegacySine_2_1_float(c2, r2);
float r3; Hash_LegacySine_2_1_float(c3, r3);
float bottomOfGrid = lerp(r0, r1, f.x);
float topOfGrid = lerp(r2, r3, f.x);
float t = lerp(bottomOfGrid, topOfGrid, f.y);
return t;
}

void Unity_SimpleNoise_LegacySine_float(float2 UV, float Scale, out float Out)
{
float freq, amp;
Out = 0.0f;
freq = pow(2.0, float(0));
amp = pow(0.5, float(3-0));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
freq = pow(2.0, float(1));
amp = pow(0.5, float(3-1));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
freq = pow(2.0, float(2));
amp = pow(0.5, float(3-2));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
}

void Unity_Remap_float4(float4 In, float2 InMinMax, float2 OutMinMax, out float4 Out)
{
    Out = OutMinMax.x + (In - InMinMax.x) * (OutMinMax.y - OutMinMax.x) / (InMinMax.y - InMinMax.x);
}

void Unity_OneMinus_float(float In, out float Out)
{
    Out = 1 - In;
}

void Unity_Remap_float(float In, float2 InMinMax, float2 OutMinMax, out float Out)
{
    Out = OutMinMax.x + (In - InMinMax.x) * (OutMinMax.y - OutMinMax.x) / (InMinMax.y - InMinMax.x);
}

void Unity_Smoothstep_float(float Edge1, float Edge2, float In, out float Out)
{
    Out = smoothstep(Edge1, Edge2, In);
}

struct Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float
{
};

void SG_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float(float _In, float _Falloff, float _Dissolve_Amount, Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float IN, out float Out_1)
{
float _Property_eeee8a2874344100a20b0b4ea6f4baf7_Out_0_Float = _Dissolve_Amount;
float _Property_717f2d0a8b7548eba2a5c2d0682014a1_Out_0_Float = _Falloff;
float _Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float;
Unity_Subtract_float(float(0), _Property_717f2d0a8b7548eba2a5c2d0682014a1_Out_0_Float, _Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float);
float2 _Vector2_c594585d26104f1ebe2f74b30c3ddb15_Out_0_Vector2 = float2(_Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float, float(1));
float _Remap_b80cca194eed47779f695ee884a85873_Out_3_Float;
Unity_Remap_float(_Property_eeee8a2874344100a20b0b4ea6f4baf7_Out_0_Float, float2 (0, 1), _Vector2_c594585d26104f1ebe2f74b30c3ddb15_Out_0_Vector2, _Remap_b80cca194eed47779f695ee884a85873_Out_3_Float);
float _Property_5b830bd97ed34d2e88f77a80085ac278_Out_0_Float = _Falloff;
float _Add_482a802368b0454faa11641076ab77d1_Out_2_Float;
Unity_Add_float(_Remap_b80cca194eed47779f695ee884a85873_Out_3_Float, _Property_5b830bd97ed34d2e88f77a80085ac278_Out_0_Float, _Add_482a802368b0454faa11641076ab77d1_Out_2_Float);
float _Property_e26c36e394fc4b46b5ea2114eb5a6ec7_Out_0_Float = _In;
float _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float;
Unity_Smoothstep_float(_Remap_b80cca194eed47779f695ee884a85873_Out_3_Float, _Add_482a802368b0454faa11641076ab77d1_Out_2_Float, _Property_e26c36e394fc4b46b5ea2114eb5a6ec7_Out_0_Float, _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float);
Out_1 = _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float;
}

// Custom interpolators pre vertex
/* WARNING: $splice Could not find named fragment 'CustomInterpolatorPreVertex' */

// Graph Vertex
struct VertexDescription
{
float3 Position;
float3 Normal;
float3 Tangent;
};

VertexDescription VertexDescriptionFunction(VertexDescriptionInputs IN)
{
VertexDescription description = (VertexDescription)0;
description.Position = IN.ObjectSpacePosition;
description.Normal = IN.ObjectSpaceNormal;
description.Tangent = IN.ObjectSpaceTangent;
return description;
}

// Custom interpolators, pre surface
#ifdef FEATURES_GRAPH_VERTEX
Varyings CustomInterpolatorPassThroughFunc(inout Varyings output, VertexDescription input)
{
return output;
}
#define CUSTOMINTERPOLATOR_VARYPASSTHROUGH_FUNC
#endif

// Graph Pixel
struct SurfaceDescription
{
float Alpha;
float AlphaClipThreshold;
};

SurfaceDescription SurfaceDescriptionFunction(SurfaceDescriptionInputs IN)
{
SurfaceDescription surface = (SurfaceDescription)0;
float _Property_74bea09b6c0a4e5586f5e2d00e200623_Out_0_Boolean = _UseSoftParticle;
float _Property_61904ec801494966be93ba27127fce7e_Out_0_Float = _SoftParticlePow;
float _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float;
Unity_SceneDepth_Linear01_float(float4(IN.NDCPosition.xy, 0, 0), _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float);
float _Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float;
Unity_Multiply_float_float(_ProjectionParams.z, _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float, _Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float);
float4 _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4 = IN.ScreenPosition;
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_R_1_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[0];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_G_2_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[1];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_B_3_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[2];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_A_4_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[3];
float _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float;
Unity_Subtract_float(_Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float, _Split_f77cd0d2d4f64678b52b7adc02d420b0_A_4_Float, _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float);
float _Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float;
Unity_Multiply_float_float(_Property_61904ec801494966be93ba27127fce7e_Out_0_Float, _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float, _Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float);
float _Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float;
Unity_Saturate_float(_Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float, _Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float);
float _Property_98dc79c8e12a428eaf567711ed6f86f7_Out_0_Boolean = _Use_Gradient_Mask;
float _Property_21d826a222d74a1a955da1f10c9ee4dc_Out_0_Boolean = _UseCustomdata_Color;
float4 _UV_002ecb90ef904b5bb2b09e93640a43f0_Out_0_Vector4 = IN.uv1;
float4 _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4;
Unity_Branch_float4(_Property_21d826a222d74a1a955da1f10c9ee4dc_Out_0_Boolean, _UV_002ecb90ef904b5bb2b09e93640a43f0_Out_0_Vector4, IN.VertexColor, _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4);
float _Split_b3c01ec7b87b479899d21e41a78e7b89_R_1_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[0];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_G_2_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[1];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_B_3_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[2];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[3];
float _Property_a7554ab79dc8436ba68dfdd6f54cad7f_Out_0_Boolean = _UseAlphaChannel;
float _Property_c377ab22cf2f48c8abf31b2672a1acc4_Out_0_Boolean = _Toon;
UnityTexture2D _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_MaskTex, sampler_MaskTex, _MaskTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_d017a47dbf4e47e3aabb8221f86e5f24_Out_0_Float = _MaskTexRot;
float2 _Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_d017a47dbf4e47e3aabb8221f86e5f24_Out_0_Float, _Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2);
float2 _Property_2588eefa81294092a6174b97eda30aa0_Out_0_Vector2 = _MaskScroll;
float2 _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_2588eefa81294092a6174b97eda30aa0_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2);
float2 _TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2, float2 (1, 1), _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2, _TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2);
float _Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean = _UseCustomdataOffset;
float4 _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4 = IN.uv2;
float _Split_1b9ffeef96544725af034fe0699fffc5_R_1_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[0];
float _Split_1b9ffeef96544725af034fe0699fffc5_G_2_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[1];
float _Split_1b9ffeef96544725af034fe0699fffc5_B_3_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[2];
float _Split_1b9ffeef96544725af034fe0699fffc5_A_4_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[3];
float2 _Vector2_f4e0efdb2d6c4bd280661b52bf21530a_Out_0_Vector2 = float2(_Split_1b9ffeef96544725af034fe0699fffc5_R_1_Float, _Split_1b9ffeef96544725af034fe0699fffc5_G_2_Float);
float2 _Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2;
Unity_Branch_float2(_Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean, _Vector2_f4e0efdb2d6c4bd280661b52bf21530a_Out_0_Vector2, float2(0, 0), _Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2);
float2 _Property_02b1275544464aa081b810145f8d9590_Out_0_Vector2 = _Offset;
float2 _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2;
Unity_Add_float2(_Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2, _Property_02b1275544464aa081b810145f8d9590_Out_0_Vector2, _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2);
float2 _TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2;
Unity_TilingAndOffset_float(_TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2, float2 (1, 1), _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2, _TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2);
float4 _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.tex, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.samplerstate, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2) );
if (_Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_R_4_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.r;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_G_5_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.g;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_B_6_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.b;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_A_7_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.a;
UnityTexture2D _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_SubmaskTex, sampler_SubmaskTex, _SubmaskTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_378014711c614e6ba1a5b59df6bf6657_Out_0_Float = _SubmaskRot;
float2 _Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_378014711c614e6ba1a5b59df6bf6657_Out_0_Float, _Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2);
float2 _Property_836b556b993247a998702deac2e7c531_Out_0_Vector2 = _SubmaskScroll;
float2 _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_836b556b993247a998702deac2e7c531_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2);
float2 _TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2, float2 (1, 1), _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2, _TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2);
float2 _Property_1ea177c0f63942b88e51f81212bc5bb6_Out_0_Vector2 = _SubmaskOffset;
float2 _Vector2_cb72f534165e4b70b2b89d8954e2ec05_Out_0_Vector2 = float2(_Split_1b9ffeef96544725af034fe0699fffc5_B_3_Float, _Split_1b9ffeef96544725af034fe0699fffc5_A_4_Float);
float2 _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2;
Unity_Branch_float2(_Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean, _Vector2_cb72f534165e4b70b2b89d8954e2ec05_Out_0_Vector2, float2(0, 0), _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2);
float2 _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2;
Unity_Add_float2(_Property_1ea177c0f63942b88e51f81212bc5bb6_Out_0_Vector2, _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2, _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2);
float2 _TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2;
Unity_TilingAndOffset_float(_TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2, float2 (1, 1), _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2, _TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2);
float4 _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.tex, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.samplerstate, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2) );
if (_Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_R_4_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.r;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_G_5_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.g;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_B_6_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.b;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_A_7_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.a;
float4 _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4;
Unity_Multiply_float4_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4);
float4 _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4;
Unity_Add_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4);
float4 _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4;
Unity_Subtract_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4);
#if defined(_BLENDBETWEENMASK_MULTIPLY)
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4;
#elif defined(_BLENDBETWEENMASK_ADD)
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4;
#else
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4;
#endif
float4 _Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4;
Unity_Saturate_float4(_BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4, _Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4);
float _Property_7423ef7feb044b2687c32b7754590106_Out_0_Float = _MaskPower;
float _Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float;
Unity_Add_float(_Property_7423ef7feb044b2687c32b7754590106_Out_0_Float, float(1), _Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float);
float4 _Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4;
Unity_Power_float4(_Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4, (_Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float.xxxx), _Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4);
float4 _Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4;
Unity_Saturate_float4(_Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4, _Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4);
UnityTexture2D _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D = UnityBuildTexture2DStructInternal(Texture2D_3df04dddeab4420c8fa2aaeef72bcb87, samplerTexture2D_3df04dddeab4420c8fa2aaeef72bcb87, Texture2D_3df04dddeab4420c8fa2aaeef72bcb87_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float2 _Property_7f5e82079e1e49bea5f5356fdf062f04_Out_0_Vector2 = _Scroll;
float2 _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_7f5e82079e1e49bea5f5356fdf062f04_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2);
float2 _TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2;
Unity_TilingAndOffset_float(IN.uv0.xy, float2 (1, 1), _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2, _TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2);
float _Property_dd88f0652b1448bd8b052955022cc986_Out_0_Float = _MainTexRotation;
float2 _Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2;
Unity_Rotate_Degrees_float(_TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2, float2 (0.5, 0.5), _Property_dd88f0652b1448bd8b052955022cc986_Out_0_Float, _Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2);
float2 _Property_44f61f7ccb41402796dfc20f9c35e89e_Out_0_Vector2 = _MainTexTiling;
float2 _Property_ac4592a5cc424fb98f7b8da25a7b6f20_Out_0_Vector2 = _MainTexOffset;
float2 _TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2, _Property_44f61f7ccb41402796dfc20f9c35e89e_Out_0_Vector2, _Property_ac4592a5cc424fb98f7b8da25a7b6f20_Out_0_Vector2, _TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2);
float4 _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.tex, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.samplerstate, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2) );
if (_Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_R_4_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.r;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_G_5_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.g;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_B_6_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.b;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_A_7_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.a;
float4 _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4;
Unity_Multiply_float4_float4(_Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4, _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4, _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4);
float _Split_653e4b7cde284a78b94cf0079077ca09_R_1_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[0];
float _Split_653e4b7cde284a78b94cf0079077ca09_G_2_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[1];
float _Split_653e4b7cde284a78b94cf0079077ca09_B_3_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[2];
float _Split_653e4b7cde284a78b94cf0079077ca09_A_4_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[3];
float _Property_69f24095e2334d82986d6b05968d2ef7_Out_0_Float = _Toonstep;
float _Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float;
Unity_Posterize_float(_Split_653e4b7cde284a78b94cf0079077ca09_R_1_Float, _Property_69f24095e2334d82986d6b05968d2ef7_Out_0_Float, _Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float);
float4 _Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4;
Unity_Branch_float4(_Property_c377ab22cf2f48c8abf31b2672a1acc4_Out_0_Boolean, (_Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float.xxxx), _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4, _Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4);
float4 _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4;
Unity_Saturate_float4(_Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4, _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4);
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_R_1_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[0];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_G_2_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[1];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_B_3_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[2];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_A_4_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[3];
float4 _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4;
Unity_Branch_float4(_Property_a7554ab79dc8436ba68dfdd6f54cad7f_Out_0_Boolean, (_Split_e63cbbf3368745b49b3db5ebfefabbeb_A_4_Float.xxxx), _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4, _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4);
float _Property_ab2f79898b7e4d1c80725a69010751cd_Out_0_Boolean = _OneMinus;
UnityTexture2D _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_GradientTex, sampler_GradientTex, _GradientTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_f7fc5ac30ced494baa7f02e22d333281_Out_0_Float = _Rotation;
float2 _Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_f7fc5ac30ced494baa7f02e22d333281_Out_0_Float, _Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2);
float2 _Property_fb375985bd0c4fb7ba567320235aabd1_Out_0_Vector2 = _Gradient_tiling;
float2 _Property_52e37ebec4b749e8a130a3cf927fbe97_Out_0_Vector2 = _Gradient_Offset;
float2 _TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2, _Property_fb375985bd0c4fb7ba567320235aabd1_Out_0_Vector2, _Property_52e37ebec4b749e8a130a3cf927fbe97_Out_0_Vector2, _TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2);
float4 _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.tex, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.samplerstate, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2) );
if (_Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_R_4_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.r;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_G_5_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.g;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_B_6_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.b;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_A_7_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.a;
float4 _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4;
Unity_OneMinus_float4(_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4);
float4 _Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4;
Unity_Branch_float4(_Property_ab2f79898b7e4d1c80725a69010751cd_Out_0_Boolean, _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4, _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4);
float _Property_9fba70ce4dc9465a81f0e5d4ec154bd9_Out_0_Float = _GradientMaskPower;
float _Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float;
Unity_Add_float(_Property_9fba70ce4dc9465a81f0e5d4ec154bd9_Out_0_Float, float(1), _Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float);
float4 _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4;
Unity_Power_float4(_Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4, (_Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float.xxxx), _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4);
float4 _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4, _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4);
float4 _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4;
Unity_Multiply_float4_float4((_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float.xxxx), _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4, _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4);
float4 _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4;
Unity_Multiply_float4_float4((_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float.xxxx), _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4);
float4 _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4;
Unity_Branch_float4(_Property_98dc79c8e12a428eaf567711ed6f86f7_Out_0_Boolean, _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4, _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4, _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4);
float _Property_4b0c67c7105f4f0e83e12e082532a857_Out_0_Boolean = _Use_Gradient_Mask;
float _Property_5f65b13c50194581b82fcadceb6d56c1_Out_0_Float = _DissolveStr;
float _Property_8a8b8fa7eb644e639f11fcd4fb4ed084_Out_0_Boolean = _Use_Dissolve_Tex;
float _Property_30c9ef22356f487b846873e7de53ae2b_Out_0_Boolean = _Dissolve_Tex_Oneminus;
UnityTexture2D _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_DissolveTex, sampler_DissolveTex, _DissolveTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_19e97d6d8b6749a8a1b96eccfa2d0759_Out_0_Float = _DissovleTexRot;
float2 _Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_19e97d6d8b6749a8a1b96eccfa2d0759_Out_0_Float, _Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2);
float2 _Property_3a64af798e3b4e4ca408f03fc819cecd_Out_0_Vector2 = _Dissolve_Tiling;
float2 _Property_47120f0871f147faa98c3721be37e752_Out_0_Vector2 = _Dissolve_Scroll;
float2 _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2;
Unity_Multiply_float2_float2((IN.TimeParameters.x.xx), _Property_47120f0871f147faa98c3721be37e752_Out_0_Vector2, _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2);
float2 _TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2, _Property_3a64af798e3b4e4ca408f03fc819cecd_Out_0_Vector2, _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2, _TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2);
float4 _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.tex, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.samplerstate, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2) );
if (_Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_R_4_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.r;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_G_5_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.g;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_B_6_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.b;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_A_7_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.a;
float4 _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4;
Unity_OneMinus_float4(_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4);
float4 _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4;
Unity_Branch_float4(_Property_30c9ef22356f487b846873e7de53ae2b_Out_0_Boolean, _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4, _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4);
float _Property_f99515c608734f36846c4e926e9306af_Out_0_Float = _Simple_Noise_Scale;
float _SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float;
Unity_SimpleNoise_LegacySine_float(_TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2, _Property_f99515c608734f36846c4e926e9306af_Out_0_Float, _SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float);
float4 _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4;
Unity_Branch_float4(_Property_8a8b8fa7eb644e639f11fcd4fb4ed084_Out_0_Boolean, _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4, (_SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float.xxxx), _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4);
float4 _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4;
Unity_Multiply_float4_float4((_Property_5f65b13c50194581b82fcadceb6d56c1_Out_0_Float.xxxx), _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4, _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4);
float4 _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4;
Unity_Multiply_float4_float4(_Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4, _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4, _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4);
float4 _Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4;
Unity_Branch_float4(_Property_4b0c67c7105f4f0e83e12e082532a857_Out_0_Boolean, _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4, _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4, _Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4);
float4 _Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4;
Unity_Remap_float4(_Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4, float2 (0, 1), float2 (0.2, 0.9), _Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4);
float _Property_8c09dd5e25c243a2bb85094a1882ff8a_Out_0_Float = _Dissolve_Falloff;
float _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float;
Unity_OneMinus_float(_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float, _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float);
Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839;
float _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float;
SG_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float((_Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4).x, _Property_8c09dd5e25c243a2bb85094a1882ff8a_Out_0_Float, _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float, _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839, _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float);
float4 _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, (_DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float.xxxx), _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4);
float4 _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4, _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4, _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4);
#if defined(_ALPHA_USEALPHAFADE)
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4;
#elif defined(_ALPHA_USEDISSOLVE)
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4;
#else
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4;
#endif
float4 _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4;
Unity_Multiply_float4_float4((_Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float.xxxx), _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4, _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4);
float4 _Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4;
Unity_Branch_float4(_Property_74bea09b6c0a4e5586f5e2d00e200623_Out_0_Boolean, _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4, _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4, _Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4);
float _Property_0485d8daa98d40448b661182c4136d83_Out_0_Float = _Opacity;
float4 _Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4, (_Property_0485d8daa98d40448b661182c4136d83_Out_0_Float.xxxx), _Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4);
float4 _Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4;
Unity_Saturate_float4(_Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4, _Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4);
surface.Alpha = (_Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4).x;
surface.AlphaClipThreshold = float(0);
return surface;
}

// --------------------------------------------------
// Build Graph Inputs

VertexDescriptionInputs BuildVertexDescriptionInputs(Attributes input)
{
    VertexDescriptionInputs output;
    ZERO_INITIALIZE(VertexDescriptionInputs, output);

    output.ObjectSpaceNormal =                          input.normalOS;
    output.ObjectSpaceTangent =                         input.tangentOS.xyz;
    output.ObjectSpacePosition =                        input.positionOS;
#if UNITY_ANY_INSTANCING_ENABLED
#else // TODO: XR support for procedural instancing because in this case UNITY_ANY_INSTANCING_ENABLED is not defined and instanceID is incorrect.
#endif

    return output;
}
SurfaceDescriptionInputs BuildSurfaceDescriptionInputs(Varyings input)
{
    SurfaceDescriptionInputs output;
    ZERO_INITIALIZE(SurfaceDescriptionInputs, output);

    





    output.WorldSpacePosition = input.positionWS;
    output.ScreenPosition = ComputeScreenPos(TransformWorldToHClip(input.positionWS), _ProjectionParams.x);

    #if UNITY_UV_STARTS_AT_TOP
    output.PixelPosition = float2(input.positionCS.x, (_ProjectionParams.x < 0) ? (_ScreenParams.y - input.positionCS.y) : input.positionCS.y);
    #else
    output.PixelPosition = float2(input.positionCS.x, (_ProjectionParams.x > 0) ? (_ScreenParams.y - input.positionCS.y) : input.positionCS.y);
    #endif

    output.NDCPosition = output.PixelPosition.xy / _ScreenParams.xy;
    output.NDCPosition.y = 1.0f - output.NDCPosition.y;

    output.uv0 = input.texCoord0;
    output.uv1 = input.texCoord1;
    output.uv2 = input.texCoord2;
    output.VertexColor = input.color;
#if UNITY_ANY_INSTANCING_ENABLED
#else // TODO: XR support for procedural instancing because in this case UNITY_ANY_INSTANCING_ENABLED is not defined and instanceID is incorrect.
#endif
    output.TimeParameters = _TimeParameters.xyz; // This is mainly for LW as HD overwrite this value
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
#define BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN output.FaceSign =                    IS_FRONT_VFACE(input.cullFace, true, false);
#else
#define BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN
#endif
#undef BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN

        return output;
}

void BuildAppDataFull(Attributes attributes, VertexDescription vertexDescription, inout appdata_full result)
{
    result.vertex     = float4(attributes.positionOS, 1);
    result.tangent    = attributes.tangentOS;
    result.normal     = attributes.normalOS;
    result.texcoord   = attributes.uv0;
    result.texcoord1  = attributes.uv1;
    result.texcoord2  = attributes.uv2;
    result.color      = attributes.color;
    result.vertex     = float4(vertexDescription.Position, 1);
    result.normal     = vertexDescription.Normal;
    result.tangent    = float4(vertexDescription.Tangent, 0);
    #if UNITY_ANY_INSTANCING_ENABLED
    #endif
}

void VaryingsToSurfaceVertex(Varyings varyings, inout v2f_surf result)
{
    result.pos = varyings.positionCS;
    result.worldPos = varyings.positionWS;
    // World Tangent isn't an available input on v2f_surf


    #if UNITY_ANY_INSTANCING_ENABLED
    #endif
    #if UNITY_SHOULD_SAMPLE_SH
    #if !defined(LIGHTMAP_ON)
    #endif
    #endif
    #if defined(LIGHTMAP_ON)
    #endif
    #ifdef VARYINGS_NEED_FOG_AND_VERTEX_LIGHT
        result.fogCoord = varyings.fogFactorAndVertexLight.x;
        COPY_TO_LIGHT_COORDS(result, varyings.fogFactorAndVertexLight.yzw);
    #endif

    DEFAULT_UNITY_TRANSFER_VERTEX_OUTPUT_STEREO(varyings, result);
}

void SurfaceVertexToVaryings(v2f_surf surfVertex, inout Varyings result)
{
    result.positionCS = surfVertex.pos;
    result.positionWS = surfVertex.worldPos;
    // viewDirectionWS is never filled out in the legacy pass' function. Always use the value computed by SRP
    // World Tangent isn't an available input on v2f_surf

    #if UNITY_ANY_INSTANCING_ENABLED
    #endif
    #if UNITY_SHOULD_SAMPLE_SH
    #if !defined(LIGHTMAP_ON)
    #endif
    #endif
    #if defined(LIGHTMAP_ON)
    #endif
    #ifdef VARYINGS_NEED_FOG_AND_VERTEX_LIGHT
        result.fogFactorAndVertexLight.x = surfVertex.fogCoord;
        COPY_FROM_LIGHT_COORDS(result.fogFactorAndVertexLight.yzw, surfVertex);
    #endif

    DEFAULT_UNITY_TRANSFER_VERTEX_OUTPUT_STEREO(surfVertex, result);
}

// --------------------------------------------------
// Main

#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/Editor/ShaderGraph/Includes/ShaderPass.hlsl"
#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/Editor/ShaderGraph/Includes/Varyings.hlsl"
#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/Editor/ShaderGraph/Includes/DepthOnlyPass.hlsl"

ENDHLSL
}
Pass
{
    Name "ScenePickingPass"
    Tags
    {
        "LightMode" = "Picking"
    }

// Render State
Cull Off

// Debug
// <None>

// --------------------------------------------------
// Pass

HLSLPROGRAM

// Pragmas
#pragma target 3.0
#pragma multi_compile_instancing
#pragma vertex vert
#pragma fragment frag

// Keywords
// PassKeywords: <None>
#pragma shader_feature_local _ALPHA_USEALPHAFADE _ALPHA_USEDISSOLVE _ALPHA_USEBOTH
#pragma shader_feature_local _BLENDBETWEENMASK_MULTIPLY _BLENDBETWEENMASK_ADD _BLENDBETWEENMASK_SUBTRACT

#if defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_0
#elif defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_1
#elif defined(_ALPHA_USEALPHAFADE) && defined(_BLENDBETWEENMASK_SUBTRACT)
#define KEYWORD_PERMUTATION_2
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_3
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_4
#elif defined(_ALPHA_USEDISSOLVE) && defined(_BLENDBETWEENMASK_SUBTRACT)
#define KEYWORD_PERMUTATION_5
#elif defined(_ALPHA_USEBOTH) && defined(_BLENDBETWEENMASK_MULTIPLY)
#define KEYWORD_PERMUTATION_6
#elif defined(_ALPHA_USEBOTH) && defined(_BLENDBETWEENMASK_ADD)
#define KEYWORD_PERMUTATION_7
#else
#define KEYWORD_PERMUTATION_8
#endif


// Defines
#define ATTRIBUTES_NEED_NORMAL
#define ATTRIBUTES_NEED_TANGENT
#define ATTRIBUTES_NEED_TEXCOORD0
#define ATTRIBUTES_NEED_TEXCOORD1
#define ATTRIBUTES_NEED_TEXCOORD2
#define ATTRIBUTES_NEED_COLOR
#define VARYINGS_NEED_POSITION_WS
#define VARYINGS_NEED_TEXCOORD0
#define VARYINGS_NEED_TEXCOORD1
#define VARYINGS_NEED_TEXCOORD2
#define VARYINGS_NEED_COLOR
#define FEATURES_GRAPH_VERTEX
/* WARNING: $splice Could not find named fragment 'PassInstancing' */
#define SHADERPASS ScenePickingPass
#define BUILTIN_TARGET_API 1
#define SCENEPICKINGPASS 1
#define _BUILTIN_SURFACE_TYPE_TRANSPARENT 1
#define _BUILTIN_AlphaClip 1
#define _BUILTIN_ALPHATEST_ON 1
#define REQUIRE_DEPTH_TEXTURE
#ifdef _BUILTIN_SURFACE_TYPE_TRANSPARENT
#define _SURFACE_TYPE_TRANSPARENT _BUILTIN_SURFACE_TYPE_TRANSPARENT
#endif
#ifdef _BUILTIN_ALPHATEST_ON
#define _ALPHATEST_ON _BUILTIN_ALPHATEST_ON
#endif
#ifdef _BUILTIN_AlphaClip
#define _AlphaClip _BUILTIN_AlphaClip
#endif
#ifdef _BUILTIN_ALPHAPREMULTIPLY_ON
#define _ALPHAPREMULTIPLY_ON _BUILTIN_ALPHAPREMULTIPLY_ON
#endif


// custom interpolator pre-include
/* WARNING: $splice Could not find named fragment 'sgci_CustomInterpolatorPreInclude' */

// Includes
#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/ShaderLibrary/Shim/Shims.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Texture.hlsl"
#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/Editor/ShaderGraph/Includes/LegacySurfaceVertex.hlsl"
#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/ShaderLibrary/ShaderGraphFunctions.hlsl"

// --------------------------------------------------
// Structs and Packing

// custom interpolators pre packing
/* WARNING: $splice Could not find named fragment 'CustomInterpolatorPrePacking' */

struct Attributes
{
 float3 positionOS : POSITION;
 float3 normalOS : NORMAL;
 float4 tangentOS : TANGENT;
 float4 uv0 : TEXCOORD0;
 float4 uv1 : TEXCOORD1;
 float4 uv2 : TEXCOORD2;
 float4 color : COLOR;
#if UNITY_ANY_INSTANCING_ENABLED || defined(ATTRIBUTES_NEED_INSTANCEID)
 uint instanceID : INSTANCEID_SEMANTIC;
#endif
};
struct Varyings
{
 float4 positionCS : SV_POSITION;
 float3 positionWS;
 float4 texCoord0;
 float4 texCoord1;
 float4 texCoord2;
 float4 color;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
 uint instanceID : CUSTOM_INSTANCE_ID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
 uint stereoTargetEyeIndexAsBlendIdx0 : BLENDINDICES0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
 uint stereoTargetEyeIndexAsRTArrayIdx : SV_RenderTargetArrayIndex;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
 FRONT_FACE_TYPE cullFace : FRONT_FACE_SEMANTIC;
#endif
};
struct SurfaceDescriptionInputs
{
 float3 WorldSpacePosition;
 float4 ScreenPosition;
 float2 NDCPosition;
 float2 PixelPosition;
 float4 uv0;
 float4 uv1;
 float4 uv2;
 float4 VertexColor;
 float3 TimeParameters;
};
struct VertexDescriptionInputs
{
 float3 ObjectSpaceNormal;
 float3 ObjectSpaceTangent;
 float3 ObjectSpacePosition;
};
struct PackedVaryings
{
 float4 positionCS : SV_POSITION;
 float4 texCoord0 : INTERP0;
 float4 texCoord1 : INTERP1;
 float4 texCoord2 : INTERP2;
 float4 color : INTERP3;
 float3 positionWS : INTERP4;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
 uint instanceID : CUSTOM_INSTANCE_ID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
 uint stereoTargetEyeIndexAsBlendIdx0 : BLENDINDICES0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
 uint stereoTargetEyeIndexAsRTArrayIdx : SV_RenderTargetArrayIndex;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
 FRONT_FACE_TYPE cullFace : FRONT_FACE_SEMANTIC;
#endif
};

PackedVaryings PackVaryings (Varyings input)
{
PackedVaryings output;
ZERO_INITIALIZE(PackedVaryings, output);
output.positionCS = input.positionCS;
output.texCoord0.xyzw = input.texCoord0;
output.texCoord1.xyzw = input.texCoord1;
output.texCoord2.xyzw = input.texCoord2;
output.color.xyzw = input.color;
output.positionWS.xyz = input.positionWS;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
output.instanceID = input.instanceID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
output.stereoTargetEyeIndexAsBlendIdx0 = input.stereoTargetEyeIndexAsBlendIdx0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
output.stereoTargetEyeIndexAsRTArrayIdx = input.stereoTargetEyeIndexAsRTArrayIdx;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
output.cullFace = input.cullFace;
#endif
return output;
}

Varyings UnpackVaryings (PackedVaryings input)
{
Varyings output;
output.positionCS = input.positionCS;
output.texCoord0 = input.texCoord0.xyzw;
output.texCoord1 = input.texCoord1.xyzw;
output.texCoord2 = input.texCoord2.xyzw;
output.color = input.color.xyzw;
output.positionWS = input.positionWS.xyz;
#if UNITY_ANY_INSTANCING_ENABLED || defined(VARYINGS_NEED_INSTANCEID)
output.instanceID = input.instanceID;
#endif
#if (defined(UNITY_STEREO_MULTIVIEW_ENABLED)) || (defined(UNITY_STEREO_INSTANCING_ENABLED) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE)))
output.stereoTargetEyeIndexAsBlendIdx0 = input.stereoTargetEyeIndexAsBlendIdx0;
#endif
#if (defined(UNITY_STEREO_INSTANCING_ENABLED))
output.stereoTargetEyeIndexAsRTArrayIdx = input.stereoTargetEyeIndexAsRTArrayIdx;
#endif
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
output.cullFace = input.cullFace;
#endif
return output;
}


// --------------------------------------------------
// Graph

// Graph Properties
CBUFFER_START(UnityPerMaterial)
float4 Texture2D_3df04dddeab4420c8fa2aaeef72bcb87_TexelSize;
float _Emission;
float2 _MainTexTiling;
float2 _SubmaskScroll;
float _Dissolve_Falloff;
float2 _SubmaskOffset;
float4 _DissolveTex_TexelSize;
float2 _Dissolve_Scroll;
float2 _Dissolve_Tiling;
float _Use_Gradient_Mask;
float4 _GradientTex_TexelSize;
float2 _Gradient_Offset;
float2 _Gradient_tiling;
float _Rotation;
float _Use_Dissolve_Tex;
float _Simple_Noise_Scale;
float2 _Scroll;
float4 _MaskTex_TexelSize;
float2 _Offset;
float _OneMinus;
float _MainTexRotation;
float _Dissolve_Tex_Oneminus;
float2 _MainTexOffset;
float _MaskTexRot;
float _UseCustomdata_Color;
float _GradientMaskPower;
float _MaskPower;
float _Opacity;
float _UseSoftParticle;
float _SoftParticlePow;
float _DissovleTexRot;
float _DissolveStr;
float _Toon;
float _Toonstep;
float2 _MaskScroll;
float4 _SubmaskTex_TexelSize;
float _SubmaskRot;
float _UseCustomdataOffset;
float _EdgeWidth;
float4 _EdgeCol;
float _UseAlphaChannel;
       float4 _VfxStyleTint;
    float _VfxStyleBrightness, _VfxStyleSaturation, _VfxStyleStrength, _VfxBands;
    float _VfxEdgeThreshold, _VfxEdgeSoftness, _VfxGlow, _VfxRingWidth, _VfxPulse;
CBUFFER_END
#include "Assets/09.VisualEffects/Styling/Shaders/VfxGraphic.hlsl"


// Object and Global properties
SAMPLER(SamplerState_Linear_Repeat);
TEXTURE2D(Texture2D_3df04dddeab4420c8fa2aaeef72bcb87);
SAMPLER(samplerTexture2D_3df04dddeab4420c8fa2aaeef72bcb87);
TEXTURE2D(_DissolveTex);
SAMPLER(sampler_DissolveTex);
TEXTURE2D(_GradientTex);
SAMPLER(sampler_GradientTex);
TEXTURE2D(_MaskTex);
SAMPLER(sampler_MaskTex);
TEXTURE2D(_SubmaskTex);
SAMPLER(sampler_SubmaskTex);

// -- Property used by ScenePickingPass
#ifdef SCENEPICKINGPASS
float4 _SelectionID;
#endif

// -- Properties used by SceneSelectionPass
#ifdef SCENESELECTIONPASS
int _ObjectId;
int _PassValue;
#endif

// Graph Includes
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Hashes.hlsl"

// Graph Functions

void Unity_SceneDepth_Linear01_float(float4 UV, out float Out)
{
    Out = Linear01Depth(SHADERGRAPH_SAMPLE_SCENE_DEPTH(UV.xy), _ZBufferParams);
}

void Unity_Multiply_float_float(float A, float B, out float Out)
{
Out = A * B;
}

void Unity_Subtract_float(float A, float B, out float Out)
{
    Out = A - B;
}

void Unity_Saturate_float(float In, out float Out)
{
    Out = saturate(In);
}

void Unity_Branch_float4(float Predicate, float4 True, float4 False, out float4 Out)
{
    Out = Predicate ? True : False;
}

void Unity_Rotate_Degrees_float(float2 UV, float2 Center, float Rotation, out float2 Out)
{
    Rotation = Rotation * (3.1415926f/180.0f);
    UV -= Center;
    float s, c;
    sincos(Rotation, s, c);
    float3 r3 = float3(-s, c, s);
    float2 r1;
    r1.y = dot(UV, r3.xy);
    r1.x = dot(UV, r3.yz);
    Out = r1 + Center;
}

void Unity_Multiply_float2_float2(float2 A, float2 B, out float2 Out)
{
Out = A * B;
}

void Unity_TilingAndOffset_float(float2 UV, float2 Tiling, float2 Offset, out float2 Out)
{
    Out = UV * Tiling + Offset;
}

void Unity_Branch_float2(float Predicate, float2 True, float2 False, out float2 Out)
{
    Out = Predicate ? True : False;
}

void Unity_Add_float2(float2 A, float2 B, out float2 Out)
{
    Out = A + B;
}

void Unity_Multiply_float4_float4(float4 A, float4 B, out float4 Out)
{
Out = A * B;
}

void Unity_Add_float4(float4 A, float4 B, out float4 Out)
{
    Out = A + B;
}

void Unity_Subtract_float4(float4 A, float4 B, out float4 Out)
{
    Out = A - B;
}

void Unity_Saturate_float4(float4 In, out float4 Out)
{
    Out = saturate(In);
}

void Unity_Add_float(float A, float B, out float Out)
{
    Out = A + B;
}

void Unity_Power_float4(float4 A, float4 B, out float4 Out)
{
    Out = pow(A, B);
}

void Unity_Posterize_float(float In, float Steps, out float Out)
{
    Out = floor(In * Steps) / Steps;
}

void Unity_OneMinus_float4(float4 In, out float4 Out)
{
    Out = 1 - In;
}

float Unity_SimpleNoise_ValueNoise_LegacySine_float (float2 uv)
{
float2 i = floor(uv);
float2 f = frac(uv);
f = f * f * (3.0 - 2.0 * f);
uv = abs(frac(uv) - 0.5);
float2 c0 = i + float2(0.0, 0.0);
float2 c1 = i + float2(1.0, 0.0);
float2 c2 = i + float2(0.0, 1.0);
float2 c3 = i + float2(1.0, 1.0);
float r0; Hash_LegacySine_2_1_float(c0, r0);
float r1; Hash_LegacySine_2_1_float(c1, r1);
float r2; Hash_LegacySine_2_1_float(c2, r2);
float r3; Hash_LegacySine_2_1_float(c3, r3);
float bottomOfGrid = lerp(r0, r1, f.x);
float topOfGrid = lerp(r2, r3, f.x);
float t = lerp(bottomOfGrid, topOfGrid, f.y);
return t;
}

void Unity_SimpleNoise_LegacySine_float(float2 UV, float Scale, out float Out)
{
float freq, amp;
Out = 0.0f;
freq = pow(2.0, float(0));
amp = pow(0.5, float(3-0));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
freq = pow(2.0, float(1));
amp = pow(0.5, float(3-1));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
freq = pow(2.0, float(2));
amp = pow(0.5, float(3-2));
Out += Unity_SimpleNoise_ValueNoise_LegacySine_float(float2(UV.xy*(Scale/freq)))*amp;
}

void Unity_Remap_float4(float4 In, float2 InMinMax, float2 OutMinMax, out float4 Out)
{
    Out = OutMinMax.x + (In - InMinMax.x) * (OutMinMax.y - OutMinMax.x) / (InMinMax.y - InMinMax.x);
}

void Unity_OneMinus_float(float In, out float Out)
{
    Out = 1 - In;
}

void Unity_Remap_float(float In, float2 InMinMax, float2 OutMinMax, out float Out)
{
    Out = OutMinMax.x + (In - InMinMax.x) * (OutMinMax.y - OutMinMax.x) / (InMinMax.y - InMinMax.x);
}

void Unity_Smoothstep_float(float Edge1, float Edge2, float In, out float Out)
{
    Out = smoothstep(Edge1, Edge2, In);
}

struct Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float
{
};

void SG_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float(float _In, float _Falloff, float _Dissolve_Amount, Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float IN, out float Out_1)
{
float _Property_eeee8a2874344100a20b0b4ea6f4baf7_Out_0_Float = _Dissolve_Amount;
float _Property_717f2d0a8b7548eba2a5c2d0682014a1_Out_0_Float = _Falloff;
float _Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float;
Unity_Subtract_float(float(0), _Property_717f2d0a8b7548eba2a5c2d0682014a1_Out_0_Float, _Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float);
float2 _Vector2_c594585d26104f1ebe2f74b30c3ddb15_Out_0_Vector2 = float2(_Subtract_553fdba7e3ae460c95a468362a2fd439_Out_2_Float, float(1));
float _Remap_b80cca194eed47779f695ee884a85873_Out_3_Float;
Unity_Remap_float(_Property_eeee8a2874344100a20b0b4ea6f4baf7_Out_0_Float, float2 (0, 1), _Vector2_c594585d26104f1ebe2f74b30c3ddb15_Out_0_Vector2, _Remap_b80cca194eed47779f695ee884a85873_Out_3_Float);
float _Property_5b830bd97ed34d2e88f77a80085ac278_Out_0_Float = _Falloff;
float _Add_482a802368b0454faa11641076ab77d1_Out_2_Float;
Unity_Add_float(_Remap_b80cca194eed47779f695ee884a85873_Out_3_Float, _Property_5b830bd97ed34d2e88f77a80085ac278_Out_0_Float, _Add_482a802368b0454faa11641076ab77d1_Out_2_Float);
float _Property_e26c36e394fc4b46b5ea2114eb5a6ec7_Out_0_Float = _In;
float _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float;
Unity_Smoothstep_float(_Remap_b80cca194eed47779f695ee884a85873_Out_3_Float, _Add_482a802368b0454faa11641076ab77d1_Out_2_Float, _Property_e26c36e394fc4b46b5ea2114eb5a6ec7_Out_0_Float, _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float);
Out_1 = _Smoothstep_063df6106e9943e5a7ac72789152c201_Out_3_Float;
}

// Custom interpolators pre vertex
/* WARNING: $splice Could not find named fragment 'CustomInterpolatorPreVertex' */

// Graph Vertex
struct VertexDescription
{
float3 Position;
float3 Normal;
float3 Tangent;
};

VertexDescription VertexDescriptionFunction(VertexDescriptionInputs IN)
{
VertexDescription description = (VertexDescription)0;
description.Position = IN.ObjectSpacePosition;
description.Normal = IN.ObjectSpaceNormal;
description.Tangent = IN.ObjectSpaceTangent;
return description;
}

// Custom interpolators, pre surface
#ifdef FEATURES_GRAPH_VERTEX
Varyings CustomInterpolatorPassThroughFunc(inout Varyings output, VertexDescription input)
{
return output;
}
#define CUSTOMINTERPOLATOR_VARYPASSTHROUGH_FUNC
#endif

// Graph Pixel
struct SurfaceDescription
{
float Alpha;
float AlphaClipThreshold;
};

SurfaceDescription SurfaceDescriptionFunction(SurfaceDescriptionInputs IN)
{
SurfaceDescription surface = (SurfaceDescription)0;
float _Property_74bea09b6c0a4e5586f5e2d00e200623_Out_0_Boolean = _UseSoftParticle;
float _Property_61904ec801494966be93ba27127fce7e_Out_0_Float = _SoftParticlePow;
float _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float;
Unity_SceneDepth_Linear01_float(float4(IN.NDCPosition.xy, 0, 0), _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float);
float _Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float;
Unity_Multiply_float_float(_ProjectionParams.z, _SceneDepth_1d09d7808a4e4e78b1783e4d83caa44c_Out_1_Float, _Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float);
float4 _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4 = IN.ScreenPosition;
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_R_1_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[0];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_G_2_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[1];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_B_3_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[2];
float _Split_f77cd0d2d4f64678b52b7adc02d420b0_A_4_Float = _ScreenPosition_f34e2ad31954424ba5d015d2ee2d9666_Out_0_Vector4[3];
float _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float;
Unity_Subtract_float(_Multiply_39ee7b8b80c24d5d816c99086a9a8b4e_Out_2_Float, _Split_f77cd0d2d4f64678b52b7adc02d420b0_A_4_Float, _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float);
float _Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float;
Unity_Multiply_float_float(_Property_61904ec801494966be93ba27127fce7e_Out_0_Float, _Subtract_99d505c96f1746bd858c6148a0bc45cc_Out_2_Float, _Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float);
float _Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float;
Unity_Saturate_float(_Multiply_0457f95665d74ad8b0386683c4567dce_Out_2_Float, _Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float);
float _Property_98dc79c8e12a428eaf567711ed6f86f7_Out_0_Boolean = _Use_Gradient_Mask;
float _Property_21d826a222d74a1a955da1f10c9ee4dc_Out_0_Boolean = _UseCustomdata_Color;
float4 _UV_002ecb90ef904b5bb2b09e93640a43f0_Out_0_Vector4 = IN.uv1;
float4 _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4;
Unity_Branch_float4(_Property_21d826a222d74a1a955da1f10c9ee4dc_Out_0_Boolean, _UV_002ecb90ef904b5bb2b09e93640a43f0_Out_0_Vector4, IN.VertexColor, _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4);
float _Split_b3c01ec7b87b479899d21e41a78e7b89_R_1_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[0];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_G_2_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[1];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_B_3_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[2];
float _Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float = _Branch_2483f6f430f84f66b1edb9653e5a56a8_Out_3_Vector4[3];
float _Property_a7554ab79dc8436ba68dfdd6f54cad7f_Out_0_Boolean = _UseAlphaChannel;
float _Property_c377ab22cf2f48c8abf31b2672a1acc4_Out_0_Boolean = _Toon;
UnityTexture2D _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_MaskTex, sampler_MaskTex, _MaskTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_d017a47dbf4e47e3aabb8221f86e5f24_Out_0_Float = _MaskTexRot;
float2 _Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_d017a47dbf4e47e3aabb8221f86e5f24_Out_0_Float, _Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2);
float2 _Property_2588eefa81294092a6174b97eda30aa0_Out_0_Vector2 = _MaskScroll;
float2 _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_2588eefa81294092a6174b97eda30aa0_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2);
float2 _TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_65ba7fd1ed944c749db67935525fc3f4_Out_3_Vector2, float2 (1, 1), _Multiply_bfc49848b9ce49cfb038612f58e1a9a5_Out_2_Vector2, _TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2);
float _Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean = _UseCustomdataOffset;
float4 _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4 = IN.uv2;
float _Split_1b9ffeef96544725af034fe0699fffc5_R_1_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[0];
float _Split_1b9ffeef96544725af034fe0699fffc5_G_2_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[1];
float _Split_1b9ffeef96544725af034fe0699fffc5_B_3_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[2];
float _Split_1b9ffeef96544725af034fe0699fffc5_A_4_Float = _UV_2b6cd9636241477b94a7ac9397a09b3c_Out_0_Vector4[3];
float2 _Vector2_f4e0efdb2d6c4bd280661b52bf21530a_Out_0_Vector2 = float2(_Split_1b9ffeef96544725af034fe0699fffc5_R_1_Float, _Split_1b9ffeef96544725af034fe0699fffc5_G_2_Float);
float2 _Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2;
Unity_Branch_float2(_Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean, _Vector2_f4e0efdb2d6c4bd280661b52bf21530a_Out_0_Vector2, float2(0, 0), _Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2);
float2 _Property_02b1275544464aa081b810145f8d9590_Out_0_Vector2 = _Offset;
float2 _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2;
Unity_Add_float2(_Branch_6891f425a65c4b6180c0339addab3707_Out_3_Vector2, _Property_02b1275544464aa081b810145f8d9590_Out_0_Vector2, _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2);
float2 _TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2;
Unity_TilingAndOffset_float(_TilingAndOffset_e09573d7ddae4dd9b543b66a8c2d85f3_Out_3_Vector2, float2 (1, 1), _Add_9943fd29cdf940a8a7f11c7422bccdcd_Out_2_Vector2, _TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2);
float4 _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.tex, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.samplerstate, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_482a042b8d2846adaac791e70ee6779c_Out_3_Vector2) );
if (_Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _Property_ebf4fdafb5b14306aeb0802bcdb50ec9_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_R_4_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.r;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_G_5_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.g;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_B_6_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.b;
float _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_A_7_Float = _SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4.a;
UnityTexture2D _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_SubmaskTex, sampler_SubmaskTex, _SubmaskTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_378014711c614e6ba1a5b59df6bf6657_Out_0_Float = _SubmaskRot;
float2 _Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_378014711c614e6ba1a5b59df6bf6657_Out_0_Float, _Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2);
float2 _Property_836b556b993247a998702deac2e7c531_Out_0_Vector2 = _SubmaskScroll;
float2 _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_836b556b993247a998702deac2e7c531_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2);
float2 _TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_af4ff53ce410440b9aaa8055d9dcaa79_Out_3_Vector2, float2 (1, 1), _Multiply_7a78fa8840524731aa55abf47dcd09c0_Out_2_Vector2, _TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2);
float2 _Property_1ea177c0f63942b88e51f81212bc5bb6_Out_0_Vector2 = _SubmaskOffset;
float2 _Vector2_cb72f534165e4b70b2b89d8954e2ec05_Out_0_Vector2 = float2(_Split_1b9ffeef96544725af034fe0699fffc5_B_3_Float, _Split_1b9ffeef96544725af034fe0699fffc5_A_4_Float);
float2 _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2;
Unity_Branch_float2(_Property_12e36bd5ef80442fac2f6a60e53ece20_Out_0_Boolean, _Vector2_cb72f534165e4b70b2b89d8954e2ec05_Out_0_Vector2, float2(0, 0), _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2);
float2 _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2;
Unity_Add_float2(_Property_1ea177c0f63942b88e51f81212bc5bb6_Out_0_Vector2, _Branch_919c6d47340d498e853a2db9a8e743a0_Out_3_Vector2, _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2);
float2 _TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2;
Unity_TilingAndOffset_float(_TilingAndOffset_6c7dbd2c54e34e5cae23dd1b13cfebce_Out_3_Vector2, float2 (1, 1), _Add_326197ca981748c4b95541d7d60afb92_Out_2_Vector2, _TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2);
float4 _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.tex, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.samplerstate, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_808fc8c5333a463e9cfbaaf596098095_Out_3_Vector2) );
if (_Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Property_88214cfe53ba4f4f9e68315fc043e34a_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_R_4_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.r;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_G_5_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.g;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_B_6_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.b;
float _SampleTexture2D_ba022e0ae4be47babd17654247279133_A_7_Float = _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4.a;
float4 _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4;
Unity_Multiply_float4_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4);
float4 _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4;
Unity_Add_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4);
float4 _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4;
Unity_Subtract_float4(_SampleTexture2D_4a33173903564d5d9bcb081a58558f45_RGBA_0_Vector4, _SampleTexture2D_ba022e0ae4be47babd17654247279133_RGBA_0_Vector4, _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4);
#if defined(_BLENDBETWEENMASK_MULTIPLY)
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Multiply_89406af290804f9c9ea46caec8cd8869_Out_2_Vector4;
#elif defined(_BLENDBETWEENMASK_ADD)
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Add_fb61fdced5fb49419be2aa156cb3d307_Out_2_Vector4;
#else
float4 _BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4 = _Subtract_96e6d6a292c34badba987b17137feae6_Out_2_Vector4;
#endif
float4 _Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4;
Unity_Saturate_float4(_BlendBetweenMask_b1538f03c6ec4fc19c63fec80957b1e3_Out_0_Vector4, _Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4);
float _Property_7423ef7feb044b2687c32b7754590106_Out_0_Float = _MaskPower;
float _Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float;
Unity_Add_float(_Property_7423ef7feb044b2687c32b7754590106_Out_0_Float, float(1), _Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float);
float4 _Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4;
Unity_Power_float4(_Saturate_b2345a38ff7e489fa226a16a45f7af21_Out_1_Vector4, (_Add_b1fd6c513dd845a88ecea99955321e03_Out_2_Float.xxxx), _Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4);
float4 _Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4;
Unity_Saturate_float4(_Power_deac029f955d4bcfa53c4bf5d4cd6e5b_Out_2_Vector4, _Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4);
UnityTexture2D _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D = UnityBuildTexture2DStructInternal(Texture2D_3df04dddeab4420c8fa2aaeef72bcb87, samplerTexture2D_3df04dddeab4420c8fa2aaeef72bcb87, Texture2D_3df04dddeab4420c8fa2aaeef72bcb87_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float2 _Property_7f5e82079e1e49bea5f5356fdf062f04_Out_0_Vector2 = _Scroll;
float2 _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2;
Unity_Multiply_float2_float2(_Property_7f5e82079e1e49bea5f5356fdf062f04_Out_0_Vector2, (IN.TimeParameters.x.xx), _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2);
float2 _TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2;
Unity_TilingAndOffset_float(IN.uv0.xy, float2 (1, 1), _Multiply_1a62fe6415454a1a9b5505989fac00e7_Out_2_Vector2, _TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2);
float _Property_dd88f0652b1448bd8b052955022cc986_Out_0_Float = _MainTexRotation;
float2 _Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2;
Unity_Rotate_Degrees_float(_TilingAndOffset_d799c40135234c379a2fc97c50b51fd1_Out_3_Vector2, float2 (0.5, 0.5), _Property_dd88f0652b1448bd8b052955022cc986_Out_0_Float, _Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2);
float2 _Property_44f61f7ccb41402796dfc20f9c35e89e_Out_0_Vector2 = _MainTexTiling;
float2 _Property_ac4592a5cc424fb98f7b8da25a7b6f20_Out_0_Vector2 = _MainTexOffset;
float2 _TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_afd1afcf46d846188a4e3c81021fc686_Out_3_Vector2, _Property_44f61f7ccb41402796dfc20f9c35e89e_Out_0_Vector2, _Property_ac4592a5cc424fb98f7b8da25a7b6f20_Out_0_Vector2, _TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2);
float4 _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.tex, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.samplerstate, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_d443bd6caf134fcc9988e3e11153fd38_Out_3_Vector2) );
if (_Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4, _Property_d896c8e2df4b4c78bea017b1538e1b65_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_R_4_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.r;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_G_5_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.g;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_B_6_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.b;
float _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_A_7_Float = _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4.a;
float4 _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4;
Unity_Multiply_float4_float4(_Saturate_18c8b26c94384aae907b57c7fc802e70_Out_1_Vector4, _SampleTexture2D_de02d40aab764f3eb9d9f404ce4d63a6_RGBA_0_Vector4, _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4);
float _Split_653e4b7cde284a78b94cf0079077ca09_R_1_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[0];
float _Split_653e4b7cde284a78b94cf0079077ca09_G_2_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[1];
float _Split_653e4b7cde284a78b94cf0079077ca09_B_3_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[2];
float _Split_653e4b7cde284a78b94cf0079077ca09_A_4_Float = _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4[3];
float _Property_69f24095e2334d82986d6b05968d2ef7_Out_0_Float = _Toonstep;
float _Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float;
Unity_Posterize_float(_Split_653e4b7cde284a78b94cf0079077ca09_R_1_Float, _Property_69f24095e2334d82986d6b05968d2ef7_Out_0_Float, _Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float);
float4 _Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4;
Unity_Branch_float4(_Property_c377ab22cf2f48c8abf31b2672a1acc4_Out_0_Boolean, (_Posterize_4b4a19101d9b4ad7bcf810c247aba873_Out_2_Float.xxxx), _Multiply_17de46a81dd44e2399cde43b660fd87c_Out_2_Vector4, _Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4);
float4 _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4;
Unity_Saturate_float4(_Branch_b0d48022968f48d699331b8de1b9ff04_Out_3_Vector4, _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4);
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_R_1_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[0];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_G_2_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[1];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_B_3_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[2];
float _Split_e63cbbf3368745b49b3db5ebfefabbeb_A_4_Float = _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4[3];
float4 _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4;
Unity_Branch_float4(_Property_a7554ab79dc8436ba68dfdd6f54cad7f_Out_0_Boolean, (_Split_e63cbbf3368745b49b3db5ebfefabbeb_A_4_Float.xxxx), _Saturate_4c777443dab94d67816ae513aff1a367_Out_1_Vector4, _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4);
float _Property_ab2f79898b7e4d1c80725a69010751cd_Out_0_Boolean = _OneMinus;
UnityTexture2D _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_GradientTex, sampler_GradientTex, _GradientTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_f7fc5ac30ced494baa7f02e22d333281_Out_0_Float = _Rotation;
float2 _Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_f7fc5ac30ced494baa7f02e22d333281_Out_0_Float, _Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2);
float2 _Property_fb375985bd0c4fb7ba567320235aabd1_Out_0_Vector2 = _Gradient_tiling;
float2 _Property_52e37ebec4b749e8a130a3cf927fbe97_Out_0_Vector2 = _Gradient_Offset;
float2 _TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_656412faceaf492fb26c5326e4135345_Out_3_Vector2, _Property_fb375985bd0c4fb7ba567320235aabd1_Out_0_Vector2, _Property_52e37ebec4b749e8a130a3cf927fbe97_Out_0_Vector2, _TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2);
float4 _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.tex, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.samplerstate, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_9517110c39a5452c989280ab6a165ffa_Out_3_Vector2) );
if (_Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _Property_56bf3c4568f445669b50ff148a3f2fba_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_R_4_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.r;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_G_5_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.g;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_B_6_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.b;
float _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_A_7_Float = _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4.a;
float4 _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4;
Unity_OneMinus_float4(_SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4);
float4 _Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4;
Unity_Branch_float4(_Property_ab2f79898b7e4d1c80725a69010751cd_Out_0_Boolean, _OneMinus_234113df5ece485a8a3c60aaf5e57c52_Out_1_Vector4, _SampleTexture2D_8af4df53480d4b20bb76f2b1b784deb7_RGBA_0_Vector4, _Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4);
float _Property_9fba70ce4dc9465a81f0e5d4ec154bd9_Out_0_Float = _GradientMaskPower;
float _Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float;
Unity_Add_float(_Property_9fba70ce4dc9465a81f0e5d4ec154bd9_Out_0_Float, float(1), _Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float);
float4 _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4;
Unity_Power_float4(_Branch_2627405ccd6949c7a78a15083e20c71f_Out_3_Vector4, (_Add_21a3c90b117a4048a81fd5e8dd0cb1f0_Out_2_Float.xxxx), _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4);
float4 _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4, _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4);
float4 _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4;
Unity_Multiply_float4_float4((_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float.xxxx), _Multiply_487e90f3a54543acbbcc132b775d7fc0_Out_2_Vector4, _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4);
float4 _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4;
Unity_Multiply_float4_float4((_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float.xxxx), _Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4);
float4 _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4;
Unity_Branch_float4(_Property_98dc79c8e12a428eaf567711ed6f86f7_Out_0_Boolean, _Multiply_8ec3fb4cc85849d9bfc511810878aae3_Out_2_Vector4, _Multiply_4c662b04a7654e028814858b363b4c18_Out_2_Vector4, _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4);
float _Property_4b0c67c7105f4f0e83e12e082532a857_Out_0_Boolean = _Use_Gradient_Mask;
float _Property_5f65b13c50194581b82fcadceb6d56c1_Out_0_Float = _DissolveStr;
float _Property_8a8b8fa7eb644e639f11fcd4fb4ed084_Out_0_Boolean = _Use_Dissolve_Tex;
float _Property_30c9ef22356f487b846873e7de53ae2b_Out_0_Boolean = _Dissolve_Tex_Oneminus;
UnityTexture2D _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D = UnityBuildTexture2DStructInternal(_DissolveTex, sampler_DissolveTex, _DissolveTex_TexelSize, float4(1, 1, 0, 0), float4(0, 0, 0, 0));
float _Property_19e97d6d8b6749a8a1b96eccfa2d0759_Out_0_Float = _DissovleTexRot;
float2 _Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2;
Unity_Rotate_Degrees_float(IN.uv0.xy, float2 (0.5, 0.5), _Property_19e97d6d8b6749a8a1b96eccfa2d0759_Out_0_Float, _Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2);
float2 _Property_3a64af798e3b4e4ca408f03fc819cecd_Out_0_Vector2 = _Dissolve_Tiling;
float2 _Property_47120f0871f147faa98c3721be37e752_Out_0_Vector2 = _Dissolve_Scroll;
float2 _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2;
Unity_Multiply_float2_float2((IN.TimeParameters.x.xx), _Property_47120f0871f147faa98c3721be37e752_Out_0_Vector2, _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2);
float2 _TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2;
Unity_TilingAndOffset_float(_Rotate_ba1990049cec420f822c0a38c9489af3_Out_3_Vector2, _Property_3a64af798e3b4e4ca408f03fc819cecd_Out_0_Vector2, _Multiply_9584e02a7c64438886ff297e9059de68_Out_2_Vector2, _TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2);
float4 _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4 = SAMPLE_TEXTURE2D(_Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.tex, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.samplerstate, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.GetTransformedUV(_TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2) );
if (_Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.hdrDecode.x > 0)
_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4 = DecodeHDRSample(_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _Property_2841ea2e144d4d819926238b83bb6d35_Out_0_Texture2D.hdrDecode);
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_R_4_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.r;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_G_5_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.g;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_B_6_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.b;
float _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_A_7_Float = _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4.a;
float4 _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4;
Unity_OneMinus_float4(_SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4);
float4 _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4;
Unity_Branch_float4(_Property_30c9ef22356f487b846873e7de53ae2b_Out_0_Boolean, _OneMinus_090917cb16bf46f881406e93fb2a95f5_Out_1_Vector4, _SampleTexture2D_a306e2dfd3554510a3bbcba984c4751d_RGBA_0_Vector4, _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4);
float _Property_f99515c608734f36846c4e926e9306af_Out_0_Float = _Simple_Noise_Scale;
float _SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float;
Unity_SimpleNoise_LegacySine_float(_TilingAndOffset_5e2d0207e50a4fd0b73028a6ef57cfb6_Out_3_Vector2, _Property_f99515c608734f36846c4e926e9306af_Out_0_Float, _SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float);
float4 _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4;
Unity_Branch_float4(_Property_8a8b8fa7eb644e639f11fcd4fb4ed084_Out_0_Boolean, _Branch_97bb81659c5244a8baeff3e719d85f3c_Out_3_Vector4, (_SimpleNoise_5e283ef00e4248bb8bf69252c47ce3e6_Out_2_Float.xxxx), _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4);
float4 _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4;
Unity_Multiply_float4_float4((_Property_5f65b13c50194581b82fcadceb6d56c1_Out_0_Float.xxxx), _Branch_317362a1ce3e49bd87360ff50b84b351_Out_3_Vector4, _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4);
float4 _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4;
Unity_Multiply_float4_float4(_Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4, _Power_e26213e20a1f44c882178575842486bf_Out_2_Vector4, _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4);
float4 _Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4;
Unity_Branch_float4(_Property_4b0c67c7105f4f0e83e12e082532a857_Out_0_Boolean, _Multiply_a3fb41d27a33425bbcfe388c0616f2b9_Out_2_Vector4, _Multiply_55661405a9374cb4b9575ed0057a55bf_Out_2_Vector4, _Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4);
float4 _Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4;
Unity_Remap_float4(_Branch_c6a29e40fd5e4f98a46017dbf1a7f6c7_Out_3_Vector4, float2 (0, 1), float2 (0.2, 0.9), _Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4);
float _Property_8c09dd5e25c243a2bb85094a1882ff8a_Out_0_Float = _Dissolve_Falloff;
float _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float;
Unity_OneMinus_float(_Split_b3c01ec7b87b479899d21e41a78e7b89_A_4_Float, _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float);
Bindings_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839;
float _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float;
SG_DissolveFunction_9fd6a810711371f4aa81ce4f5d026b3e_float((_Remap_232b15fbaf2c4e26a45b3846e19162cf_Out_3_Vector4).x, _Property_8c09dd5e25c243a2bb85094a1882ff8a_Out_0_Float, _OneMinus_d2fe426850584f739ad315cd32b012a6_Out_1_Float, _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839, _DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float);
float4 _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_1f5a87139549457687b2571a7b8b1685_Out_3_Vector4, (_DissolveFunction_34deb7f8c8814f1894a369f72f6a3839_Out_1_Float.xxxx), _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4);
float4 _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4, _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4, _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4);
#if defined(_ALPHA_USEALPHAFADE)
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Branch_d9029ac19700489fb17c2e1abcedc3eb_Out_3_Vector4;
#elif defined(_ALPHA_USEDISSOLVE)
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Multiply_ded57302d15e4f4eb89a64a5156d4f61_Out_2_Vector4;
#else
float4 _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4 = _Multiply_a09abe68d5fd4d7f953633f7b1033045_Out_2_Vector4;
#endif
float4 _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4;
Unity_Multiply_float4_float4((_Saturate_02750f5ae25044b78bf478299ef66ec4_Out_1_Float.xxxx), _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4, _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4);
float4 _Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4;
Unity_Branch_float4(_Property_74bea09b6c0a4e5586f5e2d00e200623_Out_0_Boolean, _Multiply_87537d44c62e494fbd85f605001f2349_Out_2_Vector4, _Alpha_6b273b09d1a944208a09cbca426062ea_Out_0_Vector4, _Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4);
float _Property_0485d8daa98d40448b661182c4136d83_Out_0_Float = _Opacity;
float4 _Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4;
Unity_Multiply_float4_float4(_Branch_ef0924571bd94dbea06967d2fd09c1bd_Out_3_Vector4, (_Property_0485d8daa98d40448b661182c4136d83_Out_0_Float.xxxx), _Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4);
float4 _Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4;
Unity_Saturate_float4(_Multiply_a136e79a189340f58a0576a897d56b1d_Out_2_Vector4, _Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4);
surface.Alpha = (_Saturate_1f3f3e1179ec4895abf16f8912610ed0_Out_1_Vector4).x;
surface.AlphaClipThreshold = float(0);
return surface;
}

// --------------------------------------------------
// Build Graph Inputs

VertexDescriptionInputs BuildVertexDescriptionInputs(Attributes input)
{
    VertexDescriptionInputs output;
    ZERO_INITIALIZE(VertexDescriptionInputs, output);

    output.ObjectSpaceNormal =                          input.normalOS;
    output.ObjectSpaceTangent =                         input.tangentOS.xyz;
    output.ObjectSpacePosition =                        input.positionOS;
#if UNITY_ANY_INSTANCING_ENABLED
#else // TODO: XR support for procedural instancing because in this case UNITY_ANY_INSTANCING_ENABLED is not defined and instanceID is incorrect.
#endif

    return output;
}
SurfaceDescriptionInputs BuildSurfaceDescriptionInputs(Varyings input)
{
    SurfaceDescriptionInputs output;
    ZERO_INITIALIZE(SurfaceDescriptionInputs, output);

    





    output.WorldSpacePosition = input.positionWS;
    output.ScreenPosition = ComputeScreenPos(TransformWorldToHClip(input.positionWS), _ProjectionParams.x);

    #if UNITY_UV_STARTS_AT_TOP
    output.PixelPosition = float2(input.positionCS.x, (_ProjectionParams.x < 0) ? (_ScreenParams.y - input.positionCS.y) : input.positionCS.y);
    #else
    output.PixelPosition = float2(input.positionCS.x, (_ProjectionParams.x > 0) ? (_ScreenParams.y - input.positionCS.y) : input.positionCS.y);
    #endif

    output.NDCPosition = output.PixelPosition.xy / _ScreenParams.xy;
    output.NDCPosition.y = 1.0f - output.NDCPosition.y;

    output.uv0 = input.texCoord0;
    output.uv1 = input.texCoord1;
    output.uv2 = input.texCoord2;
    output.VertexColor = input.color;
#if UNITY_ANY_INSTANCING_ENABLED
#else // TODO: XR support for procedural instancing because in this case UNITY_ANY_INSTANCING_ENABLED is not defined and instanceID is incorrect.
#endif
    output.TimeParameters = _TimeParameters.xyz; // This is mainly for LW as HD overwrite this value
#if defined(SHADER_STAGE_FRAGMENT) && defined(VARYINGS_NEED_CULLFACE)
#define BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN output.FaceSign =                    IS_FRONT_VFACE(input.cullFace, true, false);
#else
#define BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN
#endif
#undef BUILD_SURFACE_DESCRIPTION_INPUTS_OUTPUT_FACESIGN

        return output;
}

void BuildAppDataFull(Attributes attributes, VertexDescription vertexDescription, inout appdata_full result)
{
    result.vertex     = float4(attributes.positionOS, 1);
    result.tangent    = attributes.tangentOS;
    result.normal     = attributes.normalOS;
    result.texcoord   = attributes.uv0;
    result.texcoord1  = attributes.uv1;
    result.texcoord2  = attributes.uv2;
    result.color      = attributes.color;
    result.vertex     = float4(vertexDescription.Position, 1);
    result.normal     = vertexDescription.Normal;
    result.tangent    = float4(vertexDescription.Tangent, 0);
    #if UNITY_ANY_INSTANCING_ENABLED
    #endif
}

void VaryingsToSurfaceVertex(Varyings varyings, inout v2f_surf result)
{
    result.pos = varyings.positionCS;
    result.worldPos = varyings.positionWS;
    // World Tangent isn't an available input on v2f_surf


    #if UNITY_ANY_INSTANCING_ENABLED
    #endif
    #if UNITY_SHOULD_SAMPLE_SH
    #if !defined(LIGHTMAP_ON)
    #endif
    #endif
    #if defined(LIGHTMAP_ON)
    #endif
    #ifdef VARYINGS_NEED_FOG_AND_VERTEX_LIGHT
        result.fogCoord = varyings.fogFactorAndVertexLight.x;
        COPY_TO_LIGHT_COORDS(result, varyings.fogFactorAndVertexLight.yzw);
    #endif

    DEFAULT_UNITY_TRANSFER_VERTEX_OUTPUT_STEREO(varyings, result);
}

void SurfaceVertexToVaryings(v2f_surf surfVertex, inout Varyings result)
{
    result.positionCS = surfVertex.pos;
    result.positionWS = surfVertex.worldPos;
    // viewDirectionWS is never filled out in the legacy pass' function. Always use the value computed by SRP
    // World Tangent isn't an available input on v2f_surf

    #if UNITY_ANY_INSTANCING_ENABLED
    #endif
    #if UNITY_SHOULD_SAMPLE_SH
    #if !defined(LIGHTMAP_ON)
    #endif
    #endif
    #if defined(LIGHTMAP_ON)
    #endif
    #ifdef VARYINGS_NEED_FOG_AND_VERTEX_LIGHT
        result.fogFactorAndVertexLight.x = surfVertex.fogCoord;
        COPY_FROM_LIGHT_COORDS(result.fogFactorAndVertexLight.yzw, surfVertex);
    #endif

    DEFAULT_UNITY_TRANSFER_VERTEX_OUTPUT_STEREO(surfVertex, result);
}

// --------------------------------------------------
// Main

#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/Editor/ShaderGraph/Includes/ShaderPass.hlsl"
#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/Editor/ShaderGraph/Includes/Varyings.hlsl"
#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/Editor/ShaderGraph/Includes/DepthOnlyPass.hlsl"

ENDHLSL
}
}



FallBack "Hidden/Shader Graph/FallbackError"
}