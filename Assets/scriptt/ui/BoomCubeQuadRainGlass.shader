// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
//
// 相机背景 Quad：窗外底图 + 原创雨滴。LightMode 必须用 UniversalForward 才能在 URP 里画出来。
Shader "BoomCube/QuadRainGlass"
{
    Properties
    {
        _MainTex ("Window View", 2D) = "white" {}
        _BaseColor ("Base Tint", Color) = (1, 1, 1, 1)
        _Amount ("Rain Amount", Range(0, 1)) = 0.9
        _Refract ("Refraction", Range(0, 0.08)) = 0.028
        _Highlight ("Drop Highlight", Range(0, 1)) = 0.4
        _TrailDark ("Trail Darken", Range(0, 0.6)) = 0.2
        _Speed ("Fall Speed", Range(0.05, 1.5)) = 0.4
        _Vignette ("Vignette", Range(0, 1)) = 0.25
        _Darken ("Overall Darken", Range(0.2, 1)) = 0.85
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry-100"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "QuadRainGlass"
            Tags { "LightMode" = "UniversalForward" }

            Cull Off
            ZWrite On
            ZTest LEqual
            Fog { Mode Off }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _BaseColor;
                float _Amount;
                float _Refract;
                float _Highlight;
                float _TrailDark;
                float _Speed;
                float _Vignette;
                float _Darken;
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

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                // 直接用网格 UV，避免 _MainTex_ST 未初始化导致采样错位/发黑
                o.uv = v.uv;
                return o;
            }

            float Hash11(float n)
            {
                return frac(sin(n * 127.1 + 311.7) * 43758.5453);
            }

            float2 Hash22(float2 p)
            {
                float n = p.x * 127.1 + p.y * 311.7;
                return float2(
                    frac(sin(n) * 43758.5453),
                    frac(sin(n + 19.19) * 22413.2141));
            }

            float3 Hash33(float2 p)
            {
                float2 h = Hash22(p);
                return float3(h, Hash11(p.x * 91.7 + p.y * 53.3 + 17.0));
            }

            float DropMask(float2 local, float2 aspectScale)
            {
                float2 q = local * aspectScale;
                float d = length(q);
                return saturate(1.0 - smoothstep(0.12, 0.42, d));
            }

            float2 FallingLayer(float2 uv, float t, float2 cellScale, float layerSeed)
            {
                float2 gridUv = uv * cellScale;
                float2 cell = floor(gridUv);
                float2 f = frac(gridUv) - 0.5;

                float3 rnd = Hash33(cell + layerSeed);
                float shift = rnd.x * 0.85;
                float2 f2 = f;
                f2.y = frac(f.y + shift) - 0.5;

                float fall = frac(t * _Speed * (0.55 + rnd.y * 0.9) + rnd.z);
                float2 center = float2((rnd.x - 0.5) * 0.55, lerp(0.55, -0.55, fall));

                float2 local = f2 - center;
                float2 aspect = float2(cellScale.y / cellScale.x * 1.35, 1.0);
                float drop = DropMask(local, aspect) * (0.55 + 0.45 * rnd.z);

                float above = saturate((center.y - f2.y) * 2.2);
                float trailX = 1.0 - smoothstep(0.02, 0.11, abs(local.x) * aspect.x);
                float trail = trailX * above * above * drop * 0.85;

                float2 micro = f2 - float2(center.x + (rnd.y - 0.5) * 0.15, center.y + 0.18);
                float beads = DropMask(micro, aspect * 2.4) * trailX * 0.35;

                return float2(max(drop, beads), trail);
            }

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
                float t = _Time.y;
                float amount = saturate(_Amount);

                float2 layerA = FallingLayer(uv, t, float2(9.0, 3.2), 3.1);
                float2 layerB = FallingLayer(uv, t * 0.87 + 1.7, float2(14.0, 4.5), 17.4);
                float specks = StaticSpecks(uv, t);

                float drop = saturate(layerA.x * 0.85 + layerB.x * 0.65 + specks * 0.45) * amount;
                float trail = saturate(layerA.y * 0.7 + layerB.y * 0.55) * amount;

                float2 e = float2(0.0018, 0.0);
                float ax = FallingLayer(uv + e, t, float2(9.0, 3.2), 3.1).x
                    + FallingLayer(uv + e, t * 0.87 + 1.7, float2(14.0, 4.5), 17.4).x;
                float ay = FallingLayer(uv + e.yx, t, float2(9.0, 3.2), 3.1).x
                    + FallingLayer(uv + e.yx, t * 0.87 + 1.7, float2(14.0, 4.5), 17.4).x;
                float body = layerA.x + layerB.x;
                float2 n = float2(ax - body, ay - body) * 18.0;
                n.x *= _ScreenParams.y / max(_ScreenParams.x, 1.0);

                float2 sampleUv = saturate(uv + n * _Refract * (0.25 + drop));
                float3 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, sampleUv).rgb;
                col *= _BaseColor.rgb * _Darken;

                col *= 1.0 - trail * _TrailDark;
                col += drop * _Highlight * float3(0.6, 0.75, 0.95);

                float2 vc = uv * 2.0 - 1.0;
                float vig = saturate(1.0 - dot(vc, vc) * _Vignette);
                col *= vig;

                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Unlit"
}
