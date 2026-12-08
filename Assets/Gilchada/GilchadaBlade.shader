// '길차다 · 우북하다' 행성 — 얼기설기 풀잎 셰이더 (URP)
// GilchadaTangleGrass 스크립트가 값을 넣어주므로 수치는 스크립트에서 조절하세요.
Shader "ByeolMalsseum/GilchadaBlade"
{
    Properties
    {
        _BladeShadow     ("Blade Shadow", Range(0, 1)) = 0.65
        _TipLighten      ("Tip Lighten", Range(0, 1)) = 0.2
        _AmbientStrength ("Ambient Strength", Range(0, 1.5)) = 0.6
        _WindStrength    ("Wind Strength", Range(0, 1)) = 0.35
        _WindSpeed       ("Wind Speed", Range(0, 5)) = 1.3
        _LitAmount       ("Lit Amount", Range(0, 1)) = 1
        _LitBright       ("Lit Bright", Range(0, 1)) = 1
        _GlowColor       ("Glow Color", Color) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }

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
                float _BladeShadow, _TipLighten, _AmbientStrength, _WindStrength, _WindSpeed;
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
                float4 color      : COLOR;      // rgb 잎 색, a 잎 높이(0 뿌리 ~ 1 끝)
                float2 uv0        : TEXCOORD0;  // x 잎 가로, y 잎 세로
                float2 uv1        : TEXCOORD1;  // x 바람 위상, y 잎 길이
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                float4 color      : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float  h     = IN.color.a;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 nWS   = normalize(TransformObjectToWorldNormal(IN.normalOS));

                float  t    = _Time.y * _WindSpeed + IN.uv1.x;
                float3 wind = float3(sin(t + posWS.y * 2.1),
                                     sin(t * 0.8 + posWS.z * 1.7) * 0.4,
                                     cos(t * 0.9 + posWS.x * 1.9));
                wind -= nWS * dot(wind, nWS);
                float scale = length(TransformObjectToWorldDir(float3(1, 0, 0), false));
                posWS += wind * (h * h * _WindStrength * IN.uv1.y * scale * 0.35);

                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.normalWS   = nWS;
                OUT.color      = IN.color;
                OUT.uv         = IN.uv0;
                OUT.fogFactor  = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float h = IN.color.a;
                float3 albedo = IN.color.rgb * (1.0 + _TipLighten * h);
                float mid = 1.0 - abs(IN.uv.x * 2.0 - 1.0);       // 잎 가운데 결
                albedo *= lerp(0.78, 1.05, mid);

                float3 n   = normalize(IN.normalWS);
                Light  L   = GetMainLight();
                float  ndl = saturate(dot(n, L.direction) * 0.75 + 0.25);
                float  ao  = lerp(1.0 - _BladeShadow, 1.0, saturate(h * 1.2));   // 아래쪽은 그늘

                float3 col = albedo * (L.color * ndl + SampleSH(n) * _AmbientStrength) * ao;
                col = MixFog(ApplyLit(col), IN.fogFactor);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
