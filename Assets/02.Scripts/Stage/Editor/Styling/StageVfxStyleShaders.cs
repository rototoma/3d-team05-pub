using UnityEngine;

namespace Team05.StageMap.Editor
{
    public static class StageVfxStyleShaders
    {
        public const int Version = 2;
        public const string Prefix = "Team05/VFX/Graphic/";

        public static string GetTargetName(Shader source)
        {
            if (source == null) return null;
            switch (source.name)
            {
                case "LightOrb/AnimatedOrbURP": return Prefix + "LightOrb";
                case "FireOrb/Aura": return Prefix + "OrbAura";
                case "LightBeam/Beam": return Prefix + "Beam";
                case "LightBeam/BeamLine": return Prefix + "BeamLine";
                case "LightBeam/ParticleAdditive": return Prefix + "BeamParticle";
                case "LightBeam/MagicCircle": return Prefix + "MagicCircle";
                case "LightArrowVFX/Solar Particle Additive URP": return Prefix + "ArrowBody";
                case "LightArrowVFX/Radiant Additive URP": return Prefix + "ArrowTrail";
                case "LightArrowVFX/Glow Particle Additive URP": return Prefix + "ArrowFlash";
                case "NAMU/MasterShader/Normal/SH_Base_Alp": return Prefix + "ArrowMask";
                case "Universal Render Pipeline/Particles/Unlit": return Prefix + "ParticlesUnlit";
                default: return null;
            }
        }
    }
}
