Shader "BoomCube/ScreenFreezeShatter"
{
    Properties
    {
        _MainTex ("Screen Capture", 2D) = "white" {}
        _FreezeAmount ("Freeze", Range(0, 1)) = 0
        _ShatterAmount ("Shatter", Range(0, 1)) = 0
        _IceColor ("Ice Color", Color) = (0.55, 0.82, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Overlay"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Pass
        {
            Name "FreezeShatter"
            ZTest Always
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _FreezeAmount;
                float _ShatterAmount;
                float4 _IceColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 345.45));
                p += dot(p, p + 34.345);
                return frac(p.x * p.y);
            }

            float2 hash22(float2 p)
            {
                float n = hash21(p);
                return float2(n, hash21(p + n));
            }

            // Voronoi：返回 (到边缘距离, 随机种子)
            float2 voronoi(float2 uv)
            {
                float2 g = floor(uv);
                float2 f = frac(uv);
                float minD = 8.0;
                float minEdge = 8.0;
                float seed = 0.0;

                for (int j = -1; j <= 1; j++)
                for (int i = -1; i <= 1; i++)
                {
                    float2 o = float2(i, j);
                    float2 r = hash22(g + o);
                    float2 p = o + r - f;
                    float d = length(p);
                    if (d < minD)
                    {
                        minEdge = minD;
                        minD = d;
                        seed = r.x;
                    }
                    else
                    {
                        minEdge = min(minEdge, d);
                    }
                }
                return float2(minEdge - minD, seed);
            }

            float frostNoise(float2 uv)
            {
                float n = 0.0;
                float2 p = uv * 18.0;
                n += hash21(floor(p)) * 0.55;
                p *= 2.03;
                n += hash21(floor(p)) * 0.28;
                p *= 2.07;
                n += hash21(floor(p)) * 0.17;
                return n;
            }

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                float aspect = _ScreenParams.x / max(_ScreenParams.y, 1.0);
                float2 uva = float2(uv.x * aspect, uv.y);

                float freeze = saturate(_FreezeAmount);
                float shatter = saturate(_ShatterAmount);

                // 同一套不规则晶格：结冰裂痕 = 碎裂边界
                float2 cellUV = uva * 6.2;
                float2 vor = voronoi(cellUV);
                // 细一级裂痕，让冰面更碎、更不规则
                float2 vorFine = voronoi(uva * 14.0 + 17.3);
                float edge = min(vor.x, vorFine.x * 0.55 + vor.x * 0.45);
                float seed = vor.y;

                // 碎裂：沿裂痕块向外弹开（每块方向不同）
                float2 center = 0.5 * float2(aspect, 1.0);
                float2 dir = normalize(uva - center + 0.001);
                float ang = seed * 6.2831;
                float2 rdir = float2(cos(ang), sin(ang));
                float fly = shatter * shatter * (0.4 + seed * 1.1);
                float2 shatterOff = (dir * 0.25 + rdir * 0.85) * fly;
                float2 sampleUV = uv + float2(shatterOff.x / aspect, shatterOff.y);

                // 裂痕加宽：结冰时细缝 → 碎裂时沿缝撕开
                float crackOpen = lerp(0.018, 0.14, shatter);
                float crackSoft = lerp(0.045, 0.22, shatter);
                float crackMask = smoothstep(crackOpen, crackSoft, edge);

                // 碎块存活：缝内先空，再整块淡出
                float shardAlive = crackMask;
                shardAlive *= 1.0 - saturate((shatter - 0.2) / 0.8) * (0.5 + seed * 0.5);

                half4 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate(sampleUV));

                // 结冰：去饱和 + 冰蓝 + 霜噪
                float lum = dot(col.rgb, float3(0.299, 0.587, 0.114));
                float3 ice = lerp(col.rgb, lum.xxx, 0.72);
                ice = lerp(ice, _IceColor.rgb, 0.45);
                float frost = frostNoise(uva + freeze * 0.2);
                ice += (frost - 0.5) * 0.18 * freeze;

                // 破冰裂痕（结冰阶段就画出来，碎裂沿同一条缝）
                float freezeCrack = smoothstep(0.05, 0.0, edge) * freeze;
                ice = lerp(ice, ice * 0.4 + _IceColor.rgb * 0.55, freezeCrack * 0.85);
                // 缝里偏暗，像裂开的冰
                ice = lerp(ice, ice * 0.35, freezeCrack * 0.55);

                float3 rgb = lerp(col.rgb, ice, freeze);

                // 裂痕高光边缘（碎开前更明显）
                rgb += _IceColor.rgb * freezeCrack * (1.0 - shatter) * 0.65;

                float alpha = i.color.a * lerp(1.0, shardAlive, saturate(shatter * 2.0));
                // 完全碎完后淡出，露出下方实况场景
                alpha *= 1.0 - smoothstep(0.72, 1.0, shatter);

                return half4(rgb, saturate(alpha));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
