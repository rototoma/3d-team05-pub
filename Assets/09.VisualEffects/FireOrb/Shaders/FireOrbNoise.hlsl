#ifndef FIRE_ORB_NOISE_INCLUDED
#define FIRE_ORB_NOISE_INCLUDED

// 텍스처 없이 쓰는 3D 값 노이즈 + fbm (불꽃 흐름용)
float FO_Hash(float3 p)
{
    p = frac(p * 0.3183099 + 0.1);
    p *= 17.0;
    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
}

float FO_Noise(float3 x)
{
    float3 i = floor(x);
    float3 f = frac(x);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(lerp(FO_Hash(i + float3(0, 0, 0)), FO_Hash(i + float3(1, 0, 0)), f.x),
                     lerp(FO_Hash(i + float3(0, 1, 0)), FO_Hash(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(FO_Hash(i + float3(0, 0, 1)), FO_Hash(i + float3(1, 0, 1)), f.x),
                     lerp(FO_Hash(i + float3(0, 1, 1)), FO_Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
}

float FO_Fbm(float3 p)
{
    float v = 0.0;
    float a = 0.5;
    [unroll] for (int i = 0; i < 4; i++)
    {
        v += a * FO_Noise(p);
        p = p * 2.03 + float3(1.7, 9.2, 3.1);
        a *= 0.5;
    }
    return v; // 대략 0 ~ 0.94
}

float2 FO_Rot(float2 p, float a)
{
    float s, c;
    sincos(a, s, c);
    return float2(c * p.x - s * p.y, s * p.x + c * p.y);
}

#endif
