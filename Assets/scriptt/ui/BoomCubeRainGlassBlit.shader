// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
//
// 给 Graphics.Blit 用的雨滴玻璃（CG + UnityObjectToClipPos，避免 URP HLSL Blit 出黑图）。
Shader "BoomCube/RainGlassBlit"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
        _Amount ("Rain Amount", Range(0, 1)) = 0.9
        _Refract ("Refraction", Range(0, 0.08)) = 0.03
        _Speed ("Fall Speed", Range(0.05, 1.5)) = 0.4
    }

    SubShader
    {
        Pass
        {
            ZTest Always Cull Off ZWrite Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Amount;
            float _Refract;
            float _Speed;
            float _RainTime;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata_img v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                return o;
            }

            float Hash11(float n)
            {
                return frac(sin(n * 127.1 + 311.7) * 43758.5453);
            }

            float2 Hash22(float2 p)
            {
                float n = p.x * 127.1 + p.y * 311.7;
                return float2(frac(sin(n) * 43758.5453), frac(sin(n + 19.19) * 22413.2141));
            }

            float DropMask(float2 local, float2 aspectScale)
            {
                float2 q = local * aspectScale;
                return saturate(1.0 - smoothstep(0.12, 0.42, length(q)));
            }

            float2 FallingLayer(float2 uv, float t, float2 cellScale, float layerSeed)
            {
                float2 gridUv = uv * cellScale;
                float2 cell = floor(gridUv);
                float2 f = frac(gridUv) - 0.5;
                float2 rnd = Hash22(cell + layerSeed);
                float rndz = Hash11(cell.x * 91.7 + cell.y * 53.3 + layerSeed);

                float2 f2 = f;
                f2.y = frac(f.y + rnd.x * 0.85) - 0.5;

                float fall = frac(t * _Speed * (0.55 + rnd.y * 0.9) + rndz);
                float2 center = float2((rnd.x - 0.5) * 0.55, lerp(0.55, -0.55, fall));
                float2 local = f2 - center;
                float2 aspect = float2(cellScale.y / cellScale.x * 1.35, 1.0);
                float drop = DropMask(local, aspect) * (0.55 + 0.45 * rndz);

                float above = saturate((center.y - f2.y) * 2.2);
                float trailX = 1.0 - smoothstep(0.02, 0.11, abs(local.x) * aspect.x);
                float trail = trailX * above * above * drop * 0.85;
                return float2(drop, trail);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float t = _RainTime;
                float amount = saturate(_Amount);

                float2 a = FallingLayer(uv, t, float2(9.0, 3.2), 3.1);
                float2 b = FallingLayer(uv, t * 0.87 + 1.7, float2(14.0, 4.5), 17.4);
                float drop = saturate(a.x * 0.85 + b.x * 0.65) * amount;
                float trail = saturate(a.y * 0.7 + b.y * 0.55) * amount;

                float2 e = float2(0.002, 0.0);
                float2 ddxA = FallingLayer(uv + e, t, float2(9.0, 3.2), 3.1);
                float2 ddyA = FallingLayer(uv + e.yx, t, float2(9.0, 3.2), 3.1);
                float2 n = float2(ddxA.x - a.x, ddyA.x - a.x) * 18.0;
                n.x *= _ScreenParams.y / max(_ScreenParams.x, 1.0);

                float2 refractUv = saturate(uv + n * _Refract * (0.35 + drop));
                fixed3 col = tex2D(_MainTex, refractUv).rgb;
                fixed3 src = tex2D(_MainTex, uv).rgb;
                col *= 1.0 - trail * 0.18;
                col += drop * 0.05;
                col = lerp(src, col, saturate(0.4 + amount * 0.6));
                // 夜景贴图偏暗，提亮后才看得出窗外灯与树影
                col = saturate(col * 1.75 + 0.035);
                return fixed4(col, 1);
            }
            ENDCG
        }
    }
    FallBack Off
}
