// Dedicated graphic adapter. Source: Assets/09.VisualEffects/Orb/Shaders/LightOrb.shader
Shader "Team05/VFX/Graphic/LightOrb"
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
  _Core("Core",2D)="white"{} _Rim("Rim detail",2D)="white"{}
  _Rays("Rays",2D)="white"{} _Facets("Facets",2D)="white"{}
  _Wisp("Wisp",2D)="white"{} _Spark("Spark",2D)="white"{}
  [HDR]_Color("Gold tint",Color)=(1,0.58,0.12,1)
  _Intensity("Intensity",Range(0,8))=1.5
  _Speed("Animation speed",Range(0,4))=1
  _CoreStrength("Core brightness",Range(0,8))=3
  _RimStrength("Rim brightness",Range(0,8))=1.5
  _RayStrength("Ray brightness",Range(0,4))=0.5
  _FacetStrength("Facet brightness",Range(0,2))=0.12
  _WispStrength("Wisp brightness",Range(0,3))=0.6
  _Opacity("Visibility",Range(0,1))=1
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
  Pass
  {
   Name "Orb" Tags { "LightMode"="SRPDefaultUnlit" }
   Blend One One
   ZWrite Off
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_Core); SAMPLER(sampler_Core);
   TEXTURE2D(_Rim); SAMPLER(sampler_Rim);
   TEXTURE2D(_Rays); SAMPLER(sampler_Rays);
   TEXTURE2D(_Facets); SAMPLER(sampler_Facets);
   TEXTURE2D(_Wisp); SAMPLER(sampler_Wisp);
   TEXTURE2D(_Spark); SAMPLER(sampler_Spark);
   CBUFFER_START(UnityPerMaterial)
   float4 _Color;
   float _Intensity,_Speed,_CoreStrength,_RimStrength,_RayStrength,_FacetStrength,_WispStrength,_Opacity;
       float4 _VfxStyleTint;
    float _VfxStyleBrightness, _VfxStyleSaturation, _VfxStyleStrength, _VfxBands;
    float _VfxEdgeThreshold, _VfxEdgeSoftness, _VfxGlow, _VfxRingWidth, _VfxPulse;
CBUFFER_END
#include "VfxGraphic.hlsl"
   struct A { float4 p:POSITION; float2 uv:TEXCOORD0; };
   struct V { float4 p:SV_POSITION; float2 uv:TEXCOORD0; };
   V vert(A i)
   {
    V o;
    float3 center=TransformObjectToWorld(float3(0,0,0));
    float3 scale=float3(length(unity_ObjectToWorld._m00_m10_m20),length(unity_ObjectToWorld._m01_m11_m21),length(unity_ObjectToWorld._m02_m12_m22));
    // Camera-facing quad; root transform remains free for gameplay.
    float3 right=UNITY_MATRIX_I_V._m00_m10_m20;
    float3 up=UNITY_MATRIX_I_V._m01_m11_m21;
    float3 pos=center+right*i.p.x*scale.x+up*i.p.y*scale.y;
    o.p=TransformWorldToHClip(pos);o.uv=i.uv;return o;
   }
   float2 rot(float2 p,float a) {float s,c;sincos(a,s,c);return float2(c*p.x-s*p.y,s*p.x+c*p.y);}
   float mask(float4 v){return dot(v.rgb,float3(0.333333,0.333333,0.333333))*v.a;}
   float inside(float2 uv){return step(0,uv.x)*step(uv.x,1)*step(0,uv.y)*step(uv.y,1);}
   half4 frag(V i):SV_Target
   {
    float2 p=(i.uv-.5)*2;
    float r=length(p),t=_Time.y*_Speed;
    float shell=1-smoothstep(.76,.80,r);
    float pulse=1+.065*sin(t*3.7)+.025*sin(t*7.1);
    float2 coreUV=p/.25+.5;
    float core=mask(SAMPLE_TEXTURE2D(_Core,sampler_Core,coreUV))*inside(coreUV)*_CoreStrength*pulse;
    // Thin analytic shell constrains the broad source ring to a spherical rim.
    float rimDetail=mask(SAMPLE_TEXTURE2D(_Rim,sampler_Rim,rot(p,t*.15)*.55+.5));
    float edge=exp(-pow((r-.755)/.018,2));
    float rim=edge*(.75+.25*rimDetail+.12*sin(atan2(p.y,p.x)*7+t*1.1))*_RimStrength;
    float halo=exp(-pow((r-.76)/.08,2))*.14;
    float2 rayUV=rot(p,t*.52)*.62+.5;
    float rays=mask(SAMPLE_TEXTURE2D(_Rays,sampler_Rays,rayUV))*inside(rayUV);
    float2 rayUV2=rot(p,-t*.31+1.7)*.68+.5;
    rays+=.5*mask(SAMPLE_TEXTURE2D(_Rays,sampler_Rays,rayUV2))*inside(rayUV2);
    rays*=_RayStrength*(.85+.15*sin(t*2.4));
    float2 facetUV=rot(p,-t*.21)*.52+.5;
    float facets=mask(SAMPLE_TEXTURE2D(_Facets,sampler_Facets,facetUV))*inside(facetUV)*_FacetStrength;
    if (_VfxStyleStrength >= 0.999) return half4(VfxLightOrb(p, t, _Color.rgb, rays, facets) * sqrt(max(_Intensity, 0) / 3.2) * _Opacity * _Color.a, 0);
    float wisps=0;
    for(int k=0;k<3;k++){
     float2 q=rot(p,t*(.6+k*.18)+k*2.094);
     q.y+=.12*sin(t*1.3+k*2);
     float2 wuv=q*float2(.9,1.7)+.5;
     wisps+=mask(SAMPLE_TEXTURE2D(_Wisp,sampler_Wisp,wuv))*inside(wuv);
    }
    float spark=0;
    for(int j=0;j<7;j++){
     float a=j*2.399+t*(.15+.025*j);
     float rad=.15+.055*j;
     float2 center=float2(cos(a),sin(a))*rad;
     float2 suv=(p-center)/(.035+.012*sin(j*4.1))+.5;
     float blink=pow(.5+.5*sin(t*(2+j*.13)+j*3),5);
     spark+=mask(SAMPLE_TEXTURE2D(_Spark,sampler_Spark,suv))*inside(suv)*blink;
    }
    float body=(.035+rays+facets+wisps*_WispStrength+spark*.65)*shell;
    float3 col=_Color.rgb*(body+rim+halo)+lerp(_Color.rgb,float3(1,.93,.67),.65)*core;
    float3 graphic = VfxLightOrb(p, t, _Color.rgb, rays, facets) * sqrt(max(_Intensity, 0) / 3.2);
    return half4(lerp(col*_Intensity, graphic, _VfxStyleStrength)*_Opacity*_Color.a,0);
   }
   ENDHLSL
  }
 }
}
