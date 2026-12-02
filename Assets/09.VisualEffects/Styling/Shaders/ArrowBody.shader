// Dedicated graphic adapter. Source: Assets/06.Materials/Player/SolarCometParticles/SolarParticle.shader
Shader "Team05/VFX/Graphic/ArrowBody"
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
  [HDR] _Tint("HDR Tint", Color) = (1,0.7,0.15,1)
  _Intensity("Emission", Range(0,20)) = 4
  _Surface("Surface: 0 Mesh / 1 Trail", Float) = 0
  _Pattern("Pattern: 0 Silk / 1 Feather / 2 Prism / 3 Helix / 4 Plasma", Float) = 0
  _Flow("Flow Speed", Float) = 2
  _Pulse("Pulse Amount", Range(0,1)) = 0.15
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
  Pass
  {
   Name "Radiance"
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
   CBUFFER_START(UnityPerMaterial)
    float4 _Tint;
    float _Intensity, _Surface, _Pattern, _Flow, _Pulse;
       float4 _VfxStyleTint;
    float _VfxStyleBrightness, _VfxStyleSaturation, _VfxStyleStrength, _VfxBands;
    float _VfxEdgeThreshold, _VfxEdgeSoftness, _VfxGlow, _VfxRingWidth, _VfxPulse;
CBUFFER_END
#include "VfxGraphic.hlsl"
   struct Attributes {
    float4 positionOS : POSITION; float3 normalOS : NORMAL;
    float2 uv : TEXCOORD0; float4 color : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
   };
   struct Varyings {
    float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0;
    float4 color : COLOR; float3 normalWS : TEXCOORD1; float3 positionWS : TEXCOORD2;
    UNITY_VERTEX_OUTPUT_STEREO
   };
   Varyings vert(Attributes v) {
    Varyings o;
    UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.positionCS=TransformObjectToHClip(v.positionOS.xyz);
    o.positionWS=TransformObjectToWorld(v.positionOS.xyz);
    o.normalWS=TransformObjectToWorldNormal(v.normalOS);
    o.uv=v.uv; o.color=v.color; return o;
   }
   float ArrowHash21(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
   float ArrowNoise(float2 p) {
    float2 a=floor(p), f=frac(p); f=f*f*(3.0-2.0*f);
    return lerp(lerp(ArrowHash21(a),ArrowHash21(a+float2(1,0)),f.x),lerp(ArrowHash21(a+float2(0,1)),ArrowHash21(a+1),f.x),f.y);
   }
   half4 frag(Varyings i) : SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float t=_Time.y*_Flow;
    float pulse=1.0-_Pulse*0.5+_Pulse*0.5*sin(t*3.0+i.uv.x*8.0);
    float mask=1.0, detail=1.0;
    if (_Surface>0.5) {
     float y=abs(i.uv.y*2.0-1.0);
     mask=pow(saturate(1.0-y),1.8);
     float x=i.uv.x;
     if (_Pattern<0.5) detail=0.7+0.3*pow(saturate(1-y*4),2);
     else if (_Pattern<1.5) detail=0.4+0.6*pow(0.5+0.5*sin(x*65-y*12-t*5),3);
     else if (_Pattern<2.5) detail=0.25+0.75*smoothstep(0.35,0.6,frac(x*13-t));
     else if (_Pattern<3.5) detail=0.65+0.35*sin(x*40-t*4);
     else { float n=ArrowNoise(float2(x*20-t*3,i.uv.y*5)); mask*=smoothstep(y*0.65,y*0.65+0.3,n); detail=0.5+n; }
    } else {
     float fresnel=pow(1.0-saturate(abs(dot(normalize(i.normalWS),GetWorldSpaceNormalizeViewDir(i.positionWS)))),2);
     detail=0.6+0.4*fresnel;
    }
        if (_Surface < 0.5) {
     float3 original = _Tint.rgb * (_Intensity * pulse * 0.8);
     float3 graphic = VfxTintRGB(_Tint.rgb * (0.3 + 0.7 * VfxBand(detail))) * sqrt(max(_Intensity, 0) / 2.5) * pulse;
     return half4(lerp(original, graphic, _VfxStyleStrength), 0);
    }
    float3 col=_Tint.rgb*i.color.rgb;
    // Vertex alpha carries trail age. Additive output preserves scene alpha.
    return half4(VfxGraphicRGB(col * (_Intensity * VfxContour(mask * detail) * pulse)) * i.color.a * _Tint.a, 0);
   }
   ENDHLSL
  }
 }
 Fallback Off
}

