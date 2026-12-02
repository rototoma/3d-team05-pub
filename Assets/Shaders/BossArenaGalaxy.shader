Shader "Team05/Boss Arena/Galaxy Sky"
{
    Properties
    {
        _Exposure ("Exposure", Range(0.25, 2)) = 1
        _Rotation ("Rotation", Range(0, 360)) = 0
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            float _Exposure;
            float _Rotation;

            struct Attributes
            {
                float4 position : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 direction : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_OUTPUT(Varyings, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = UnityObjectToClipPos(input.position);
                output.direction = input.position.xyz;
                return output;
            }

            float Hash(float3 samplePosition)
            {
                samplePosition = frac(samplePosition * 0.1031);
                samplePosition += dot(samplePosition, samplePosition.yzx + 33.33);
                return frac((samplePosition.x + samplePosition.y) * samplePosition.z);
            }

            float Noise(float3 samplePosition)
            {
                float3 cell = floor(samplePosition);
                float3 t = frac(samplePosition);
                t = t * t * (3.0 - 2.0 * t);
                float low = lerp(
                    lerp(Hash(cell), Hash(cell + float3(1, 0, 0)), t.x),
                    lerp(Hash(cell + float3(0, 1, 0)), Hash(cell + float3(1, 1, 0)), t.x),
                    t.y);
                float high = lerp(
                    lerp(Hash(cell + float3(0, 0, 1)), Hash(cell + float3(1, 0, 1)), t.x),
                    lerp(Hash(cell + float3(0, 1, 1)), Hash(cell + 1.0), t.x),
                    t.y);
                return lerp(low, high, t.z);
            }

            float Clouds(float3 direction)
            {
                float3 samplePosition = direction * 8.5 + 17.0;
                return Noise(samplePosition) * 0.52 + Noise(samplePosition * 2.13) * 0.25
                    + Noise(samplePosition * 4.19) * 0.15 + Noise(samplePosition * 8.61) * 0.08;
            }

            float3 Stars(float3 direction, float density, float cutoff, float brightness)
            {
                float3 samplePosition = direction * density;
                float3 cell = floor(samplePosition);
                float chance = Hash(cell);
                float3 offset = float3(Hash(cell + 18.0), Hash(cell + 33.0), Hash(cell + 58.0));
                float3 delta = frac(samplePosition) - (0.26 + offset * 0.48);
                float radius = lerp(0.065, 0.19, offset.x * offset.x);
                float filterWidth = min(0.27, length(fwidth(samplePosition)) * 0.32);
                float distance = length(delta) / (radius + filterWidth);
                float fade = 1.0 - smoothstep(0.24, 1.0, distance);
                float coverage = radius / (radius + filterWidth);
                float3 tint = lerp(float3(0.41, 0.65, 1.0), float3(1.0, 0.79, 0.60), offset.z);
                return tint * fade * coverage * step(cutoff, chance) * brightness
                    * lerp(0.36, 1.0, offset.y);
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float sine, cosine;
                sincos(radians(_Rotation), sine, cosine);
                direction.xz = mul(float2x2(cosine, -sine, sine, cosine), direction.xz);

                float cloud = Clouds(direction);
                float belt = abs(dot(direction, normalize(float3(0.47, 1.0, -0.19))));
                float haze = exp(-belt * 9.0) * smoothstep(0.24, 0.71, cloud);
                float dust = exp(-belt * 23.0) * smoothstep(0.3, 0.74, cloud);
                float3 tint = lerp(float3(0.11, 0.039, 0.22), float3(0.029, 0.16, 0.31),
                    smoothstep(0.28, 0.72, Noise(direction * 5.0 + 8.0)));
                float3 color = float3(0.003, 0.005, 0.016) + tint * (haze + dust * 0.26);

                float3 center = normalize(float3(0.23, 0.19, 1.0));
                float3 right = normalize(cross(float3(0, 1, 0), center));
                float3 up = cross(center, right);
                float2 galaxy = float2(dot(direction, right), dot(direction, up));
                galaxy = mul(float2x2(0.93, -0.3676, 0.3676, 0.93), galaxy) * float2(3.7, 8.6);
                float radius = max(0.001, length(galaxy));
                float angle = atan2(galaxy.y, galaxy.x);
                float arms = 0.5 + 0.5 * cos(angle * 2.0 - log(radius + 0.13) * 5.0);
                arms = pow(arms, 3.2) * exp(-radius * 1.6) * smoothstep(0.17, 0.43, radius);
                float core = exp(-radius * 9.2);
                float halo = exp(-radius * 2.8);
                float facing = smoothstep(0.79, 0.94, dot(direction, center));
                color += facing * (float3(1.0, 0.63, 0.41) * core * 1.1
                    + float3(0.29, 0.22, 0.45) * halo * cloud
                    + float3(0.20, 0.32, 0.68) * arms * (0.32 + cloud));

                color += Stars(direction, 126.0, 0.965, 0.67);
                color += Stars(direction + 2.0, 248.0, 0.954, 0.20 + haze * 0.21);
                return float4(color * _Exposure, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
