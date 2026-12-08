// '퍼르퍼르 · 하늑하늑' 행성 — 초록 실 고리 · 나뭇잎 (URP)
// 값은 PeoreuHaneukPlanet 스크립트 Inspector에서 조절하세요.
Shader "ByeolMalsseum/PeoreuDeco"
{
    Properties
    {
        _Tint          ("Tint", Color) = (1, 1, 1, 1)
        _SwayAmount    ("Sway Amount", Float) = 0.03
        _SwaySpeed     ("Sway Speed", Float) = 0.8
        _Brightness    ("Brightness", Float) = 1

        [Header(Thread Effects)]
        _ThreadMode    ("Thread Mode (0 잎 / 1 실)", Float) = 0
        _Glow          ("Glow", Range(0, 1)) = 0.6
        _Opacity       ("Opacity", Range(0, 1)) = 0.85
        _Fade          ("Fade", Range(0, 1)) = 0.6
        _FadeCount     ("Fade Count", Float) = 3
        _FadeSpeed     ("Fade Speed", Float) = 0.3
        _SparkleAmount ("Sparkle Amount", Range(0, 1)) = 0.15
        _SparkleCount  ("Sparkle Count", Float) = 120
        _LitAmount     ("Lit Amount", Range(0, 1)) = 1
        _LitBright     ("Lit Bright", Range(0, 1)) = 1
        _GlowColor     ("Glow Color", Color) = (0, 0, 0, 0)

        [HideInInspector] _SrcBlend ("Src Blend", Float) = 1
        [HideInInspector] _DstBlend ("Dst Blend", Float) = 0
        [HideInInspector] _ZWrite   ("ZWrite", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float  _SwayAmount, _SwaySpeed, _Brightness;
                float  _ThreadMode, _Glow, _Opacity, _Fade, _FadeCount, _FadeSpeed, _SparkleAmount, _SparkleCount;
                float  _SrcBlend, _DstBlend, _ZWrite;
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
                float4 color      : COLOR;
                float4 uv0        : TEXCOORD0;   // x 고리 위치(0~1), y 가닥 위상, z 흔들림 여부
                float4 uv1        : TEXCOORD1;   // xyz 흔들리는 방향
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 color      : TEXCOORD2;
                float2 ring       : TEXCOORD3;
                float  fogFactor  : TEXCOORD4;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posOS = IN.positionOS.xyz;
                float wave = sin(_Time.y * _SwaySpeed + IN.uv0.x * 6.2832 * 3.0 + IN.uv0.y)
                           + 0.5 * sin(_Time.y * _SwaySpeed * 1.7 + IN.uv0.x * 6.2832 * 7.0 + IN.uv0.y * 2.0);
                posOS += IN.uv1.xyz * wave * _SwayAmount * IN.uv0.z;

                OUT.positionWS = TransformObjectToWorld(posOS);
                OUT.positionCS = TransformWorldToHClip(OUT.positionWS);
                OUT.normalWS   = normalize(TransformObjectToWorldNormal(IN.normalOS));
                OUT.color      = IN.color * _Tint;
                OUT.ring       = IN.uv0.xy;
                OUT.fogFactor  = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float3 n = normalize(IN.normalWS) * IS_FRONT_VFACE(facing, 1.0, -1.0);
                Light  L = GetMainLight();
                float  wrap = saturate(dot(n, L.direction) * 0.5 + 0.5);
                float3 col  = IN.color.rgb * lerp(0.78, 1.05, wrap);

                float3 viewDir = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float  facingV = saturate(abs(dot(n, viewDir)));
                float  fres = pow(1.0 - facingV, 2.0);
                col = lerp(col, float3(1, 1, 1), fres * 0.25);
                float alpha = 1.0;

                if (_ThreadMode > 0.5)
                {
                    float u  = IN.ring.x;
                    float ph = IN.ring.y;

                    // 은은한 빛: 실 가운데는 밝게, 가장자리는 투명하게
                    float core = pow(facingV, 1.5);
                    col   = lerp(col, lerp(col, float3(1, 1, 1), 0.55), core * _Glow);
                    alpha = lerp(0.25, 1.0, core) * _Opacity;

                    // 끊어질 듯 흐려졌다 이어짐 (천천히 흘러감)
                    float f = 0.5 + 0.5 * sin(u * 6.2832 * _FadeCount + ph * 3.0 - _Time.y * _FadeSpeed * 2.0);
                    alpha *= lerp(1.0, smoothstep(0.05, 0.7, f), _Fade);

                    // 반짝이는 빛 알갱이
                    float cell   = floor(u * _SparkleCount);
                    float r      = frac(sin(cell * 12.9898 + ph * 78.233) * 43758.5453);
                    float within = frac(u * _SparkleCount);
                    float twinkle = 0.5 + 0.5 * sin(_Time.y * 3.0 + r * 40.0);
                    float spark  = step(1.0 - _SparkleAmount, r) * (1.0 - smoothstep(0.0, 0.3, abs(within - 0.5))) * twinkle;
                    col   = lerp(col, float3(1, 1, 0.95), spark);
                    alpha = saturate(alpha + spark);
                }

                col *= _Brightness;
                return half4(MixFog(ApplyLit(col), IN.fogFactor), alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
