// '퍼르퍼르 · 하늑하늑' 행성 — 몽글몽글 구름 · 솜사탕 표면 (URP)
// 값은 PeoreuHaneukPlanet 스크립트 Inspector에서 조절하세요.
Shader "ByeolMalsseum/PeoreuCloud"
{
    Properties
    {
        _ColPink       ("Pink", Color) = (1.00, 0.80, 0.88, 1)
        _ColSky        ("Sky", Color) = (0.70, 0.85, 0.98, 1)
        _ColYellow     ("Yellow", Color) = (1.00, 0.95, 0.74, 1)
        _ColWhite      ("White", Color) = (1, 1, 1, 1)
        _ColLavender   ("Lavender", Color) = (0.74, 0.78, 0.96, 1)
        _ColorScale    ("Color Scale", Float) = 1.2
        _ColorSoftness ("Color Softness", Range(0, 1)) = 0.55
        _WhiteAmount   ("White Amount", Range(0, 1)) = 0.15
        _RimGlow       ("Rim Glow", Range(0, 1)) = 0.25
        _Brightness    ("Brightness", Float) = 1
        _FluffLength   ("Fluff Length", Float) = 0.12
        _FluffScale    ("Fluff Scale", Float) = 6
        _FluffDensity  ("Fluff Density", Range(0, 1)) = 0.6
        _FluffSoftness ("Fluff Softness", Range(0.05, 1)) = 0.5
        _Fiber         ("Cotton Fiber", Range(0, 1)) = 0.35
        _Speckle       ("Speckle", Range(0, 1)) = 0.25
        _Sway          ("Sway", Range(0, 1)) = 0.3
        _SwaySpeed     ("Sway Speed", Float) = 0.6
        _LitAmount     ("Lit Amount", Range(0, 1)) = 1
        _LitBright     ("Lit Bright", Range(0, 1)) = 1
        _GlowColor     ("Glow Color", Color) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ColPink, _ColSky, _ColYellow, _ColWhite, _ColLavender;
                float  _ColorScale, _ColorSoftness, _WhiteAmount, _RimGlow, _Brightness;
                float  _FluffLength, _FluffScale, _FluffDensity, _FluffSoftness, _Fiber, _Speckle, _Sway, _SwaySpeed;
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
                float2 uv         : TEXCOORD0;   // x = 솜털 겹 높이 (0 = 행성 몸체)
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 dirOS      : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                float  h          : TEXCOORD3;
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

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float  h     = IN.uv.x;
                float3 nOS   = normalize(IN.normalOS);
                float3 posOS = IN.positionOS.xyz + nOS * (h * _FluffLength);

                // 하늑하늑: 바깥 솜털일수록 살랑살랑
                float  t    = _Time.y * _SwaySpeed;
                float3 wv   = float3(sin(t + posOS.y * 3.1), sin(t * 0.8 + posOS.z * 2.7), cos(t * 0.9 + posOS.x * 2.9));
                wv -= nOS * dot(wv, nOS);
                posOS += wv * (h * h * _Sway * _FluffLength);

                OUT.positionWS = TransformObjectToWorld(posOS);
                OUT.positionCS = TransformWorldToHClip(OUT.positionWS);
                OUT.dirOS      = IN.positionOS.xyz;
                OUT.normalWS   = normalize(TransformObjectToWorldNormal(nOS));
                OUT.h          = h;
                OUT.fogFactor  = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 dir = normalize(IN.dirOS);
                float  h   = IN.h;

                // ── 색: 다섯 색이 경계 없이 번지듯 섞임 ──
                float3 warp = float3(GNoise(dir * 1.3 + 1.7), GNoise(dir * 1.3 + 7.3), GNoise(dir * 1.3 + 13.1)) * 0.7;
                float3 q    = dir * _ColorScale + warp;
                float  sharp = lerp(9.0, 2.0, _ColorSoftness);
                float  w1 = exp(GNoise(q + 3.1)        * sharp);
                float  w2 = exp(GNoise(q * 1.1 + 17.3) * sharp);
                float  w3 = exp(GNoise(q * 0.9 + 29.7) * sharp);
                float  w4 = exp(GNoise(q * 1.2 + 41.9) * sharp) * 0.7;
                float3 col = (_ColPink.rgb * w1 + _ColSky.rgb * w2 + _ColYellow.rgb * w3 + _ColLavender.rgb * w4) / (w1 + w2 + w3 + w4);
                float  wn  = smoothstep(-0.3, 0.4, GNoise(dir * 2.2 + 53.0));
                col = lerp(col, _ColWhite.rgb, _WhiteAmount * wn);

                // ── 솜털: 몽글몽글 솜 뭉치 + 가는 솜사탕 결 ──
                float puff  = abs(GNoise(dir * _FluffScale)) * 0.6 + abs(GNoise(dir * _FluffScale * 2.1 + 5.0)) * 0.4;
                puff = 1.0 - puff * 1.6;
                float fiber = GNoise(dir * _FluffScale * 7.0 + 11.0) * _Fiber;
                float dens  = saturate((puff + fiber - h) / max(_FluffSoftness * 0.6, 0.02));
                float alpha = h <= 0.0001 ? 1.0 : dens * _FluffDensity * pow(saturate(1.0 - h), 1.3);

                col = lerp(col, _ColWhite.rgb, h * 0.45);   // 바깥 솜털은 더 하얗고 보송하게

                // ── 반짝이는 하얀 점 ──
                float3 hs = Hash33(floor(dir * 260.0));
                col = lerp(col, _ColWhite.rgb, step(1.0 - _Speckle * 0.25, hs.x) * 0.7);

                // ── 부드러운 빛 (그늘이 거의 없게) ──
                float3 n    = normalize(IN.normalWS);
                Light  L    = GetMainLight();
                float  wrap = saturate(dot(n, L.direction) * 0.5 + 0.5);
                col *= lerp(0.84, 1.05, wrap);
                float3 viewDir = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float  fres = pow(1.0 - saturate(abs(dot(n, viewDir))), 2.5);
                col = lerp(col, _ColWhite.rgb, fres * _RimGlow);
                col *= _Brightness;

                return half4(MixFog(ApplyLit(col), IN.fogFactor), alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
