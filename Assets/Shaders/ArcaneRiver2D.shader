Shader "ArcaneTowers/ArcaneRiver2D"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _DeepColor ("Deep Water Color", Color) = (0.09, 0.42, 0.78, 1)
        _ShallowColor ("Shallow Water Color", Color) = (0.18, 0.68, 0.94, 1)
        _FoamColor ("Foam Color", Color) = (0.92, 0.98, 1.0, 1)
        _CausticColor ("Caustic Highlight", Color) = (0.58, 0.92, 1.0, 1)
        _FlowSpeed ("Flow Speed", Float) = 0.42
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderPipeline" = "UniversalPipeline"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float4 color       : COLOR;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _DeepColor;
                float4 _ShallowColor;
                float4 _FoamColor;
                float4 _CausticColor;
                float _FlowSpeed;
            CBUFFER_END

            // Плавний процедурний шум для каустики та хвиль
            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float valueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float causticPattern(float2 uv)
            {
                float n1 = valueNoise(uv * float2(11.0, 4.5));
                float n2 = valueNoise(uv * float2(17.0, 7.0) + float2(3.7, 1.9));
                float ridge = 1.0 - abs(n1 - n2) * 3.2;
                return saturate(pow(saturate(ridge), 2.6));
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                OUT.color = IN.color * _Color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.uv;
                float t = _Time.y * _FlowSpeed;

                // Відстань до берегів (0 біля берега, 1 у центрі русла)
                float bankDist = 1.0 - abs(uv.y * 2.0 - 1.0);
                float depthFactor = smoothstep(0.0, 0.65, bankDist);

                // Хвильове викривлення координат течії
                float2 waveWarp = float2(
                    sin(uv.y * 14.0 + t * 3.2) * 0.025,
                    cos(uv.x * 18.0 - t * 2.6) * 0.035
                );

                // Базовий градієнт глибини
                float3 waterCol = lerp(_ShallowColor.rgb, _DeepColor.rgb, depthFactor);

                // Двошарові сонячні каустики з паралаксом
                float2 uvLayer1 = float2(uv.x * 3.2 - t * 1.0, uv.y * 1.4) + waveWarp;
                float2 uvLayer2 = float2(uv.x * 4.4 - t * 0.62, uv.y * 1.9 - 0.35) - waveWarp * 0.8;
                float c1 = causticPattern(uvLayer1);
                float c2 = causticPattern(uvLayer2);
                float caustics = saturate(c1 * 0.65 + c2 * 0.55);

                waterCol = lerp(waterCol, _CausticColor.rgb, caustics * 0.42);

                // Поздовжні біжучі гребені хвиль
                float streak = sin((uv.x * 26.0 - t * 6.5) + sin(uv.y * 12.0 + t * 2.0) * 1.4);
                float sparkle = smoothstep(0.86, 0.99, streak) * smoothstep(0.15, 0.5, bankDist);
                waterCol += _FoamColor.rgb * sparkle * 0.35;

                // Жива хвиляста берегова піна вздовж верхнього і нижнього берегів
                float bankWave = valueNoise(float2(uv.x * 24.0 - t * 2.4, uv.y * 6.0)) * 0.085;
                float shoreFoam = 1.0 - smoothstep(0.04, 0.14 + bankWave, bankDist);
                float innerRipple = (1.0 - smoothstep(0.16, 0.22 + bankWave, bankDist)) * smoothstep(0.10, 0.15, bankDist);
                waterCol = lerp(waterCol, _FoamColor.rgb, saturate(shoreFoam * 0.92 + innerRipple * 0.45));

                // Буруни піни біля лівого (uv.x ~ 0.233) і правого (uv.x ~ 0.767) мостів та країв шлюзів
                float dBridgeL = abs(uv.x - 0.233);
                float dBridgeR = abs(uv.x - 0.767);
                float bridgeProx = max(1.0 - smoothstep(0.05, 0.12, dBridgeL), 1.0 - smoothstep(0.05, 0.12, dBridgeR));
                float bridgeTurb = valueNoise(float2(uv.x * 38.0 - t * 4.2, uv.y * 16.0)) * bridgeProx;
                waterCol = lerp(waterCol, _FoamColor.rgb, smoothstep(0.32, 0.72, bridgeTurb) * 0.65);

                // Піна біля лівого і правого водоспадних шлюзів (краї арени)
                float edgeDist = min(uv.x, 1.0 - uv.x);
                float gateFoam = (1.0 - smoothstep(0.0, 0.055 + bankWave * 0.5, edgeDist));
                waterCol = lerp(waterCol, _FoamColor.rgb, gateFoam * 0.78);

                // Легка тінь безпосередньо під мостами для глибини 2.5D
                float underBridge = max(1.0 - smoothstep(0.035, 0.075, dBridgeL), 1.0 - smoothstep(0.035, 0.075, dBridgeR));
                waterCol *= lerp(1.0, 0.72, underBridge);

                return half4(waterCol * IN.color.rgb, IN.color.a);
            }
            ENDHLSL
        }
    }
}
