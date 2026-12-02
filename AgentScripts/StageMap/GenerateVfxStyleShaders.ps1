# Explicit adapters; never edits source shaders or imported packages.
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$output = Join-Path $root 'Assets/09.VisualEffects/Styling/Shaders'
$properties = @'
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
'@
$uniforms = @'
    float4 _VfxStyleTint;
    float _VfxStyleBrightness, _VfxStyleSaturation, _VfxStyleStrength, _VfxBands;
    float _VfxEdgeThreshold, _VfxEdgeSoftness, _VfxGlow, _VfxRingWidth, _VfxPulse;
'@
$adapters = @(
    @('Assets/09.VisualEffects/Orb/Shaders/LightOrb.shader','LightOrb'),
    @('Assets/09.VisualEffects/FireOrb/Shaders/FireOrbAura.shader','OrbAura'),
    @('Assets/09.VisualEffects/LightBeam/Shaders/LightBeam.shader','Beam'),
    @('Assets/09.VisualEffects/LightBeam/Shaders/LightBeamLine.shader','BeamLine'),
    @('Assets/09.VisualEffects/LightBeam/Shaders/LightBeamParticle.shader','BeamParticle'),
    @('Assets/09.VisualEffects/LightBeam/Shaders/LightBeamCircle.shader','MagicCircle'),
    @('Assets/06.Materials/Player/SolarCometParticles/SolarParticle.shader','ArrowBody'),
    @('Assets/06.Materials/Player/SolarCometParticles/RadiantArrow.shader','ArrowTrail'),
    @('Assets/06.Materials/Player/SolarCometParticles/GlowParticle.shader','ArrowFlash')
)
foreach ($adapter in $adapters) {
    $source = [IO.File]::ReadAllText((Join-Path $root $adapter[0]))
    $source = [regex]::Replace($source, 'Shader "[^"]+"', ('Shader "Team05/VFX/Graphic/'+$adapter[1]+'"'), 1)
    $source = [regex]::Replace($source, '(Properties\s*\{)', ('$1'+"`n"+$properties), 1)
    $source = $source.Replace('CBUFFER_END', $uniforms+"`n"+'CBUFFER_END'+"`n"+'#include "VfxGraphic.hlsl"')
    $source = $source.Replace('#include "FireOrbNoise.hlsl"', '#include "Assets/09.VisualEffects/FireOrb/Shaders/FireOrbNoise.hlsl"')
    $source = $source.Replace('#include "LightBeamNoise.hlsl"', '#include "Assets/09.VisualEffects/LightBeam/Shaders/LightBeamNoise.hlsl"')
    if ($adapter[1] -eq 'LightOrb') {
        # Full graphic mode skips the original ten wisp/spark layers; blends retain both paths.
        $facetLine = 'float facets=mask(SAMPLE_TEXTURE2D(_Facets,sampler_Facets,facetUV))*inside(facetUV)*_FacetStrength;'
        $source = $source.Replace($facetLine, $facetLine+"`n"+'    if (_VfxStyleStrength >= 0.999) return half4(VfxLightOrb(p, t, _Color.rgb, rays, facets) * sqrt(max(_Intensity, 0) / 3.2) * _Opacity * _Color.a, 0);')
        $source = $source.Replace('return half4(col*_Intensity*_Opacity*_Color.a,0);', 'float3 graphic = VfxLightOrb(p, t, _Color.rgb, rays, facets) * sqrt(max(_Intensity, 0) / 3.2);'+"`n"+'    return half4(lerp(col*_Intensity, graphic, _VfxStyleStrength)*_Opacity*_Color.a,0);')
    } elseif ($adapter[1] -eq 'OrbAura') {
        $source = $source.Replace('float halo = exp(-(edge * edge) / 0.025) * _Halo;', 'float halo = exp(-(edge * edge) / 0.025) * _Halo * lerp(1.0, _VfxGlow, _VfxStyleStrength);')
        $source = $source.Replace('return half4(col, 0);', 'return half4(lerp(col, VfxAura(I * _Intensity, _OuterColor.rgb), _VfxStyleStrength), 0);')
    } elseif ($adapter[1] -eq 'ArrowBody' -or $adapter[1] -eq 'ArrowTrail') {
        $bodyReturn = 'if (_Surface < 0.5) return half4(_Tint.rgb * (_Intensity * pulse * 0.8), 0);'
        $graphicBody = @'
    if (_Surface < 0.5) {
     float3 original = _Tint.rgb * (_Intensity * pulse * 0.8);
     float3 graphic = VfxTintRGB(_Tint.rgb * (0.3 + 0.7 * VfxBand(detail))) * sqrt(max(_Intensity, 0) / 2.5) * pulse;
     return half4(lerp(original, graphic, _VfxStyleStrength), 0);
    }
'@
        $source = $source.Replace($bodyReturn, $graphicBody)
        # Quantize the shape before lifetime alpha: trails continue to fade smoothly.
        $source = $source.Replace('return half4(col*(_Intensity*mask*detail*pulse*i.color.a*_Tint.a),0);', 'return half4(VfxGraphicRGB(col * (_Intensity * VfxContour(mask * detail) * pulse)) * i.color.a * _Tint.a, 0);')
    } elseif ($adapter[1] -eq 'ArrowFlash') {
        $source = $source.Replace('float pulse = 1.0 - _Pulse', 'mask = VfxContour(mask);'+"`n"+'    float pulse = 1.0 - _Pulse')
        $source = $source.Replace('float3 col = (halo * _Intensity + core) * pulse * i.color.a * _Tint.a;', 'float3 col = (halo * _Intensity + core) * pulse;')
        $source = $source.Replace('return half4(col, 0);', 'return half4(VfxGraphicRGB(col) * i.color.a * _Tint.a, 0);')
    } else {
        $source = $source.Replace('return half4(col, 0);', 'return half4(VfxGraphicRGB(col), 0);').Replace('return half4(col, 1);', 'return half4(VfxGraphicRGB(col), 1);')
    }
    [IO.File]::WriteAllText((Join-Path $output ($adapter[1]+'.shader')), ('// Dedicated graphic adapter. Source: '+$adapter[0]+"`n"+$source))
}
# URP 17 particle pipeline retains flipbook, soft particles, vertex colors, depth and instancing.
$package = Get-ChildItem (Join-Path $root 'Library/PackageCache') -Directory -Filter 'com.unity.render-pipelines.universal@*' | Select-Object -First 1
$particle = [IO.File]::ReadAllText((Join-Path $package.FullName 'Shaders/Particles/ParticlesUnlit.shader'))
$particle = $particle.Replace('Shader "Universal Render Pipeline/Particles/Unlit"', 'Shader "Team05/VFX/Graphic/ParticlesUnlit"')
$particle = [regex]::Replace($particle, '(Properties\s*\{)', ('$1'+"`n"+$properties), 1)
$particle = $particle.Replace('Packages/com.unity.render-pipelines.universal/Shaders/Particles/ParticlesUnlitInput.hlsl','Assets/09.VisualEffects/Styling/Shaders/GraphicParticlesInput.hlsl')
$particle = $particle.Replace('#pragma fragment fragParticleUnlit', '#pragma fragment fragParticleGraphic')
$particle = $particle.Replace('#include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/Particles/ParticlesUnlitForwardPass.hlsl"', @'
#include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/Particles/ParticlesUnlitForwardPass.hlsl"
            half4 fragParticleGraphic(VaryingsParticle input) : SV_Target
            {
                half4 color = fragParticleUnlit(input);
                color.rgb = VfxGraphicRGB(color.rgb);
                return color;
            }
'@)
$particle = [regex]::Replace($particle, 'CustomEditor "[^"]+"', '')
[IO.File]::WriteAllText((Join-Path $output 'ParticlesUnlit.shader'), '// Adapted from URP 17.3 ParticlesUnlit.shader; original pipeline passes retained.'+"`n"+$particle)
$particleInput = [IO.File]::ReadAllText((Join-Path $package.FullName 'Shaders/Particles/ParticlesUnlitInput.hlsl'))
$particleInput = $particleInput.Replace('CBUFFER_END', $uniforms+"`n"+'CBUFFER_END'+"`n"+'#include "VfxGraphic.hlsl"')
# Contour the texture mask before particle alpha/fades so lifetime fading stays continuous.
$particleInput = $particleInput.Replace('half4 albedo = BlendTexture(TEXTURE2D_ARGS(albedoMap, sampler_albedoMap), uv, blendUv) * color;', 'half4 tex = BlendTexture(TEXTURE2D_ARGS(albedoMap, sampler_albedoMap), uv, blendUv);'+"`n"+'    tex.a = VfxContour(tex.a);'+"`n"+'    half4 albedo = tex * color;')
$particleInput = $particleInput.Replace('half4 albedo = BlendTexture(TEXTURE2D_ARGS(albedoMap, sampler_albedoMap), params.uv, params.blendUv) * params.baseColor;', 'half4 tex = BlendTexture(TEXTURE2D_ARGS(albedoMap, sampler_albedoMap), params.uv, params.blendUv);'+"`n"+'    tex.a = VfxContour(tex.a);'+"`n"+'    half4 albedo = tex * params.baseColor;')
[IO.File]::WriteAllText((Join-Path $output 'GraphicParticlesInput.hlsl'), '// Adapted from URP 17.3 ParticlesUnlitInput.hlsl.'+"`n"+$particleInput)
