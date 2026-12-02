#ifndef LANDING_DUST_NOISE_INCLUDED
#define LANDING_DUST_NOISE_INCLUDED

// 착지 먼지 VFX 공용 노이즈 (텍스처 없이 절차적으로 먼지 결을 만든다)

float LD_Hash(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float LD_ValueNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    float2 u = f * f * (3.0 - 2.0 * f);

    float a = LD_Hash(i);
    float b = LD_Hash(i + float2(1, 0));
    float c = LD_Hash(i + float2(0, 1));
    float d = LD_Hash(i + float2(1, 1));

    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
}

// 4옥타브 fBm. 0~1
float LD_Fbm(float2 p)
{
    float sum = 0.0;
    float amp = 0.5;

    [unroll]
    for (int o = 0; o < 4; o++)
    {
        sum += LD_ValueNoise(p) * amp;
        p = p * 2.03 + float2(17.1, 9.7);
        amp *= 0.5;
    }

    return sum / 0.9375;
}

// 시간에 따라 흐르는 도메인 워프 벡터 (-1~1). 먼지와 아지랑이의 일렁임에 쓴다
float2 LD_Warp(float2 p, float t)
{
    float x = LD_Fbm(p + float2(0.0, t));
    float y = LD_Fbm(p + float2(5.2, -t * 0.8) + 1.3);
    return float2(x, y) * 2.0 - 1.0;
}

#endif
