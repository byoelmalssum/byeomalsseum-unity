// '살천스럽다 · 맵짜다' 행성 — 매끈한 얼음 + 달 표면 + 날카로운 무늬 (URP)
// 값은 SalcheonMaepjjaPlanet 스크립트 Inspector에서 조절하세요.
Shader "ByeolMalsseum/SalcheonIce"
{
    Properties
    {
        _Black           ("Black", Color) = (0.07, 0.08, 0.10, 1)
        _Gray            ("Gray", Color) = (0.46, 0.48, 0.51, 1)
        _BlueGray        ("Blue Gray", Color) = (0.38, 0.47, 0.57, 1)
        _DullSky         ("Dull Sky", Color) = (0.60, 0.71, 0.81, 1)
        _PaleSky         ("Pale Sky", Color) = (0.86, 0.91, 0.96, 1)
        _ColorScale      ("Color Scale", Float) = 1.3
        _ColorSoftness   ("Color Softness", Range(0, 1)) = 0.6
        _DarkAmount      ("Dark Amount", Range(0, 1)) = 0.35
        _Smoothness      ("Smoothness", Range(0, 1)) = 0.88
        _Specular        ("Specular", Range(0, 2)) = 0.9
        _Reflection      ("Reflection", Range(0, 1)) = 0.45
        _IceDepth        ("Ice Depth", Range(0, 1)) = 0.6
        _Frost           ("Frost", Range(0, 1)) = 0.2
        _FrostCoverage   ("Frost Coverage", Range(0, 1)) = 0.6
        _FrostEdge       ("Frost Edge", Range(0, 1)) = 0.4
        _NeedleDensity   ("Needle Density", Float) = 18
        _NeedleLength    ("Needle Length", Range(0.2, 0.95)) = 0.85
        _NeedleThickness ("Needle Thickness", Float) = 0.045
        _FrostWhiteness  ("Frost Whiteness", Range(0, 1)) = 0.75
        _GrainAmount     ("Grain Amount", Range(0, 1)) = 0.5
        _GrainScale      ("Grain Scale", Float) = 70
        _FrostBump       ("Frost Bump", Float) = 0.004
        _FrostSparkle    ("Frost Sparkle", Range(0, 2)) = 0.8
        _FrostColor      ("Frost Color", Color) = (0.86, 0.91, 0.98, 1)
        _ColdRim         ("Cold Rim", Range(0, 1)) = 0.4
        _RimColor        ("Rim Color", Color) = (0.72, 0.86, 1.0, 1)
        _Brightness      ("Brightness", Float) = 1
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
                float4 _Black, _Gray, _BlueGray, _DullSky, _PaleSky, _FrostColor, _RimColor;
                float  _ColorScale, _ColorSoftness, _DarkAmount;
                float  _Smoothness, _Specular, _Reflection, _IceDepth, _Frost;
                float  _FrostCoverage, _FrostEdge, _NeedleDensity, _NeedleLength, _NeedleThickness, _FrostWhiteness;
                float  _GrainAmount, _GrainScale, _FrostBump, _FrostSparkle;
                float  _ColdRim, _Brightness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 uv0        : TEXCOORD0;   // x 구덩이 안쪽, y 구덩이 테두리
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 dirOS      : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                float2 crater     : TEXCOORD3;
                float  fogFactor  : TEXCOORD4;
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

            float Fbm3(float3 p)
            {
                return GNoise(p) * 0.55 + GNoise(p * 2.07 + 3.1) * 0.3 + GNoise(p * 4.13 + 7.7) * 0.15;
            }

            // ── 얼음 바늘: 사방으로 엇갈리는 가늘고 뾰족한 서리 결정 (한 겹) ──
            // 칸마다 바늘 2개가 비슷한 방향으로 부채처럼 뻗고, 겹친 곳은 더 하얗게 쌓임
            float NeedleLayer(float3 dir, float scale, float seed, float width)
            {
                float3 p  = dir * scale;
                float3 ip = floor(p);
                float  aa = max(length(fwidth(p)), 1e-4);
                float  res = 0.0;
                [unroll] for (int k = -1; k <= 1; k++)
                [unroll] for (int j = -1; j <= 1; j++)
                [unroll] for (int i = -1; i <= 1; i++)
                {
                    float3 g    = float3(i, j, k);
                    float3 h    = Hash33(ip + g + seed);
                    float3 h2   = Hash33(ip + g + seed + 53.0);
                    float3 cdir = normalize(ip + g + h + 1e-4);
                    float  front = step(0.0, dot(cdir, dir));
                    float3 r2   = Hash33(ip + g + seed + 17.0) * 2.0 - 1.0;
                    float3 t1   = r2 - cdir * dot(r2, cdir);
                    t1 /= max(length(t1), 1e-4);
                    float3 t2   = cross(cdir, t1);
                    float3 v0   = p - cdir * scale;
                    v0 -= cdir * dot(v0, cdir);

                    [unroll] for (int m = 0; m < 2; m++)
                    {
                        float  ang = (m == 0) ? 0.0 : (h2.y - 0.5) * 0.6;          // 부채처럼 살짝 벌어짐
                        float3 tt  = t1 * cos(ang) + t2 * sin(ang);
                        float3 off = (m == 0) ? float3(0, 0, 0) : (h2 - 0.5) * 0.6;
                        float3 v   = v0 - off + cdir * dot(off, cdir);
                        float  L   = _NeedleLength * (0.5 + 0.5 * (m == 0 ? h.z : h2.z));
                        float  s   = clamp(dot(v, tt), -L, L);
                        float  dist  = length(v - tt * s);
                        float  taper = 1.0 - pow(abs(s) / L, 2.0);              // 양 끝이 뾰족하게
                        float  w     = width * (0.25 + 0.75 * taper);
                        float  lineV = 1.0 - smoothstep(w - aa, w + aa, dist);
                        float  halo  = exp(-pow(dist / (w * 4.0 + aa), 2.0)) * taper * 0.25;   // 얼음 결정의 은은한 번짐
                        float  val   = saturate(lineV + halo) * (0.55 + 0.45 * (m == 0 ? h.x : h2.x)) * front;
                        res = 1.0 - (1.0 - res) * (1.0 - val * 0.75);          // 겹칠수록 하얗게 쌓임
                    }
                }
                return res;
            }

            // ── 얼음 알갱이: 오돌토돌 얼어붙은 결정 알갱이 ──
            float Grains(float3 dir, float scale)
            {
                float3 p  = dir * scale;
                float3 ip = floor(p);
                float3 fp = p - ip;
                float  f1 = 8.0, hv = 0.0;
                [unroll] for (int k = -1; k <= 1; k++)
                [unroll] for (int j = -1; j <= 1; j++)
                [unroll] for (int i = -1; i <= 1; i++)
                {
                    float3 g = float3(i, j, k);
                    float3 r = g + Hash33(ip + g + 41.0) - fp;
                    float  d = dot(r, r);
                    if (d < f1) { f1 = d; hv = Hash33(ip + g + 77.0).x; }
                }
                f1 = sqrt(f1);
                return (1.0 - smoothstep(0.15, 0.6, f1)) * (0.4 + 0.6 * hv);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformWorldToHClip(OUT.positionWS);
                OUT.dirOS      = IN.positionOS.xyz;
                OUT.normalWS   = normalize(TransformObjectToWorldNormal(IN.normalOS));
                OUT.crater     = IN.uv0.xy;
                OUT.fogFactor  = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 dir = normalize(IN.dirOS);
                float3 n   = normalize(IN.normalWS);
                float3 V   = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float  NdotV = saturate(dot(n, V));

                // ── 색: 옅은 하늘 · 탁한 하늘 · 청회색 · 회색이 부드럽게 섞임 ──
                float3 warp = float3(GNoise(dir * 1.4 + 2.3), GNoise(dir * 1.4 + 9.1), GNoise(dir * 1.4 + 15.7)) * 0.6;
                float3 q    = dir * _ColorScale + warp;
                float  sharp = lerp(9.0, 2.0, _ColorSoftness);
                float  w1 = exp(Fbm3(q + 3.1)  * sharp);
                float  w2 = exp(Fbm3(q + 17.3) * sharp);
                float  w3 = exp(Fbm3(q + 29.7) * sharp) * 0.9;
                float  w4 = exp(Fbm3(q + 41.9) * sharp) * 0.6;
                float3 col = (_PaleSky.rgb * w1 + _DullSky.rgb * w2 + _BlueGray.rgb * w3 + _Gray.rgb * w4) / (w1 + w2 + w3 + w4);

                // 어둡게 가라앉은 영역 (검정·짙은 회색) — 경계는 부드럽게
                float dk = Fbm3(q * 0.8 + 55.0) + 0.25 * GNoise(dir * 6.0 + 9.0);
                float darkT = smoothstep(0.45 - _DarkAmount * 0.6, 0.75 - _DarkAmount * 0.6, dk + 0.25);
                float3 darkC = lerp(_Gray.rgb * 0.55, _Black.rgb, smoothstep(0.2, 0.8, darkT));
                col = lerp(col, darkC, darkT * 0.85);

                // ── 달 표면: 구덩이 안은 그늘지고, 테두리는 서리로 밝게 ──
                float inside = IN.crater.x, rim = IN.crater.y;
                col = lerp(col, col * 0.62 + _BlueGray.rgb * 0.08, inside * 0.7);
                col = lerp(col, _PaleSky.rgb, rim * (1.0 - inside) * 0.35);

                // ── 날카로운 얼음 결정 질감: 엇갈린 얼음 바늘 서리 + 얼음 알갱이 ──
                float fe = lerp(0.2, 0.03, _FrostEdge);
                float ft = lerp(0.4, -0.4, _FrostCoverage);
                float dens = lerp(0.12, 1.0, smoothstep(ft - fe, ft + fe, Fbm3(dir * 1.4 + 77.0)));

                float n1 = NeedleLayer(dir, _NeedleDensity,        0.0,  _NeedleThickness);
                float n2 = NeedleLayer(dir, _NeedleDensity * 1.8, 31.0,  _NeedleThickness * 0.8);
                float n3 = NeedleLayer(dir, _NeedleDensity * 3.1, 67.0,  _NeedleThickness * 0.65);
                float needles = max(n1, max(n2 * 0.75, n3 * 0.55));
                float deep    = max(n2, n3);
                float grain   = Grains(dir, _GrainScale) * _GrainAmount;
                float frost   = saturate(needles * dens);

                col = lerp(col, col * 0.85 + _FrostColor.rgb * 0.15, dens * 0.35);          // 서리 앉은 곳은 뿌옇게
                col = lerp(col, col * 0.75 + _BlueGray.rgb * 0.12, deep * dens * 0.4);       // 아래 겹 바늘은 얼음 속에 비친 듯
                col = lerp(col, _FrostColor.rgb * 0.95, grain * dens * 0.45);              // 얼음 알갱이
                col = lerp(col, _FrostColor.rgb, frost * _FrostWhiteness);                 // 위 겹 얼음 바늘

                // ── 얼음 속 깊이감: 보는 각도에 따라 안쪽 무늬가 비쳐 보임 ──
                float3 vOS = normalize(TransformWorldToObjectDir(V));
                float inner = GNoise((dir - vOS * _IceDepth * 0.06) * 9.0) * 0.5 + 0.5;
                col = lerp(col, col * 0.85 + _PaleSky.rgb * 0.15, inner * _IceDepth * 0.5);

                // 서리 알갱이
                float3 fh = Hash33(floor(dir * 300.0));
                col = lerp(col, _PaleSky.rgb, step(1.0 - _Frost * 0.15, fh.x) * 0.6);

                col *= _Brightness;

                // ── 결정 요철 ──
                float  Hh   = needles * dens + grain * dens * 0.5;
                float3 dpdx = ddx(IN.positionWS);
                float3 dpdy = ddy(IN.positionWS);
                float  dhdx = ddx(Hh);
                float  dhdy = ddy(Hh);
                float3 r1   = cross(dpdy, n);
                float3 r2   = cross(n, dpdx);
                float  det  = dot(dpdx, r1);
                n = abs(det) > 1e-12 ? normalize(abs(det) * n - sign(det) * _FrostBump * (dhdx * r1 + dhdy * r2)) : n;
                NdotV = saturate(dot(n, V));

                // ── 빛: 차갑게 매끈한 얼음 ──
                Light  L    = GetMainLight();
                float  wrap = saturate(dot(n, L.direction) * 0.55 + 0.45);
                float3 diffuse = col * lerp(0.28, 1.0, wrap) * L.color + col * SampleSH(n) * 0.25;

                float3 H    = normalize(L.direction + V);
                float  smoothV = _Smoothness * (1.0 - dens * 0.35);
                float  gloss = lerp(16.0, 384.0, smoothV);
                float  spec  = pow(saturate(dot(n, H)), gloss) * _Specular * (gloss + 8.0) / 64.0;
                float3 specC = spec * L.color * lerp(float3(1,1,1), _RimColor.rgb, 0.3);
                float  glint = frost * pow(saturate(dot(n, H)), 48.0) * _FrostSparkle * 3.0;   // 얼음 바늘 반짝임
                specC += glint * L.color;

                float3 Rv    = reflect(-V, n);
                float  fres  = 0.04 + 0.96 * pow(1.0 - NdotV, 5.0);
                float3 env   = GlossyEnvironmentReflection(Rv, 1.0 - smoothV, 1.0);
                float3 refl  = env * fres * _Reflection * 1.5 + _RimColor.rgb * fres * _Reflection * 0.3;

                float3 rimLight = _RimColor.rgb * pow(1.0 - NdotV, 3.0) * _ColdRim;

                float3 final = diffuse + specC + refl + rimLight;
                return half4(MixFog(final, IN.fogFactor), 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
