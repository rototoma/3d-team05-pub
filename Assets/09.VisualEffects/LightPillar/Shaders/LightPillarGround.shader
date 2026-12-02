// 빛 모드 Q 궤도 광선의 바닥 장판. 쿼드(Quad)를 바닥에 눕혀 입히고, 텍스처 없이 셰이더만으로 그린다.
// 중심이 밝은 부드러운 빛무리, 중심에서 바깥으로 퍼지는 물결 고리, 가장자리의 가는 테두리 고리로 이루어진다.
// 물결 고리는 각도에 따라 밝기가 일렁이고, 테두리는 겹 고리·눈금·룬 문자 띠·육망성으로 된 마법진이다(모두 절차적으로 생성).
Shader "LightPillar/Ground"
{
    Properties
    {
        [HDR] _Color("Color", Color) = (1.0, 0.8, 0.3, 1)
        [HDR] _CoreColor("Center color", Color) = (1.0, 0.95, 0.8, 1)
        _Intensity("Intensity", Range(0, 8)) = 2
        _Opacity("Opacity", Range(0, 1)) = 1
        _GlowAmount("Center glow", Range(0, 2)) = 0.8
        _GlowFalloff("Center glow falloff", Range(0.5, 8)) = 2.4
        _RippleCount("Ripple count", Range(1, 8)) = 4
        _RippleSpeed("Ripple speed", Range(0, 3)) = 0.45
        _RippleWidth("Ripple width", Range(0.01, 0.2)) = 0.045
        _RippleAmount("Ripple brightness", Range(0, 2)) = 0.9
        _RippleWobble("Ripple wobble", Range(0, 1)) = 0.35
        _RimRadius("Rim radius (0-1)", Range(0.5, 0.98)) = 0.9
        _RimWidth("Rim width", Range(0.002, 0.05)) = 0.014
        _RimAmount("Rim brightness", Range(0, 3)) = 1.2
        _RimArcCount("Rim arc segments", Range(1, 12)) = 5
        _RimSpin("Rim spin (rad/s)", Float) = 0.6
        _GlyphCount("Rune glyph count", Range(8, 64)) = 28
        _GlyphAmount("Rune brightness", Range(0, 3)) = 1.1
        _RimNoise("Rim noise (distortion)", Range(0, 1)) = 0.7
        _PulseAmount("Pulse amount", Range(0, 1)) = 0.12
        _PulseSpeed("Pulse speed", Range(0, 10)) = 2.2
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }

        Pass
        {
            Name "Ground"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _CoreColor;
                float _Intensity, _Opacity, _GlowAmount, _GlowFalloff;
                float _RippleCount, _RippleSpeed, _RippleWidth, _RippleAmount, _RippleWobble;
                float _RimRadius, _RimWidth, _RimAmount, _RimArcCount, _RimSpin;
                float _GlyphCount, _GlyphAmount, _RimNoise;
                float _PulseAmount, _PulseSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            float Ring(float r, float R, float w)
            {
                float d = (r - R) / w;
                return exp(-d * d);
            }

            float SegDist(float2 p, float2 a, float2 b)
            {
                float2 pa = p - a;
                float2 ba = b - a;
                float h = saturate(dot(pa, ba) / max(dot(ba, ba), 1e-5));
                return length(pa - ba * h);
            }

            float Hash(float n)
            {
                return frac(sin(n * 127.1 + 311.7) * 43758.5453);
            }

            float Hash2(float2 x)
            {
                return Hash(dot(x, float2(12.9898, 78.233)));
            }

            float VNoise(float2 x)
            {
                float2 i = floor(x);
                float2 f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash2(i);
                float b = Hash2(i + float2(1.0, 0.0));
                float c = Hash2(i + float2(0.0, 1.0));
                float d = Hash2(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float Fbm(float2 x)
            {
                return VNoise(x) * 0.6 + VNoise(x * 2.1 + 5.2) * 0.4;
            }

            // 좌표를 노이즈로 밀어내는 변위(-1~1). 직선을 구불구불하게 만든다.
            float2 Warp2(float2 x, float tt)
            {
                return float2(Fbm(x + tt) - 0.5, Fbm(x + float2(31.7, 11.3) - tt) - 0.5) * 2.0;
            }

            // 3x3 격자점 중 두 점을 잇는 획 3개로 이루어진 가상의 문자. q는 [-1,1] 범위 문자 공간.
            float GlyphShape(float2 q, float id, float w)
            {
                float d = 1e3;
                for (int k = 0; k < 3; k++)
                {
                    float ia = floor(Hash(id * 7.0 + (float)k * 3.1) * 9.0);
                    float ib = floor(Hash(id * 11.0 + (float)k * 5.7 + 1.0) * 9.0);
                    float2 a = float2((ia - 3.0 * floor(ia / 3.0) - 1.0) * 0.7, (floor(ia / 3.0) - 1.0) * 0.9);
                    float2 b = float2((ib - 3.0 * floor(ib / 3.0) - 1.0) * 0.7, (floor(ib / 3.0) - 1.0) * 0.9);
                    d = min(d, SegDist(q, a, b));
                }
                // 문자 위에 점 하나를 찍는 칸도 있다
                float dotOn = step(0.6, Hash(id * 3.3 + 9.0));
                d = min(d, lerp(1e3, length(q - float2(0.0, 1.15)), dotOn));
                float m = exp(-(d * d) / (w * w));
                // 칸 경계를 넘는 획은 잘라낸다
                return m * step(abs(q.x), 1.2) * step(abs(q.y), 1.3);
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                float r = length(p);
                float ang = atan2(p.y, p.x);
                float t = _Time.y;

                float pulse = 1.0 + _PulseAmount * sin(t * _PulseSpeed);

                // 중심의 부드러운 빛무리
                float glow = exp(-r * r * _GlowFalloff) * _GlowAmount;

                // 바깥으로 퍼지는 물결 고리. 퍼질수록 흐려지고, 각도에 따라 밝기가 일렁인다.
                float ripples = 0.0;
                int count = (int)round(_RippleCount);
                for (int i = 0; i < count; i++)
                {
                    float phase = frac(t * _RippleSpeed + (float)i / max(count, 1));
                    float radius = phase * _RimRadius;
                    float fade = pow(1.0 - phase, 1.5) * smoothstep(0.0, 0.08, phase);
                    float wobble = 1.0 - _RippleWobble * 0.5 * (1.0 + sin(ang * 6.0 + t * 1.7 + (float)i * 2.1));
                    ripples += Ring(r, radius, _RippleWidth * (0.6 + phase)) * fade * wobble;
                }
                ripples *= _RippleAmount;

                // 가장자리 마법진: 겹 고리 + 눈금 + 룬 문자 띠 + 서로 반대로 도는 육망성
                float R = _RimRadius;
                float lw = _RimWidth;

                // 노이즈: 반지름을 각도에 따라 일렁이게 하고, 고리 일부를 끊어 낸다
                float n = _RimNoise;
                float2 dir = float2(cos(ang), sin(ang));
                float rw = r + ((Fbm(dir * 3.0 + t * 0.3) - 0.5) * 0.05 + (VNoise(dir * 11.0 - t * 0.5) - 0.5) * 0.02) * n;
                float breakup = lerp(1.0, smoothstep(0.22, 0.55, VNoise(dir * 7.0 + t * 0.2 + 9.0)), n * 0.8);

                // 겹 고리 (바깥 굵은 고리, 안쪽 가는 고리 둘)
                float rim = Ring(rw, R, lw * (0.8 + 0.8 * VNoise(dir * 20.0))) * 0.9 * breakup;
                rim += Ring(rw, R * 0.92, lw * 0.6) * 0.55 * breakup;
                rim += Ring(rw, R * 0.74, lw * 0.6) * 0.55 * breakup;

                // 바깥 두 고리 사이의 눈금: 간격·길이가 제각각이고 일부는 빠져 있다
                float tickCell = (ang - t * _RimSpin * 0.25) / TWO_PI * 72.0;
                float tickId = floor(tickCell);
                float tickPos = frac(tickCell + (Hash(tickId) - 0.5) * 0.5 * n);
                float tick = smoothstep(0.38, 0.45, tickPos) * (1.0 - smoothstep(0.55, 0.62, tickPos));
                tick *= step(0.25 * n, Hash(tickId + 7.0));
                float tickOuter = R * (0.985 - 0.05 * Hash(tickId + 3.0) * n);
                float tickBand = smoothstep(R * 0.925, R * 0.935, rw) * (1.0 - smoothstep(tickOuter - R * 0.01, tickOuter, rw));
                rim += tick * tickBand * 0.6;

                // 룬 문자 띠: 칸마다 id로 뽑은 획 3개. 느리게 돌고 밝은 구간이 한 바퀴씩 훑는다.
                float glyphN = round(_GlyphCount);
                float bandMid = R * 0.83;
                float bandH = R * 0.18;
                float angR = ang + t * _RimSpin * 0.4;
                float cellF = angR / TWO_PI * glyphN;
                float cellId = floor(cellF);
                float2 local = float2((frac(cellF) - 0.5) * TWO_PI * bandMid / glyphN, r - bandMid);
                float gScale = min(TWO_PI * bandMid / glyphN, bandH) * 0.5 * 0.85;
                float2 q = local / gScale;
                // 칸마다 기울기·위치를 흐트러뜨리고, 월드 좌표 노이즈로 획을 구불구불하게 휘게 한다
                q.x += q.y * (Hash(cellId + 4.0) - 0.5) * 0.6 * n;
                q += (float2(Hash(cellId + 1.0), Hash(cellId + 2.0)) - 0.5) * 0.4 * n;
                q += Warp2(p * 14.0, t * 0.3) * 0.35 * n;
                float strokeW = lw / gScale * 1.3 * (0.7 + 0.9 * VNoise(p * 25.0));
                float glyph = GlyphShape(q, cellId, strokeW);
                glyph *= lerp(1.0, 0.3 + 1.2 * VNoise(p * 30.0 + t), n * 0.7);
                float inBand = smoothstep(R * 0.745, R * 0.76, rw) * (1.0 - smoothstep(R * 0.905, R * 0.915, rw));
                float sweepPos = frac((ang - t * _RimSpin) / TWO_PI * _RimArcCount);
                float sweep = 0.55 + 0.45 * (1.0 - smoothstep(0.0, 0.6, sweepPos));
                rim += glyph * inBand * sweep * _GlyphAmount;

                // 안쪽 육망성(삼각형 둘이 반대로 회전)과 안쪽 고리
                float starR = R * 0.72;
                float starD = 1e3;
                float a0 = t * _RimSpin * 0.35;
                float a1 = -a0 + TWO_PI / 12.0;
                float2 pw = p + Warp2(p * 7.0, t * 0.25) * 0.035 * n;
                for (int k = 0; k < 3; k++)
                {
                    float ka = (float)k * TWO_PI / 3.0;
                    float kb = (float)(k + 1) * TWO_PI / 3.0;
                    float2 u0 = starR * float2(cos(a0 + ka), sin(a0 + ka));
                    float2 u1 = starR * float2(cos(a0 + kb), sin(a0 + kb));
                    float2 w0 = starR * float2(cos(a1 + ka), sin(a1 + ka));
                    float2 w1 = starR * float2(cos(a1 + kb), sin(a1 + kb));
                    starD = min(starD, min(SegDist(pw, u0, u1), SegDist(pw, w0, w1)));
                }
                float starW = lw * (0.6 + 0.9 * VNoise(p * 18.0 + t * 0.4));
                float starBreak = lerp(1.0, smoothstep(0.2, 0.55, VNoise(p * 9.0 + 4.0 + t * 0.3)), n * 0.8);
                rim += exp(-(starD * starD) / (starW * starW * 0.5)) * 0.7 * starBreak;
                rim += Ring(rw, starR * 0.5, lw * 0.6) * 0.5 * breakup;
                rim += Ring(rw, starR * 0.27, lw * 0.5) * 0.4 * breakup;

                // 고리 근처의 은은한 번짐
                rim += exp(-abs(r - R) * 8.0) * 0.12;
                rim *= _RimAmount;

                float3 col = _CoreColor.rgb * glow + _Color.rgb * (ripples + rim);
                col *= pulse * smoothstep(1.0, 0.92, r) * _Intensity * _Opacity;
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
