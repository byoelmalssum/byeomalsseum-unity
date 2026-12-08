// '논틀밭틀 · 고샅' 행성 셰이더 v7 (URP)
// 색과 질감은 이 머티리얼 Inspector에서 직접 조절하세요.
Shader "ByeolMalsseum/NonteulGosatSurface"
{
    Properties
    {
        [Header(Soil  Surface)]
        _SoilDark       ("흙 - 골짜기", Color) = (0.40, 0.28, 0.22, 1)
        _SoilLight      ("흙 - 비탈", Color) = (0.55, 0.41, 0.32, 1)
        _PeakColor      ("흙 - 봉우리", Color) = (0.74, 0.62, 0.51, 1)
        _PeakAmount     ("봉우리 밝기 정도", Range(0, 1)) = 0.9

        [Header(Raised Land and Field)]
        _LandColor      ("솟은 땅 색", Color) = (0.64, 0.50, 0.40, 1)
        _FieldColor     ("솟은 밭 색", Color) = (0.55, 0.42, 0.32, 1)
        _GreenTint      ("섞을 초록색", Color) = (0.50, 0.60, 0.32, 1)
        _LandGreen      ("솟은 땅 초록 섞기", Range(0, 1)) = 0.12
        _FieldGreen     ("솟은 밭 초록 섞기", Range(0, 1)) = 0.3

        [Header(Narrow Path)]
        _PathColor      ("좁은 길 색", Color) = (0.82, 0.74, 0.64, 1)
        _PathAmount     ("좁은 길 진하기", Range(0, 1)) = 0.85
        _PathEdgeShade  ("길 가장자리 그늘", Range(0, 1)) = 0.3

        [Header(Texture)]
        _GrainAmount    ("흙 알갱이 질감", Range(0, 0.5)) = 0.15
        _GrainScale     ("흙 알갱이 크기 (클수록 잘게)", Float) = 160
        _FurrowAmount   ("밭고랑 질감", Range(0, 1)) = 0.4
        _FurrowFreq     ("밭고랑 촘촘함", Float) = 120
        _PebbleAmount   ("길 자갈 질감", Range(0, 1)) = 0.3
        _BumpStrength   ("질감 요철 세기", Range(0, 0.01)) = 0.002

        [Header(Light)]
        _ShadowLevel    ("그늘 밝기", Range(0, 1)) = 0.5
        _AmbientStrength("주변광", Range(0, 1.5)) = 0.4
        _Brightness     ("전체 밝기", Range(0.5, 1.5)) = 1

        [Header(Byeolmalsseum Planet Light)]
        _LitAmount      ("Lit Amount", Range(0, 1)) = 1
        _LitBright      ("Lit Bright", Range(0, 1)) = 1
        _GlowColor      ("Glow Color", Color) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _SoilDark, _SoilLight, _PeakColor;
                float4 _LandColor, _FieldColor, _GreenTint, _PathColor;
                float  _PeakAmount, _LandGreen, _FieldGreen, _PathAmount, _PathEdgeShade;
                float  _GrainAmount, _GrainScale, _FurrowAmount, _FurrowFreq, _PebbleAmount, _BumpStrength;
                float  _ShadowLevel, _AmbientStrength, _Brightness;
                float  _LitAmount, _LitBright;
                float4 _GlowColor;
            CBUFFER_END

            // 별말씀 행성우주: 빛을 잃은 흑백 → 별빛을 받아 원래 색 (PlanetLight가 값을 넣어줌)
            float3 ApplyLit(float3 c)
            {
                float g = dot(c, float3(0.3, 0.59, 0.11));
                return lerp(g.xxx, c, _LitAmount) * _LitBright + _GlowColor.rgb;
            }

            // 스크립트가 넘겨주는 값 (길 폭은 모양과 맞춰야 함)
            float _GeoPathWidth;
            float _GeoRingOn;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 uv0        : TEXCOORD0;  // x 솟은 덩어리, y 밭, z 길 노이즈, w 능선
                float4 uv1        : TEXCOORD1;  // xyz 밭고랑 방향, w 밭두렁 길 거리
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 dirOS      : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                float4 data0      : TEXCOORD3;
                float4 data1      : TEXCOORD4;
                float  fogFactor  : TEXCOORD5;
            };

            float3 Hash33(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            float3 GradHash(float3 p)
            {
                p = float3(dot(p, float3(127.1, 311.7, 74.7)),
                           dot(p, float3(269.5, 183.3, 246.1)),
                           dot(p, float3(113.5, 271.9, 124.6)));
                return -1.0 + 2.0 * frac(sin(p) * 43758.5453123);
            }

            float GNoise(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                float3 u = f * f * (3.0 - 2.0 * f);
                float n000 = dot(GradHash(i + float3(0,0,0)), f - float3(0,0,0));
                float n100 = dot(GradHash(i + float3(1,0,0)), f - float3(1,0,0));
                float n010 = dot(GradHash(i + float3(0,1,0)), f - float3(0,1,0));
                float n110 = dot(GradHash(i + float3(1,1,0)), f - float3(1,1,0));
                float n001 = dot(GradHash(i + float3(0,0,1)), f - float3(0,0,1));
                float n101 = dot(GradHash(i + float3(1,0,1)), f - float3(1,0,1));
                float n011 = dot(GradHash(i + float3(0,1,1)), f - float3(0,1,1));
                float n111 = dot(GradHash(i + float3(1,1,1)), f - float3(1,1,1));
                return lerp(lerp(lerp(n000, n100, u.x), lerp(n010, n110, u.x), u.y),
                            lerp(lerp(n001, n101, u.x), lerp(n011, n111, u.x), u.y), u.z);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformWorldToHClip(OUT.positionWS);
                OUT.dirOS      = IN.positionOS.xyz;
                OUT.normalWS   = normalize(TransformObjectToWorldNormal(IN.normalOS));
                OUT.data0      = IN.uv0;
                OUT.data1      = IN.uv1;
                OUT.fogFactor  = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float  plot  = IN.data0.x;
                float  field = IN.data0.y;
                float  n2    = IN.data0.z;
                float  ridge = IN.data0.w;
                float3 fdir  = IN.data1.xyz;
                float  ringD = IN.data1.w;
                float3 dir   = normalize(IN.dirOS);

                float pw = max(_GeoPathWidth, 1e-4);

                // ── 흙 표면: 골짜기 → 비탈 → 봉우리 ──
                float3 col = lerp(_SoilDark.rgb, _SoilLight.rgb, smoothstep(0.0, 0.6, ridge));
                col = lerp(col, _PeakColor.rgb, smoothstep(0.45, 0.95, ridge) * _PeakAmount);

                // ── 솟은 땅·밭 (초록 살짝) ──
                float  furrow = 0.5 + 0.5 * cos(dot(dir, normalize(fdir + 1e-5)) * _FurrowFreq * 6.2832);
                float3 pcol   = lerp(_LandColor.rgb, _FieldColor.rgb, field);
                pcol *= 1.0 + (furrow - 0.5) * _FurrowAmount * field;
                pcol  = lerp(pcol, _GreenTint.rgb, lerp(_LandGreen, _FieldGreen, field));
                col   = lerp(col, pcol, plot);

                // ── 좁은 길 ──
                float path  = 1.0 - smoothstep(pw * 0.6, pw, abs(n2));
                float ring  = (1.0 - smoothstep(pw * 0.6, pw, abs(ringD))) * _GeoRingOn;
                float pathM = max(path, ring) * (1.0 - plot);
                float edgeP = 1.0 - smoothstep(pw, pw * 1.8, min(abs(n2), lerp(1.0, abs(ringD), _GeoRingOn)));
                col *= 1.0 - (edgeP - pathM) * _PathEdgeShade * (1.0 - plot);   // 길 가장자리 그늘

                float3 pc  = dir * _GrainScale * 0.5;
                float3 pr  = Hash33(floor(pc) + 13.0);
                float3 pv  = frac(pc) - (0.3 + pr * 0.4);
                pv -= dir * dot(pv, dir);
                float pebble = (1.0 - smoothstep(0.08, 0.2, length(pv))) * step(0.5, pr.z) * _PebbleAmount;
                float3 pathC = _PathColor.rgb * (1.0 + pebble * 0.25);
                col = lerp(col, pathC, pathM * _PathAmount);

                // ── 흙 알갱이 질감 ──
                float grain = GNoise(dir * _GrainScale) * 0.6 + GNoise(dir * _GrainScale * 2.3 + 7.1) * 0.4;
                col *= (1.0 + grain * _GrainAmount) * _Brightness;

                // ── 질감 요철 ──
                float H = grain * _GrainAmount + (furrow - 0.5) * _FurrowAmount * field * plot + pebble * pathM;
                float3 n    = normalize(IN.normalWS);
                float3 dpdx = ddx(IN.positionWS);
                float3 dpdy = ddy(IN.positionWS);
                float  dhdx = ddx(H);
                float  dhdy = ddy(H);
                float3 r1   = cross(dpdy, n);
                float3 r2   = cross(n, dpdx);
                float  det  = dot(dpdx, r1);
                float3 nb   = abs(det) > 1e-12
                            ? normalize(abs(det) * n - sign(det) * _BumpStrength * (dhdx * r1 + dhdy * r2))
                            : n;

                // ── 빛 ──
                Light  L     = GetMainLight();
                float  wrap  = saturate(dot(nb, L.direction) * 0.6 + 0.4);
                float  shade = lerp(_ShadowLevel, 1.0, wrap);
                float3 lit   = col * shade * L.color + col * SampleSH(nb) * _AmbientStrength;

                return half4(MixFog(ApplyLit(lit), IN.fogFactor), 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
