Shader "BoomCube/FrostedGlass"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _FrostAmount ("Frost", Range(0, 1)) = 0
        _BlurSize ("Blur", Range(0, 16)) = 5
        _FrostColor ("Frost Color", Color) = (0.88, 0.94, 1.0, 1)
        _NoiseStrength ("Noise", Range(0, 0.8)) = 0.2
        _Milk ("Milk", Range(0, 1)) = 0.22
        _MaxAlpha ("Max Alpha", Range(0, 1)) = 0.62
        _Darken ("Darken", Range(0.2, 1)) = 0.55
        // 马赛克：屏幕横向分块数，越小块越大越糙
        _MosaicBlocks ("Mosaic Blocks", Range(8, 160)) = 36
        _MosaicStrength ("Mosaic Strength", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "FrostedGlass"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Cull Off
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            Fog { Mode Off }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _MainTex_TexelSize;
                float _FrostAmount;
                float _BlurSize;
                float4 _FrostColor;
                float _NoiseStrength;
                float _Milk;
                float _MaxAlpha;
                float _Darken;
                float _MosaicBlocks;
                float _MosaicStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 345.45));
                p += dot(p, p + 34.345);
                return frac(p.x * p.y);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            float2 MosaicUV(float2 uv, float blocks, float strength)
            {
                float b = max(blocks, 4.0);
                // 按画面比例近似方块（视频常见 16:9）
                float2 grid = float2(b, b * 0.5625);
                float2 cell = floor(uv * grid);
                float2 snapped = (cell + 0.5) / grid;
                return lerp(uv, snapped, saturate(strength));
            }

            float3 SampleBlur(float2 uv, float blurPx)
            {
                float2 texel = _MainTex_TexelSize.xy * max(blurPx, 0.001);
                float3 c = 0;
                [unroll] for (int y = -2; y <= 2; y++)
                [unroll] for (int x = -2; x <= 2; x++)
                {
                    c += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(x, y) * texel).rgb;
                }
                return c / 25.0;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float frost = saturate(_FrostAmount);
                if (frost <= 0.001)
                    return half4(0, 0, 0, 0);

                // 重度马赛克：先量化 UV，再采样
                float mosaicAmt = saturate(_MosaicStrength) * frost;
                float blocks = lerp(120.0, _MosaicBlocks, frost);
                float2 uv = MosaicUV(i.uv, blocks, mosaicAmt);

                // 每块内再加粗抖动，块与块边缘更糙
                float2 cellId = floor(uv * max(_MosaicBlocks, 4.0));
                float nCell = hash21(cellId + 3.1);
                float2 jitter = (float2(nCell, hash21(cellId.yx + 9.7)) - 0.5)
                    * (0.028 + 0.02 * frost) * mosaicAmt;
                uv = saturate(uv + jitter);

                float3 blurred = SampleBlur(uv, _BlurSize * frost);

                // 大颗粒磨砂：低频块噪 + 中频噪
                float nBlock = hash21(cellId) * 2.0 - 1.0;
                float n = hash21(uv * 48.0) * 2.0 - 1.0;
                float n2 = hash21(uv * 22.0 + 17.0) * 2.0 - 1.0;
                blurred += (nBlock * 0.55 + n * 0.3 + n2 * 0.15) * _NoiseStrength * frost;

                // 块边缘微暗，强化马赛克分割感
                float2 grid = float2(_MosaicBlocks, _MosaicBlocks * 0.5625);
                float2 f = frac(i.uv * grid);
                float edge = saturate(max(abs(f.x - 0.5), abs(f.y - 0.5)) * 2.0);
                edge = pow(edge, 6.0);
                blurred *= lerp(1.0, 0.82, edge * mosaicAmt);

                float3 rgb = lerp(blurred, _FrostColor.rgb, _Milk * frost);
                rgb *= lerp(1.0, _Darken, frost);
                float a = _MaxAlpha * frost;

                return half4(saturate(rgb), a);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
