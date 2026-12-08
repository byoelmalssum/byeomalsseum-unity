// '길차다 · 우북하다' 행성 셰이더 v2 (URP)
// 거친 덤불 풀 + 표면을 기어가는 나무뿌리. 수치는 GilchadaUbukPlanet 스크립트에서 조절하세요.
Shader "ByeolMalsseum/GilchadaFur"
{
    Properties
    {
        _FurLength       ("Fur Length", Float) = 0.28
        _StrandDensity   ("Strand Density", Float) = 150
        _Thickness       ("Strand Thickness", Range(0.1, 1)) = 0.8
        _ClumpDensity    ("Clump Density", Float) = 34
        _ClumpStrength   ("Clump Strength", Range(0, 1)) = 0.8
        _Messiness       ("Messiness", Range(0, 1.5)) = 0.75
        _Droop           ("Droop", Range(0, 1)) = 0.2
        _WindStrength    ("Wind Strength", Range(0, 1)) = 0.12
        _WindSpeed       ("Wind Speed", Range(0, 5)) = 1
        _RootWidth       ("Root Width", Range(0.01, 0.3)) = 0.09
        _RootHeight      ("Root Height", Float) = 0.05
        _RootColor       ("Root Color", Color) = (0.40, 0.29, 0.24, 1)
        _RootDarkColor   ("Root Dark Color", Color) = (0.15, 0.10, 0.08, 1)
        _SoilColor       ("Soil Color", Color) = (0.31, 0.23, 0.21, 1)
        _SpeckleColor    ("Speckle Color", Color) = (0.93, 0.95, 0.90, 1)
        _SpeckleAmount   ("Speckle Amount", Range(0, 0.6)) = 0.22
        _DeadAmount      ("Dead Strand Amount", Range(0, 0.4)) = 0.08
        _Roughness       ("Roughness", Range(0, 1)) = 0.85
        _TipLighten      ("Tip Lighten", Range(0, 1)) = 0.15
        _RootDarkness    ("Grass Shadow", Range(0, 1)) = 0.8
        _AmbientStrength ("Ambient Strength", Range(0, 1.5)) = 0.6
        _RimColor        ("Rim Color", Color) = (0.55, 0.75, 0.40, 1)
        _RimStrength     ("Rim Strength", Range(0, 2)) = 0.12
        _LitAmount       ("Lit Amount", Range(0, 1)) = 1
        _LitBright       ("Lit Bright", Range(0, 1)) = 1
        _GlowColor       ("Glow Color", Color) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float  _FurLength, _StrandDensity, _Thickness, _ClumpDensity, _ClumpStrength, _Messiness;
                float  _Droop, _WindStrength, _WindSpeed;
                float  _RootWidth, _RootHeight;
                float4 _RootColor, _RootDarkColor, _SoilColor, _SpeckleColor;
                float  _SpeckleAmount, _DeadAmount, _Roughness, _TipLighten, _RootDarkness, _AmbientStrength;
                float4 _RimColor;
                float  _RimStrength;
                float  _LitAmount, _LitBright;
                float4 _GlowColor;
            CBUFFER_END

            // 별말씀 행성우주: 빛을 잃은 흑백 → 별빛을 받아 원래 색 (PlanetLight가 값을 넣어줌)
            float3 ApplyLit(float3 c)
            {
                float g = dot(c, float3(0.3, 0.59, 0.11));
                return lerp(g.xxx, c, _LitAmount) * _LitBright + _GlowColor.rgb;
            }

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 color      : COLOR;      // rgb 바탕색, a 풀 길이
                float4 uv1        : TEXCOORD1;  // x 껍질높이, y 점박이영역, z 뿌리영역, w 흙영역
                float3 uv2        : TEXCOORD2;  // 풀 눕는 방향
                float4 uv3        : TEXCOORD3;  // 뿌리 좌표 + 두께변화
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 baseDirOS  : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float4 color      : TEXCOORD3;
                float4 data       : TEXCOORD4;
                float4 rootQ      : TEXCOORD5;
                float2 misc       : TEXCOORD6;  // x 풀 길이, y 포그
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
                float h    = IN.uv1.x;
                float len  = _FurLength * IN.color.a;
                float3 nOS = normalize(IN.normalOS);

                // 헝클어짐: 덤불마다 다른 방향으로 눕기
                float3 flow  = IN.uv2 - nOS * dot(IN.uv2, nOS);
                float3 posOS = IN.positionOS.xyz + nOS * (len * h) + flow * (h * h * len * _Messiness);

                float3 posWS = TransformObjectToWorld(posOS);
                float3 nWS   = normalize(TransformObjectToWorldNormal(nOS));

                float3 down     = float3(0, -1, 0);
                float3 droopDir = down - nWS * dot(down, nWS);
                float  t        = _Time.y * _WindSpeed;
                float3 wind     = float3(sin(t + posWS.y * 2.3 + posWS.z * 1.7),
                                         sin(t * 0.7 + posWS.x * 2.1) * 0.5,
                                         cos(t * 0.83 + posWS.x * 1.9 + posWS.y * 1.3));
                wind -= nWS * dot(wind, nWS);
                float scale = length(TransformObjectToWorldDir(float3(1, 0, 0), false));
                posWS += (droopDir * _Droop + wind * _WindStrength) * (h * h * len * scale);

                OUT.positionWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.baseDirOS  = normalize(IN.positionOS.xyz);
                OUT.normalWS   = nWS;
                OUT.color      = IN.color;
                OUT.data       = IN.uv1;
                OUT.rootQ      = IN.uv3;
                OUT.misc       = float2(len, ComputeFogFactor(OUT.positionCS.z));
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float  h           = IN.data.x;
                float  speckRegion = IN.data.y;
                float  rootRegion  = IN.data.z;
                float  heightAbs   = h * IN.misc.x;
                float3 dir         = normalize(IN.baseDirOS);

                float3 n         = normalize(IN.normalWS);
                Light  light     = GetMainLight();
                float  ndl       = saturate(dot(n, light.direction) * 0.75 + 0.25);
                float3 lightTerm = light.color * ndl + SampleSH(n) * _AmbientStrength;

                // ───────── 나무뿌리 ─────────
                float rootH = 0.0;
                float rootX = 1.0;
                if (rootRegion > 0.01)
                {
                    float3 q  = IN.rootQ.xyz;
                    float  w  = _RootWidth * IN.rootQ.w * rootRegion;     // 끝으로 갈수록 가늘어짐
                    float  n1 = GNoise(q);
                    float  x1 = abs(n1) / max(w, 1e-4);
                    float  h1 = sqrt(saturate(1.0 - x1 * x1));            // 둥근 단면

                    float  n2   = GNoise(q * 2.7 + 17.0);                  // 잔뿌리
                    float  w2   = w * 0.45;
                    float  x2   = abs(n2) / max(w2, 1e-4);
                    float  near = saturate(1.0 - abs(n1) / max(w * 5.0, 1e-4));
                    float  h2   = sqrt(saturate(1.0 - x2 * x2)) * 0.55 * near;

                    if (h1 >= h2) { rootH = h1; rootX = x1; }
                    else          { rootH = h2; rootX = x2; }
                    rootH *= saturate(rootRegion * 1.5);
                }

                float rootTop = rootH * _RootHeight;
                if (rootH > 0.0 && heightAbs <= rootTop)
                {
                    float  shade = sqrt(saturate(1.0 - rootX * rootX));                       // 원통 음영
                    float  grain = 0.7 + 0.3 * sin(rootX * 16.0 + GNoise(IN.rootQ.xyz * 22.0) * 5.0); // 껍질 결
                    float  crack = smoothstep(0.0, 0.08, abs(GNoise(IN.rootQ.xyz * 45.0)));  // 갈라진 틈
                    float3 bark  = lerp(_RootDarkColor.rgb, _RootColor.rgb, saturate(shade * grain));
                    bark *= lerp(0.5, 1.0, crack);
                    float  rao   = lerp(0.55, 1.0, saturate(heightAbs / max(rootTop, 1e-5)));
                    float3 rc    = MixFog(ApplyLit(bark * lightTerm * rao), IN.misc.y);
                    return half4(rc, 1.0);
                }

                // ───────── 덤불 (우거짐) ─────────
                float3 pc  = dir * _ClumpDensity;
                float3 rc3 = Hash33(floor(pc) + 71.0);
                float3 vc  = frac(pc) - (0.5 + (rc3 - 0.5) * 0.5);
                vc -= dir * dot(vc, dir);
                float  dc   = saturate(length(vc) * 2.0);
                float  tuft = lerp(1.0, (1.0 - dc * 0.75) * lerp(0.5, 1.0, rc3.x), _ClumpStrength);

                // ───────── 풀 가닥 ─────────
                float3 p   = dir * _StrandDensity;
                float3 rnd = Hash33(floor(p));
                float3 v   = frac(p) - (0.5 + (rnd - 0.5) * 0.45);
                v -= dir * dot(v, dir);
                float  d   = length(v) * 2.0;

                float strandLen = lerp(0.3, 1.0, pow(rnd.x, 0.5)) * tuft;
                strandLen *= 1.0 - saturate(rootH * 1.6) * 0.85;   // 뿌리 위는 풀이 짧게 → 뿌리가 드러남
                strandLen  = max(strandLen, 0.02);
                float k = saturate(h / strandLen);

                if (h > 0.001)
                {
                    clip(IN.color.a - 0.03);
                    clip(strandLen - h);
                    clip(_Thickness * (1.0 - k * 0.9) - d);
                }

                // 색 (거친 느낌: 가닥마다 밝기·색 차이 크게)
                float3 albedo = IN.color.rgb;
                albedo *= lerp(1.0 - _Roughness * 0.55, 1.0 + _Roughness * 0.35, rnd.z);
                albedo  = lerp(albedo, albedo * float3(1.2, 1.1, 0.6), rc3.y * 0.35 * _Roughness);
                if (rnd.y < _DeadAmount) albedo = lerp(albedo, _SoilColor.rgb, 0.8);
                float speckP = _SpeckleAmount * lerp(0.1, 1.0, speckRegion);
                float speck  = step(1.0 - speckP, rnd.y);
                albedo  = lerp(albedo, _SpeckleColor.rgb, speck * smoothstep(0.25, 0.9, k));
                albedo *= 1.0 + _TipLighten * k;

                float ao = lerp(1.0 - _RootDarkness, 1.0, pow(k, 0.7));
                ao *= lerp(1.0, 0.65, dc * _ClumpStrength * (1.0 - k));   // 덤불 사이 틈 어둡게

                float3 viewDir = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float  rim     = pow(1.0 - saturate(abs(dot(n, viewDir))), 3.0) * _RimStrength * k;

                float3 col = albedo * lightTerm * ao + _RimColor.rgb * rim;
                col = MixFog(ApplyLit(col), IN.misc.y);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
