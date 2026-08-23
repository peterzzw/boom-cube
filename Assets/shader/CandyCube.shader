// 简化版糖果方块：去掉 ShadowCaster（URP12 会因 LerpWhiteTo 报错导致整包挂掉）
Shader "BoomCube/CandyCube"
{
    Properties
    {
        [MainColor] _BaseColor ("主色 Base", Color) = (1, 0.42, 0.66, 1)
        _Jelly ("果冻透光", Range(0, 1)) = 0.72
        _Gloss ("糖衣高光", Range(0, 1)) = 0.85
        _SSS ("内散射 SSS", Range(0, 1)) = 0.55
        _Sparkle ("糖霜闪点", Range(0, 1)) = 0.35
        _Rim ("边缘包边", Range(0, 1)) = 0.6
        _StackY ("堆叠压暗", Range(0, 1)) = 0
        _LightDir ("主光方向", Vector) = (0.55, 0.9, 0.3, 0)
        _FillDir ("辅光方向", Vector) = (-0.6, 0.25, -0.4, 0)
        _Exposure ("曝光", Range(0.5, 2)) = 1.1
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Jelly;
                float _Gloss;
                float _SSS;
                float _Sparkle;
                float _Rim;
                float _StackY;
                float4 _LightDir;
                float4 _FillDir;
                float _Exposure;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float3 positionOS : TEXCOORD3;
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs pos = GetVertexPositionInputs(v.positionOS.xyz);
                VertexNormalInputs nrm = GetVertexNormalInputs(v.normalOS);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.normalWS = nrm.normalWS;
                o.positionOS = v.positionOS.xyz;
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 N = normalize(i.normalWS);
                float3 V = normalize(_WorldSpaceCameraPos.xyz - i.positionWS);
                float3 L = normalize(_LightDir.xyz);
                float3 F = normalize(_FillDir.xyz);
                float3 baseCol = _BaseColor.rgb;

                float gy = 1.0 - i.uv.y;
                float3 sugar = lerp(baseCol, float3(1, 1, 1), 0.38);
                float3 core = baseCol * 0.72;
                float3 albedo = lerp(sugar, core, gy * 0.55);
                albedo = lerp(albedo, core * 0.85, _StackY * 0.28);

                float edgeX = min(i.uv.x, 1.0 - i.uv.x);
                float edgeY = min(i.uv.y, 1.0 - i.uv.y);
                float edge = min(edgeX, edgeY);
                float centerGlow = smoothstep(0.0, 0.42, edge);
                albedo = lerp(albedo, lerp(albedo, float3(1, 1, 1), 0.35), centerGlow * _Jelly * 0.55);

                float rimDark = 1.0 - smoothstep(0.0, 0.14, edge);
                albedo *= 1.0 - rimDark * _Rim * 0.22;

                float ndl = max(dot(N, L), 0.0);
                float wrap = ndl * 0.55 + 0.45;
                float fill = max(dot(N, F), 0.0) * 0.35;
                float3 lit = albedo * (wrap + fill);

                float back = max(dot(-N, L), 0.0);
                float thickness = centerGlow * 0.65 + 0.35;
                float3 sssCol = lerp(baseCol * 1.35, sugar, 0.4);
                lit += sssCol * back * thickness * _SSS * 0.85;
                lit += sssCol * (1.0 - ndl) * 0.12 * _SSS;

                float3 H = normalize(L + V);
                float specPower = lerp(24.0, 140.0, _Gloss);
                float spec = pow(max(dot(N, H), 0.0), specPower);
                lit += float3(1, 1, 1) * spec * (0.25 + 0.95 * _Gloss);

                float fres = pow(1.0 - max(dot(N, V), 0.0), 2.4);
                lit += lerp(baseCol, float3(1, 1, 1), 0.55) * fres * (0.18 + 0.45 * _Jelly);

                float topBand = smoothstep(0.78, 0.98, i.uv.y) * smoothstep(0.04, 0.3, edgeX);
                lit += float3(1, 1, 1) * topBand * 0.42 * _Gloss;

                float spark = Hash21(floor(i.positionOS.xy * 28.0 + i.positionOS.z * 11.0));
                float twinkle = step(0.92 - _Sparkle * 0.12, spark);
                float sparkMask = smoothstep(0.15, 0.45, edge)
                    * (0.55 + 0.45 * sin(_Time.y * 3.0 + spark * 40.0));
                lit += float3(1, 1, 1) * twinkle * sparkMask * _Sparkle * 0.55;

                float3 ap = abs(i.positionOS);
                float faceDist = min(min(ap.x, ap.y), ap.z);
                float crest = 1.0 - smoothstep(0.28, 0.48, faceDist);
                lit += lerp(albedo, float3(1, 1, 1), 0.5) * crest * 0.18 * _Gloss;

                lit *= 1.0 - _StackY * 0.08;
                lit = max(lit, 0.0) * _Exposure;
                return half4(lit, 1);
            }
            ENDHLSL
        }
    }

    Fallback "Custom/UnlitTextureNoFog"
}
