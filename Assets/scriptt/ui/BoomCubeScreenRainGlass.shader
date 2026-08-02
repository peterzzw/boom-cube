// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
//
// 原创全屏「雨滴玻璃」后处理（非移植 ShaderToy Heartfelt）。
// 思路：网格化水珠 + 下落层 + 拖尾 + 用形状梯度做折射采样画面。
Shader "BoomCube/ScreenRainGlass"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
        _Amount ("Rain Amount", Range(0, 1)) = 0.75
        _Refract ("Refraction", Range(0, 0.08)) = 0.028
        _BlurWet ("Wet Blur", Range(0, 0.01)) = 0.0035
        _TrailDark ("Trail Darken", Range(0, 0.5)) = 0.18
        _Speed ("Fall Speed", Range(0.05, 1.5)) = 0.35
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "ScreenRainGlassBlit"
            ZTest Always
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _Amount;
                float _Refract;
                float _BlurWet;
                float _TrailDark;
                float _Speed;
            CBUFFER_END

            float _RainTime;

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

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            // --- 原创哈希（与常见 ShaderToy 雨滴示例不同的常数与组合） ---
            float Hash11(float n)
            {
                return frac(sin(n * 127.1 + 311.7) * 43758.5453);
            }

            float2 Hash22(float2 p)
            {
                float n = p.x * 127.1 + p.y * 311.7;
                float a = frac(sin(n) * 43758.5453);
                float b = frac(sin(n + 19.19) * 22413.2141);
                return float2(a, b);
            }

            float3 Hash33(float2 p)
            {
                float2 h = Hash22(p);
                float c = Hash11(p.x * 91.7 + p.y * 53.3 + 17.0);
                return float3(h, c);
            }

            // 椭圆水珠遮罩：中心亮、边缘收
            float DropMask(float2 local, float2 aspectScale)
            {
                float2 q = local * aspectScale;
                float d = length(q);
                return saturate(1.0 - smoothstep(0.12, 0.42, d));
            }

            // 单层下落雨：返回 (水珠强度, 拖尾强度)
            float2 FallingLayer(float2 uv, float t, float2 cellScale, float layerSeed)
            {
                float2 gridUv = uv * cellScale;
                float2 cell = floor(gridUv);
                float2 f = frac(gridUv) - 0.5;

                float3 rnd = Hash33(cell + layerSeed);
                // 列错位，避免齐刷刷
                float shift = rnd.x * 0.85;
                float2 f2 = f;
                f2.y = frac(f.y + shift) - 0.5;

                // 下落相位
                float fall = frac(t * _Speed * (0.55 + rnd.y * 0.9) + rnd.z);
                float2 center = float2((rnd.x - 0.5) * 0.55, lerp(0.55, -0.55, fall));

                float2 local = f2 - center;
                float2 aspect = float2(cellScale.y / cellScale.x * 1.35, 1.0);
                float drop = DropMask(local, aspect) * (0.55 + 0.45 * rnd.z);

                // 拖尾：水珠上方细条
                float above = saturate((center.y - f2.y) * 2.2);
                float trailX = 1.0 - smoothstep(0.02, 0.11, abs(local.x) * aspect.x);
                float trail = trailX * above * above * drop * 0.85;

                // 水珠附近碎小珠
                float2 micro = f2 - float2(center.x + (rnd.y - 0.5) * 0.15, center.y + 0.18);
                float beads = DropMask(micro, aspect * 2.4) * trailX * 0.35;

                float body = max(drop, beads);
                return float2(body, trail);
            }

            // 静止微滴层
            float StaticSpecks(float2 uv, float t)
            {
                float2 gridUv = uv * float2(38.0, 52.0);
                float2 cell = floor(gridUv);
                float2 f = frac(gridUv) - 0.5;
                float3 rnd = Hash33(cell + 91.0);
                float2 p = (rnd.xy - 0.5) * 0.7;
                float blink = smoothstep(0.0, 0.08, abs(frac(t * 0.15 + rnd.z) - 0.5));
                float d = length((f - p) * float2(1.2, 1.0));
                return (1.0 - smoothstep(0.08, 0.22, d)) * rnd.z * blink;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                float t = _RainTime;
                float amount = saturate(_Amount);

                float2 layerA = FallingLayer(uv, t, float2(9.0, 3.2), 3.1);
                float2 layerB = FallingLayer(uv, t * 0.87 + 1.7, float2(14.0, 4.5), 17.4);
                float specks = StaticSpecks(uv, t);

                float drop = saturate(layerA.x * 0.85 + layerB.x * 0.65 + specks * 0.45) * amount;
                float trail = saturate(layerA.y * 0.7 + layerB.y * 0.55) * amount;

                // 用邻域差分估法线，做折射偏移（原创：小步长 + 非对称采样）
                float2 e = float2(0.0018, 0.0);
                float2 ddxDrop = FallingLayer(uv + e, t, float2(9.0, 3.2), 3.1)
                    + FallingLayer(uv + e, t * 0.87 + 1.7, float2(14.0, 4.5), 17.4);
                float2 ddyDrop = FallingLayer(uv + e.yx, t, float2(9.0, 3.2), 3.1)
                    + FallingLayer(uv + e.yx, t * 0.87 + 1.7, float2(14.0, 4.5), 17.4);

                float nx = (ddxDrop.x - (layerA.x + layerB.x));
                float ny = (ddyDrop.x - (layerA.x + layerB.x));
                float2 n = float2(nx, ny) * 18.0;
                n.x *= _ScreenParams.y / _ScreenParams.x;

                float2 refractUv = saturate(uv + n * _Refract * (0.35 + drop));

                // 轻度湿模糊：沿法线方向多采几次
                half3 col = 0;
                float wsum = 0;
                [unroll]
                for (int k = -2; k <= 2; k++)
                {
                    float fk = (float)k;
                    float2 ou = refractUv + n * (_BlurWet * fk);
                    float w = 1.0 - abs(fk) * 0.22;
                    col += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate(ou)).rgb * w;
                    wsum += w;
                }
                col /= max(wsum, 1e-4);

                // 拖尾略压暗；水珠中心略提亮
                col *= 1.0 - trail * _TrailDark;
                col += drop * 0.045;

                // 雨量不足时与原图混合
                half3 src = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).rgb;
                col = lerp(src, col, saturate(0.35 + amount * 0.65));

                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
