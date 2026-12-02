#ifndef TEAM05_VFX_GRAPHIC_INCLUDED
#define TEAM05_VFX_GRAPHIC_INCLUDED
// Parameters are declared inside UnityPerMaterial by each adapter.
float VfxBand(float x)
{
    float bands = max(2.0, _VfxBands);
    float scaled = saturate(x) * bands;
    float level = floor(scaled);
    float aa = max(fwidth(scaled), _VfxEdgeSoftness * bands);
    return min(1.0, (level + smoothstep(1.0 - aa, 1.0, frac(scaled))) / bands);
}
float VfxContour(float mask)
{
    float aa = max(fwidth(mask), _VfxEdgeSoftness);
    float edge = smoothstep(_VfxEdgeThreshold - aa, _VfxEdgeThreshold + aa, mask);
    return lerp(mask, edge * VfxBand(mask), _VfxStyleStrength);
}
float3 VfxTintRGB(float3 rgb)
{
    float gray = dot(rgb, float3(0.299, 0.587, 0.114));
    return max(0, lerp(gray.xxx, rgb, _VfxStyleSaturation)) * _VfxStyleTint.rgb * _VfxStyleBrightness;
}
float3 VfxGraphicRGB(float3 rgb)
{
    float peak = max(rgb.r, max(rgb.g, rgb.b));
    float value = peak / (1.0 + peak);
    float edge = smoothstep(_VfxEdgeThreshold - _VfxEdgeSoftness, _VfxEdgeThreshold + _VfxEdgeSoftness, value);
    float3 graphic = rgb / max(peak, 0.0001) * (VfxBand(value) * edge + value * _VfxGlow * (1.0 - edge));
    return lerp(rgb, VfxTintRGB(graphic), _VfxStyleStrength);
}
float VfxLine(float distance, float width)
{
    float aa = max(fwidth(distance), 0.001);
    return 1.0 - smoothstep(width - aa, width + aa, abs(distance));
}
float3 VfxAura(float intensity, float3 outerColor)
{
    float3 hue = outerColor / max(max(outerColor.r, max(outerColor.g, outerColor.b)), 0.001);
    float lowest = min(hue.r, min(hue.g, hue.b));
    hue = max(0, hue - lowest * 0.95);
    hue /= max(max(hue.r, max(hue.g, hue.b)), 0.001);
    float value = intensity / (1.0 + intensity);
    float threshold = max(_VfxEdgeThreshold, 0.34);
    float shape = VfxBand(value) * smoothstep(threshold - _VfxEdgeSoftness, threshold + _VfxEdgeSoftness, value);
    float3 color = lerp(hue, float3(1, 0.93, 0.7), smoothstep(0.55, 0.75, value));
    return VfxTintRGB(color * shape * 1.5 + hue * value * _VfxGlow * 0.1);
}
float3 VfxLightOrb(float2 p, float t, float3 tint, float rays, float facets)
{
    float r = length(p);
    float angle = atan2(p.y, p.x);
    float pulse = pow(0.5 + 0.5 * sin(t * 3.7), 7.0);
    float radius = 0.70 + _VfxPulse * pulse * 0.12;
    // Twelve-sided shell, interrupted orbit arcs, and eight readable spokes.
    float sector = 6.2831853 / 12.0;
    float polygon = r * cos(fmod(angle + 6.2831853 + sector * 0.5, sector) - sector * 0.5);
    float ring = VfxLine(polygon - radius, _VfxRingWidth);
    float arcAngle = angle + t * 0.65;
    float arcMask = smoothstep(-0.2, -0.1, sin(arcAngle * 2.0));
    float orbit = VfxLine(r - radius * 0.82, _VfxRingWidth * 0.4) * arcMask;
    float spokes = pow(saturate(cos(angle * 8.0 - t * 0.3)), 28.0);
    spokes = VfxBand(spokes);
    spokes *= smoothstep(0.23, 0.28, r) * (1.0 - smoothstep(radius - 0.10, radius - 0.06, r));
    float coreRadius = 0.17 + _VfxPulse * pulse * 0.12;
    float core = 1.0 - smoothstep(coreRadius - 0.005, coreRadius + 0.005, r);
    float coreRing = VfxLine(r - coreRadius * 1.30, _VfxRingWidth * 0.55);
    float shell = 1.0 - smoothstep(radius - 0.01, radius + 0.01, r);
    float facetLight = VfxBand(saturate(0.55 + 0.35 * cos(floor((angle + t * 0.18) / sector) * sector * 2.0) + 0.15 * (1.0 - r)));
    float body = (0.025 + facetLight * 0.09 + VfxBand(saturate(rays * 0.45 + facets * 0.5)) * 0.05) * shell;
    float glow = exp(-abs(r - radius) * 30.0) * _VfxGlow;
    float3 hue = tint / max(max(tint.r, max(tint.g, tint.b)), 0.001);
    float3 col = hue * (ring * 0.95 + orbit * 0.45 + spokes * 0.42 + coreRing * 0.75 + body + glow);
    col += lerp(hue, float3(1, 0.97, 0.88), 0.88) * core * (0.85 + pulse * 0.25);
    return VfxTintRGB(col);
}
#endif
