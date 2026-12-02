// Dedicated graphic adapter. Source: Assets/06.Materials/Player/SolarCometParticles/GlowParticle.shader
Shader "Team05/VFX/Graphic/ArrowFlash"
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
  _MainTex("Glow Mask (RGB)", 2D) = "white" {}
  [HDR] _Tint("HDR Tint", Color) = (1,0.78,0.3,1)
  _Intensity("Emission", Range(0,50)) = 6
  _CoreAmount("White-hot Core", Range(0,20)) = 4
  _CorePower("Core Falloff", Range(1,16)) = 6
  _Pulse("Pulse Amount", Range(0,1)) = 0.2
  _PulseSpeed("Pulse Speed", Float) = 12
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
  Pass
  {
   Name "Glow"
   Tags { "LightMode"="SRPDefaultUnlit" }
   Blend One One
   ZWrite Off
   ZTest LEqual
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
   CBUFFER_START(UnityPerMaterial)
    float4 _MainTex_ST;
    float4 _Tint;
    float _Intensity, _CoreAmount, _CorePower, _Pulse, _PulseSpeed;
       float4 _VfxStyleTint;
    float _VfxStyleBrightness, _VfxStyleSaturation, _VfxStyleStrength, _VfxBands;
    float _VfxEdgeThreshold, _VfxEdgeSoftness, _VfxGlow, _VfxRingWidth, _VfxPulse;
CBUFFER_END
#include "VfxGraphic.hlsl"
   struct Attributes {
    float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
   };
   struct Varyings {
    float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR;
    UNITY_VERTEX_OUTPUT_STEREO
   };
   Varyings vert(Attributes v) {
    Varyings o;
    UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
    o.uv = TRANSFORM_TEX(v.uv, _MainTex);
    o.color = v.color;
    return o;
   }
   half4 frag(Varyings i) : SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    // 텍스처에 알파가 없으므로 밝기를 마스크로 쓴다. 파티클 색의 알파(수명 곡선)가 전체 밝기를 조절한다.
    float mask = saturate(dot(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb, float3(0.3333, 0.3333, 0.3333)));
    mask = VfxContour(mask);
    float pulse = 1.0 - _Pulse * 0.5 + _Pulse * 0.5 * sin(_Time.y * _PulseSpeed);
    // 가장자리는 색, 중심은 1을 넘는 흰색(HDR)으로 번쩍이게 해 Bloom이 크게 퍼지도록 한다.
    float3 halo = _Tint.rgb * i.color.rgb * mask;
    float3 core = float3(1.0, 0.95, 0.8) * pow(mask, _CorePower) * _CoreAmount;
    float3 col = (halo * _Intensity + core) * pulse;
    // Additive 출력이라 알파는 0으로 둔다.
    return half4(VfxGraphicRGB(col) * i.color.a * _Tint.a, 0);
   }
   ENDHLSL
  }
 }
 Fallback Off
}
