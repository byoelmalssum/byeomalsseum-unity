// '살천스럽다 · 맵짜다' 행성 — 몰려드는 어두운 구름 (URP)
// 값은 SalcheonMaepjjaPlanet 스크립트 Inspector에서 조절하세요.
Shader "ByeolMalsseum/SalcheonCloud"
{
    Properties
    {
        _CloudAmount   ("Cloud Amount", Range(0, 1)) = 0.4
        _CloudOpacity  ("Cloud Opacity", Range(0, 1)) = 0.5
        _CloudScale    ("Cloud Scale", Float) = 2.5
        _CloudSoftness ("Cloud Softness", Range(0.02, 0.6)) = 0.3
        _CloudColor    ("Cloud Color", Color) = (0.20, 0.26, 0.33, 1)
        _CloudColor2   ("Cloud Color 2", Color) = (0.03, 0.04, 0.06, 1)
        _CloudDrift    ("Cloud Drift", Float) = 0.05
        _Brightness    ("Brightness", Float) = 1
        _LitAmount       ("Lit Amount", Range(0, 1)) = 1
        _LitBright       ("Lit Bright", Range(0, 1)) = 1
        _GlowColor       ("Glow Color", Color) = (0, 0, 0, 0)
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
                float4 _CloudColor, _CloudColor2;
                float  _CloudAmount, _CloudOpacity, _CloudScale, _CloudSoftness, _CloudDrift, _Brightness;
                float  _LitAmount, _LitBright;
                float4 _GlowColor;
            CBUFFER_END

            // 별말씀 행성우주: 빛을 잃은 흑백 → 별빛을 받아 원래 색 (PlanetLight가 값을 넣어줌)
            float3 ApplyLit(float3 c)
            {
                float g = dot(c, float3(0.3, 0.59, 0.11));
                return lerp(g.xxx, c, _LitAmount) * _LitBright + _GlowColor.rgb;
            }

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 dirOS      : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
            };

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
                OUT.fogFactor  = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 dir = normalize(IN.dirOS);

                // 천천히 흘러가는 구름 (행성 축 둘레로 회전)
                float a = _Time.y * _CloudDrift;
                float c = cos(a), s = sin(a);
                float3 p = float3(dir.x * c - dir.z * s, dir.y, dir.x * s + dir.z * c);

                // 몰려 있는 구름 덩어리 (큰 덩어리 안에 작은 뭉게)
                float3 w = float3(GNoise(p * 1.2 + 4.0), GNoise(p * 1.2 + 8.0), GNoise(p * 1.2 + 12.0)) * 0.8;
                float  cl = GNoise(p * _CloudScale + w) * 0.55
                          + GNoise(p * _CloudScale * 2.1 + w * 1.5 + 3.0) * 0.3
                          + GNoise(p * _CloudScale * 4.3 + 7.0) * 0.15;
                float  cluster = smoothstep(-0.2, 0.4, GNoise(p * 0.9 + 21.0));   // 구름이 모이는 구역
                float  th   = lerp(0.35, -0.25, _CloudAmount);
                float  mask = smoothstep(th, th + _CloudSoftness, cl) * cluster;

                float  darkMix = smoothstep(0.0, 0.6, mask + GNoise(p * 3.0 + 15.0) * 0.3);
                float3 col = lerp(_CloudColor.rgb, _CloudColor2.rgb, darkMix);

                float3 n    = normalize(IN.normalWS);
                Light  L    = GetMainLight();
                float  wrap = saturate(dot(n, L.direction) * 0.5 + 0.5);
                col *= lerp(0.6, 1.0, wrap) * _Brightness;

                // 가장자리에서는 구름이 옅게 (행성 윤곽을 가리지 않도록)
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float  edgeFade = smoothstep(0.0, 0.35, saturate(dot(n, V)));

                float alpha = mask * _CloudOpacity * edgeFade;
                return half4(MixFog(ApplyLit(col), IN.fogFactor), alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
