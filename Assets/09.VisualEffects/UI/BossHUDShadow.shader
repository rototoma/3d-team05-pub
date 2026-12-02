// 보스 HUD 뒤에 까는 그림자 실루엣 배경 (uGUI Image용, 텍스처 없이 절차적으로 그린다)
// 둥근 사각형 실루엣의 가장자리를 흐르는 노이즈로 밀어내 그림자가 꿈틀대는 것처럼 보이게 한다.
// 보스 속성 가중치에 따라 그림자 안쪽에 간간이 별빛(_LightWeight)이나 피어오르는 어둠 기운(_DarkWeight)이 나타난다.
// Rect 크기(px)와 빛·어둠 가중치는 NamedMonsterHUDShadowView가 버텍스 UV1(TEXCOORD1)에 넣는다.
// 그래서 머티리얼은 공유 에셋 그대로 쓰고, 나머지 프로퍼티는 Inspector에서 바로 조절할 수 있다.
// Canvas의 Additional Shader Channels에 TexCoord1이 켜져 있어야 한다.
// UI/Default와 같은 Stencil·RectMask2D 처리를 유지해 마스크 안에서도 쓸 수 있다.
Shader "UI/BossHUDShadow"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite Texture", 2D) = "white" {}
        _Color("Tint", Color) = (1, 1, 1, 1)

        [Header(Silhouette)]
        _ShadowColor("Shadow Color", Color) = (0.01, 0.008, 0.02, 1)
        _ShadowAlpha("Shadow Alpha", Range(0, 1)) = 0.95
        _EdgeMargin("Edge Margin (px)", Range(0, 120)) = 40
        _CornerRadius("Corner Radius (px)", Range(0, 120)) = 48
        _EdgeSoftness("Edge Softness (px)", Range(1, 80)) = 26
        _NoiseScale("Noise Scale (px)", Range(8, 300)) = 70
        _WriggleAmount("Wriggle Amount (px)", Range(0, 60)) = 22
        _WriggleSpeed("Wriggle Speed", Range(0, 3)) = 0.45
        _WarpAmount("Warp Amount (px)", Range(0, 60)) = 14
        _WarpSpeed("Warp Speed", Range(0, 2)) = 0.18
        _InnerVariation("Inner Smoke Brightness", Range(0, 1)) = 0.5

        [Header(Light Starlight)]
        [HDR]_LightColor("Star Color", Color) = (1.6, 1.45, 1.0, 1)
        _StarCellSize("Star Cell Size (px)", Range(8, 120)) = 34
        _StarDensity("Star Density", Range(0, 1)) = 0.55
        _StarSpeed("Star Twinkle Speed", Range(0, 6)) = 1.3
        _StarSharpness("Star Rarity (higher = rarer)", Range(1, 64)) = 18
        _StarSize("Star Core Size (px)", Range(0.3, 6)) = 1.4
        _StarRayLength("Star Ray Length (px)", Range(0, 30)) = 7
        _StarIntensity("Star Intensity", Range(0, 4)) = 1.4

        [Header(Dark Aura)]
        [HDR]_DarkColor("Aura Color", Color) = (0.55, 0.18, 0.95, 1)
        _WispScale("Wisp Scale (px)", Range(8, 300)) = 55
        _WispSpeed("Wisp Rise Speed", Range(0, 3)) = 0.55
        _WispSharpness("Wisp Thinness", Range(1, 16)) = 6
        _WispPulseSpeed("Wisp Pulse Speed", Range(0, 3)) = 0.35
        _WispPulseThreshold("Wisp Rarity (higher = rarer)", Range(0, 1)) = 0.62
        _WispEdgeBias("Wisp Edge Bias (px)", Range(1, 200)) = 70
        _WispIntensity("Wisp Intensity", Range(0, 4)) = 1.3

        // UI/Default와 같은 마스크·스텐실 프로퍼티
        _StencilComp("Stencil Comparison", Float) = 8
        _Stencil("Stencil ID", Float) = 0
        _StencilOp("Stencil Operation", Float) = 0
        _StencilWriteMask("Stencil Write Mask", Float) = 255
        _StencilReadMask("Stencil Read Mask", Float) = 255
        _ColorMask("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        // 프래그먼트에서 미리 곱한 알파를 내보낸다 (어두운 그림자 위에 빛을 더하기 위해)
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "BossHUDShadow"

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 instanceData : TEXCOORD1; // xy = Rect 크기(px), z = 빛 가중치, w = 어둠 가중치
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                float4 instanceData : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            fixed4 _Color;
            float4 _ClipRect;

            fixed4 _ShadowColor;
            float _ShadowAlpha;
            float _EdgeMargin, _CornerRadius, _EdgeSoftness;
            float _NoiseScale, _WriggleAmount, _WriggleSpeed, _WarpAmount, _WarpSpeed, _InnerVariation;

            float4 _LightColor;
            float _StarCellSize, _StarDensity, _StarSpeed, _StarSharpness, _StarSize, _StarRayLength, _StarIntensity;

            float4 _DarkColor;
            float _WispScale, _WispSpeed, _WispSharpness, _WispPulseSpeed, _WispPulseThreshold, _WispEdgeBias, _WispIntensity;

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.instanceData = v.instanceData;
                o.color = v.color * _Color;
                return o;
            }

            // ---------- 노이즈 ----------
            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float2 Hash22(float2 p)
            {
                float n = Hash21(p);
                return float2(n, Hash21(p + n + 17.17));
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);

                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float Fbm(float2 p)
            {
                float sum = 0.0;
                float amp = 0.5;
                for (int k = 0; k < 4; k++)
                {
                    sum += ValueNoise(p) * amp;
                    p = p * 2.03 + float2(17.1, 9.2);
                    amp *= 0.5;
                }
                return sum / 0.9375;
            }

            // 중심이 원점인 둥근 사각형의 부호 있는 거리 (안쪽이 음수, 단위 px)
            float RoundedBoxSdf(float2 p, float2 halfSize, float radius)
            {
                radius = min(radius, min(halfSize.x, halfSize.y));
                float2 q = abs(p) - halfSize + radius;
                return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - radius;
            }

            // ---------- 속성 효과 ----------
            // 격자 셀마다 하나씩 놓인 별이 서로 다른 박자로 아주 잠깐씩만 반짝인다
            float Starlight(float2 p, float t)
            {
                float2 gridPos = p / _StarCellSize;
                float2 cell = floor(gridPos);
                float2 local = frac(gridPos) - 0.5;

                float2 rnd = Hash22(cell);
                float exists = step(Hash21(cell + 31.7), _StarDensity);

                float2 offset = (rnd - 0.5) * 0.6;
                float2 d = (local - offset) * _StarCellSize; // px

                float phase = rnd.x * 6.2831;
                float speed = _StarSpeed * (0.6 + rnd.y * 0.8);
                float twinkle = pow(saturate(sin(t * speed + phase)), _StarSharpness);

                float core = exp(-dot(d, d) / (_StarSize * _StarSize));
                float rayLen = max(_StarRayLength, 1e-3);
                float rays = exp(-abs(d.x) / 0.7) * exp(-abs(d.y) / rayLen)
                           + exp(-abs(d.y) / 0.7) * exp(-abs(d.x) / rayLen);

                return (core + rays * 0.5) * twinkle * exists;
            }

            // 위로 흘러가는 가는 연기 줄기. 느린 펄스가 지역마다 켜졌다 꺼져 간간이 피어오른다
            float DarkAura(float2 p, float sdf, float t)
            {
                float2 q = p / _WispScale;
                float2 flow = float2(Fbm(q * 0.5 + t * 0.1), Fbm(q * 0.5 - t * 0.1 + 5.3));
                float n = Fbm(q + flow * 1.5 + float2(0.0, -t * _WispSpeed));
                float ridge = pow(1.0 - abs(n * 2.0 - 1.0), _WispSharpness);

                float pulseNoise = ValueNoise(float2(p.x / 120.0 + 3.1, p.y / 90.0 + t * _WispPulseSpeed));
                float pulse = smoothstep(_WispPulseThreshold, _WispPulseThreshold + 0.2, pulseNoise);

                // 실루엣 가장자리 근처에서 더 진하게
                float edgeBias = lerp(0.35, 1.0, saturate(1.0 + sdf / _WispEdgeBias));

                return ridge * pulse * edgeBias;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float t = _Time.y;
                float2 size = max(IN.instanceData.xy, 1.0);
                float lightWeight = IN.instanceData.z;
                float darkWeight = IN.instanceData.w;
                float2 p = (IN.texcoord - 0.5) * size; // 중심 기준 px 좌표

                // 덩어리째 일렁이는 저주파 왜곡
                float2 wq = p / (_NoiseScale * 3.0);
                float2 warp = float2(Fbm(wq + t * _WarpSpeed), Fbm(wq - t * _WarpSpeed + 7.7)) - 0.5;
                float2 pw = p + warp * 2.0 * _WarpAmount;

                // 가장자리를 흐르는 노이즈로 밀어내 꿈틀대게
                float2 nq = pw / _NoiseScale;
                float wriggle = Fbm(nq + float2(t * _WriggleSpeed, -t * _WriggleSpeed * 0.6)) - 0.5;

                float2 halfSize = max(size * 0.5 - _EdgeMargin, 1.0);
                float sdf = RoundedBoxSdf(pw, halfSize, _CornerRadius) + wriggle * 2.0 * _WriggleAmount;

                float mask = 1.0 - smoothstep(-_EdgeSoftness, 0.0, sdf);
                float inner = 1.0 - smoothstep(-_EdgeSoftness * 2.5, -_EdgeSoftness, sdf); // 효과는 안쪽에만

                // 속은 거의 불투명하게 두고, 연기 결은 색에만 살짝 얹는다 (알파를 깎으면 회색으로 떠 보인다)
                float smoke = Fbm(nq * 0.7 - t * 0.05);
                float alpha = mask * _ShadowAlpha;
                float3 shadowRgb = _ShadowColor.rgb + smoke * _InnerVariation * 0.02;

                float3 emission = 0.0;

                if (lightWeight > 0.001)
                {
                    emission += _LightColor.rgb * Starlight(p, t) * _StarIntensity * lightWeight * inner;
                }

                if (darkWeight > 0.001)
                {
                    emission += _DarkColor.rgb * DarkAura(pw, sdf, t) * _WispIntensity * darkWeight * mask;
                }

                fixed4 col;
                col.a = alpha * IN.color.a;
                col.rgb = (shadowRgb * IN.color.rgb * alpha + emission * mask) * IN.color.a;

                #ifdef UNITY_UI_CLIP_RECT
                col *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(col.a - 0.001);
                #endif

                return col;
            }
            ENDCG
        }
    }
}
