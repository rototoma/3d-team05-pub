Shader "Forest Flora/Lustre" {
Properties { _SporeDensity ("Spore scale", Float) = 4
_CrownColor ("Crown color", Color) = (0.168627451,0.050980392,0.247058824,1)
}
SubShader {
Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
Pass {
Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_fog
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
struct Vin { float4 p:POSITION; float3 n:NORMAL; float4 c:COLOR; };
struct Vout { float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 n:TEXCOORD1; float4 c:COLOR; float fog:TEXCOORD2; float underside:TEXCOORD3; };
CBUFFER_START(UnityPerMaterial)
float _SporeDensity;
float4 _CrownColor;
CBUFFER_END
Vout vert(Vin v){ Vout o; o.pos=TransformObjectToHClip(v.p.xyz); o.p=v.p.xyz; o.n=TransformObjectToWorldNormal(v.n); o.c=v.c;
    // Gill vertices have pale cyan ribs. Stems are bluer and crowns have less green.
    o.underside=step(0.,_SporeDensity)*step(.60,v.c.g)*step(v.c.b-v.c.g,.06); o.fog=ComputeFogFactor(o.pos.z); return o; }
half4 frag(Vout i):SV_Target {
float3 q=i.p*abs(_SporeDensity);
float3 cell=floor(q);
float3 seed=frac(sin(float3(dot(cell,float3(13,79,31)),dot(cell,float3(73,37,19)),dot(cell,float3(29,17,97))))*4375.81);
float dist=length(frac(q)-(.2+.6*seed));
float fleck=(1-smoothstep(.045,.12,dist))*step(0.,_SporeDensity);
Light sun=GetMainLight(); float3 n=normalize(i.n);
float veins=.94+.06*sin(i.p.y*25+sin(i.p.x*13+i.p.z*17));
float3 lighting=.16+max(0.,SampleSH(n))+sun.color*saturate(dot(n,sun.direction));
float3 col=i.c.rgb*i.c.rgb*veins*lighting;
float moss=1-step(0.,_SporeDensity);
float crown=(1-moss)*smoothstep(.015,.10,i.c.r-i.c.g);
float gills=(1-moss)*smoothstep(.31,.66,i.c.r)*smoothstep(.55,.73,i.c.g);
float crownDetail=veins*(0.78+0.45*i.c.r);
col=lerp(col,_CrownColor.rgb*crownDetail*lighting,crown);
float grain=frac(sin(dot(floor(i.p*310),float3(13.7,37.1,29.9)))*4173.1);
col*=1+moss*(grain-.5)*.32;
float gain=lerp(1.7+4.8*gills,8.5,moss);
col+=lerp(float3(.22,1.,.96),float3(.21,1.,.58),moss)*(i.c.a*i.c.a*gain*(1-crown)+fleck*(3.4+5*crown+4*gills));
float down=1-smoothstep(-.5,.03,n.y);
float rib=.94+.06*sin(dot(TransformObjectToWorld(i.p).xz,float2(9,7)));
float3 previousGlow=float3(.22,1.,.96)*i.c.a*i.c.a*gain;
float3 referenceGlow=float3(.2,9.2,14.)*(.54*rib);
col+=i.underside*down*(referenceGlow-previousGlow);
return half4(MixFog(col,i.fog),1);
}
ENDHLSL
}
}
}